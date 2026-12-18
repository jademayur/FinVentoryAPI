using FinVentoryAPI.Data;
using FinVentoryAPI.DTOs.UserRightsDTOs;
using FinVentoryAPI.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinVentoryAPI.Controllers
{
    /// <summary>
    /// Spec B4 — user rights (RBAC) management.
    /// Route shape per spec: api/users/{userId:int}/rights ...
    /// "school" = FinVentory "company" (tenant).
    /// </summary>
    [Route("api/users/{userId:int}/rights")]
    [ApiController]
    [Authorize]
    public class UserRightsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UserRightsController(AppDbContext context)
        {
            _context = context;
        }

        // GET /api/users/{id}/rights — summary: the user + all assignments
        [HttpGet]
        public async Task<IActionResult> GetSummary(int userId)
        {
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return NotFound(new { message = "User not found." });

            var assignments = await
                (from uc in _context.UserCompany.AsNoTracking()
                 join c in _context.Companies.AsNoTracking() on uc.CompanyId equals c.CompanyId
                 join r in _context.Roles.AsNoTracking() on uc.RoleId equals r.RoleId
                 where uc.UserId == userId
                 orderby c.CompanyName
                 select new
                 {
                     uc.UserCompanyId,
                     uc.CompanyId,
                     c.CompanyName,
                     uc.RoleId,
                     r.RoleName,
                     r.HasFullAccess,
                     uc.FinancialYearId,
                     uc.IsActive
                 }).ToListAsync();

            var fyNames = await _context.FinancialYears.AsNoTracking()
                .Where(f => assignments.Select(a => a.FinancialYearId).Contains(f.FinancialYearId))
                .ToDictionaryAsync(f => f.FinancialYearId, f => f.YearName);

            var dto = new UserRightsSummaryDto
            {
                UserId = user.UserId,
                Username = user.Username,
                FullName = user.FullName,
                Email = user.Email,
                IsActive = user.IsActive,
                IsSuperAdmin = user.IsSuperAdmin,
                Assignments = assignments.Select(a => new UserRightsAssignmentDto
                {
                    UserCompanyId = a.UserCompanyId,
                    SchoolId = a.CompanyId,
                    SchoolName = a.CompanyName,
                    RoleId = a.RoleId,
                    RoleName = a.RoleName,
                    RoleHasFullAccess = a.HasFullAccess,
                    FinancialYearId = a.FinancialYearId,
                    FinancialYearName = a.FinancialYearId != null && fyNames.TryGetValue(a.FinancialYearId.Value, out var yn) ? yn : null,
                    IsActive = a.IsActive
                }).ToList()
            };

            return Ok(dto);
        }

        // PUT /api/users/{id}/rights/school-role — upsert the user↔tenant assignment.
        // Multi-row nuance: FinVentory keeps one UserCompany row per FY; this updates
        // ALL rows for (user, company), or creates one with the company's first
        // active FY when no row exists yet (documented deviation).
        [HttpPut("school-role")]
        public async Task<IActionResult> AssignSchoolRole(int userId, [FromBody] SchoolRoleAssignDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return NotFound(new { message = "User not found." });

            var role = await _context.Roles
                .FirstOrDefaultAsync(r => r.RoleId == dto.RoleId && r.IsActive);
            if (role == null)
                return BadRequest(new { message = "Role not found or inactive." });

            var company = await _context.Companies
                .FirstOrDefaultAsync(c => c.CompanyId == dto.SchoolId && c.IsActive);
            if (company == null)
                return BadRequest(new { message = "Company not found or inactive." });

            var rows = await _context.UserCompany
                .Where(uc => uc.UserId == userId && uc.CompanyId == dto.SchoolId)
                .ToListAsync();

            if (rows.Count == 0)
            {
                // Create with the company's first active FY (nullable in schema)
                var firstFy = await _context.FinancialYears
                    .Where(f => f.CompanyId == dto.SchoolId && f.IsActive)
                    .OrderBy(f => f.FinancialYearId)
                    .Select(f => (int?)f.FinancialYearId)
                    .FirstOrDefaultAsync();

                _context.UserCompany.Add(new UserCompany
                {
                    UserId = userId,
                    CompanyId = dto.SchoolId,
                    RoleId = dto.RoleId,
                    FinancialYearId = firstFy,
                    IsActive = true
                });
            }
            else
            {
                foreach (var row in rows)
                {
                    row.RoleId = dto.RoleId;
                    row.IsActive = true;    // spec: update role + set is_active
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new { message = "Role assigned." });
        }

        // GET /api/users/{id}/rights/permissions?schoolId= — full matrix
        [HttpGet("permissions")]
        public async Task<IActionResult> GetPermissions(int userId, [FromQuery] int schoolId)
        {
            var matrix = await BuildMatrixAsync(userId, schoolId);
            if (matrix == null)
                return NotFound(new { message = "User not found." });
            return Ok(matrix);
        }

        // PUT /api/users/{id}/rights/permissions?schoolId= — save, then re-read
        [HttpPut("permissions")]
        public async Task<IActionResult> SavePermissions(
            int userId, [FromQuery] int schoolId, [FromBody] SavePermissionsDto dto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return NotFound(new { message = "User not found." });

            // All ACTIVE assignment rows for (user, company) receive the same matrix
            var assignmentIds = await _context.UserCompany
                .Where(uc => uc.UserId == userId && uc.CompanyId == schoolId && uc.IsActive)
                .Select(uc => uc.UserCompanyId)
                .ToListAsync();

            if (assignmentIds.Count == 0)
                return BadRequest(new { message = "No active assignment for this company. Assign a role first." });

            var menuItemIds = dto.Screens.Select(s => s.MenuItemId).Distinct().ToList();
            var existing = await _context.UserPermissions
                .Where(up => assignmentIds.Contains(up.UserCompanyId)
                          && menuItemIds.Contains(up.MenuItemId))
                .ToListAsync();
            var byKey = existing.ToDictionary(
                up => (up.UserCompanyId, up.MenuItemId));

            foreach (var assignmentId in assignmentIds)
            {
                foreach (var screen in dto.Screens)
                {
                    if (byKey.TryGetValue((assignmentId, screen.MenuItemId), out var row))
                    {
                        row.CanView = screen.CanView;
                        row.CanAdd = screen.CanAdd;
                        row.CanEdit = screen.CanEdit;
                        row.CanDelete = screen.CanDelete;
                    }
                    else
                    {
                        _context.UserPermissions.Add(new UserPermission
                        {
                            UserCompanyId = assignmentId,
                            MenuItemId = screen.MenuItemId,
                            CanView = screen.CanView,
                            CanAdd = screen.CanAdd,
                            CanEdit = screen.CanEdit,
                            CanDelete = screen.CanDelete
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();

            // Spec: return the re-read matrix
            var matrix = await BuildMatrixAsync(userId, schoolId);
            return Ok(matrix);
        }

        /// <summary>
        /// Matrix read rule: isFull = is_super_admin || assignment role.has_full_access;
        /// every flag = isFull || stored. isSuperAdmin/isFullAccess returned so the UI
        /// can lock the grid. Modules and screens = all ACTIVE rows, ordered.
        /// </summary>
        private async Task<PermissionMatrixDto?> BuildMatrixAsync(int userId, int schoolId)
        {
            var user = await _context.Users.AsNoTracking()
                .FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
                return null;

            var assignments = await _context.UserCompany.AsNoTracking()
                .Where(uc => uc.UserId == userId && uc.CompanyId == schoolId && uc.IsActive)
                .Include(uc => uc.Role)
                .ToListAsync();

            var isFull = user.IsSuperAdmin
                || assignments.Any(a => a.Role != null && a.Role.HasFullAccess);
            var roleId = assignments.Select(a => (int?)a.RoleId).FirstOrDefault();

            // Stored flags — union across the assignment rows (one per FY)
            var assignmentIds = assignments.Select(a => a.UserCompanyId).ToList();
            var stored = await _context.UserPermissions.AsNoTracking()
                .Where(up => assignmentIds.Contains(up.UserCompanyId))
                .GroupBy(up => up.MenuItemId)
                .Select(g => new
                {
                    MenuItemId = g.Key,
                    CanView = g.Any(x => x.CanView),
                    CanAdd = g.Any(x => x.CanAdd),
                    CanEdit = g.Any(x => x.CanEdit),
                    CanDelete = g.Any(x => x.CanDelete)
                })
                .ToListAsync();
            var storedMap = stored.ToDictionary(
                x => x.MenuItemId, x => x);

            // All active modules → all active screens (matrix shows everything the
            // user could ever be granted, regardless of show_in_menu)
            var screens = await
                (from mi in _context.MenuItems.AsNoTracking()
                 join m in _context.Modules.AsNoTracking() on mi.ModuleId equals m.ModuleId
                 where mi.IsActive && m.IsActive
                 orderby m.SortOrder, mi.SortOrder
                 select new { mi, m }).ToListAsync();

            var matrix = new PermissionMatrixDto
            {
                UserId = userId,
                SchoolId = schoolId,
                IsSuperAdmin = user.IsSuperAdmin,
                IsFullAccess = isFull,
                RoleId = roleId,
                Modules = screens
                    .GroupBy(x => x.m.ModuleId)
                    .OrderBy(g => g.First().m.SortOrder)
                    .Select(g => new ModulePermissionDto
                    {
                        ModuleId = g.Key,
                        Name = g.First().m.ModuleName,
                        Icon = g.First().m.Icon,
                        DisplayOrder = g.First().m.SortOrder,
                        Screens = g.Select(x => new ScreenPermissionDto
                        {
                            MenuItemId = x.mi.MenuItemId,
                            Code = x.mi.Route ?? x.mi.ControllerName ?? x.mi.MenuItemId.ToString(),
                            Name = x.mi.MenuName,
                            ModuleId = g.Key,
                            ModuleName = g.First().m.ModuleName,
                            DisplayOrder = x.mi.SortOrder,
                            // flags = isFull || stored
                            CanView = isFull || (storedMap.TryGetValue(x.mi.MenuItemId, out var s) && s.CanView),
                            CanAdd = isFull || (storedMap.TryGetValue(x.mi.MenuItemId, out var s2) && s2.CanAdd),
                            CanEdit = isFull || (storedMap.TryGetValue(x.mi.MenuItemId, out var s3) && s3.CanEdit),
                            CanDelete = isFull || (storedMap.TryGetValue(x.mi.MenuItemId, out var s4) && s4.CanDelete)
                        }).ToList()
                    }).ToList()
            };

            return matrix;
        }
    }
}
