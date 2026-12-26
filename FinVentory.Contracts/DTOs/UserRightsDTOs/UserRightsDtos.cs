namespace FinVentoryAPI.DTOs.UserRightsDTOs
{
    /// <summary>B4 GET /api/users/{id}/rights — user + all their school/role assignments.</summary>
    public class UserRightsSummaryDto
    {
        public int UserId { get; set; }
        public string? Username { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public bool IsSuperAdmin { get; set; }
        public List<UserRightsAssignmentDto> Assignments { get; set; } = new();
    }

    public class UserRightsAssignmentDto
    {
        public int UserCompanyId { get; set; }
        public int SchoolId { get; set; }
        public string SchoolName { get; set; } = string.Empty;
        public int RoleId { get; set; }
        public string RoleName { get; set; } = string.Empty;
        public bool RoleHasFullAccess { get; set; }
        public int? FinancialYearId { get; set; }
        public string? FinancialYearName { get; set; }
        public bool IsActive { get; set; }
    }

    /// <summary>B4 PUT /api/users/{id}/rights/school-role — upsert the assignment row.</summary>
    public class SchoolRoleAssignDto
    {
        public int SchoolId { get; set; }
        public int RoleId { get; set; }
    }

    /// <summary>One screen row of the permission matrix (B4 GET/PUT permissions).</summary>
    public class ScreenPermissionDto
    {
        public int MenuItemId { get; set; }
        public string Code { get; set; } = string.Empty;   // route slug
        public string Name { get; set; } = string.Empty;
        public int ModuleId { get; set; }
        public string ModuleName { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public bool CanView { get; set; }
        public bool CanAdd { get; set; }
        public bool CanEdit { get; set; }
        public bool CanDelete { get; set; }
    }

    public class ModulePermissionDto
    {
        public int ModuleId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Icon { get; set; }
        public int DisplayOrder { get; set; }
        public List<ScreenPermissionDto> Screens { get; set; } = new();
    }

    /// <summary>
    /// B4 GET permissions response — matrix plus the two flags the UI needs
    /// to lock the grid (isSuperAdmin || isFullAccess ⇒ all flags true).
    /// </summary>
    public class PermissionMatrixDto
    {
        public int UserId { get; set; }
        public int SchoolId { get; set; }
        public bool IsSuperAdmin { get; set; }
        public bool IsFullAccess { get; set; }
        public int? RoleId { get; set; }
        public List<ModulePermissionDto> Modules { get; set; } = new();
    }

    /// <summary>B4 PUT permissions body — the whole matrix as flat screen rows.</summary>
    public class SavePermissionsDto
    {
        public List<ScreenPermissionDto> Screens { get; set; } = new();
    }
}
