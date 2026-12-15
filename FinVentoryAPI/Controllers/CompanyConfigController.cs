using FinVentoryAPI.Data;
using FinVentoryAPI.DTOs.CompanyConfigDTOs;
using FinVentoryAPI.Helpers;
using FinVentoryAPI.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FinVentoryAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class CompanyConfigController : ControllerBase
    {
        private readonly ICompanyConfigService _service;
        private readonly Common _common;
        private readonly AppDbContext _context;

        public CompanyConfigController(ICompanyConfigService service, Common common, AppDbContext context)
        {
            _service = service;
            _common = common;
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var companyId = _common.GetCompanyId();
            var result = await _service.GetAllAsync(companyId);
            return Ok(result);
        }

        [HttpGet("key/{key}")]
        public async Task<IActionResult> GetByKey(string key)
        {
            var companyId = _common.GetCompanyId();
            var result = await _service.GetByKeyAsync(companyId, key);
            if (result == null)
                return NotFound(new { message = $"Config '{key}' not found." });
            return Ok(result);
        }

        [HttpGet("value/{key}")]
        public async Task<IActionResult> GetValue(string key)
        {
            var companyId = _common.GetCompanyId();
            var value = await _service.GetValueAsync(companyId, key);
            return Ok(new { key, value });
        }

        [HttpPost]
        public async Task<IActionResult> Upsert([FromBody] UpsertCompanyConfigDto dto)
        {
            var companyId = _common.GetCompanyId();
            await _service.UpsertAsync(companyId, dto);
            return Ok(new { message = "Config saved." });
        }

        [HttpPost("bulk")]
        public async Task<IActionResult> BulkUpsert([FromBody] BulkUpsertCompanyConfigDto dto)
        {
            var companyId = _common.GetCompanyId();
            await _service.BulkUpsertAsync(companyId, dto);
            return Ok(new { message = $"{dto.Configs.Count} configs saved." });
        }

        [HttpDelete("{configId}")]
        public async Task<IActionResult> Delete(int configId)
        {
            var companyId = _common.GetCompanyId();
            await _service.DeleteAsync(companyId, configId);
            return Ok(new { message = "Config deleted." });
        }

        // ── Tenant module switches (spec: school_modules) ─────────────────
        // Mounted here so the middleware maps them to the Company Configuration
        // screen (ControllerName fallback): GET needs can_view, PUT needs can_edit.

        /// <summary>All active modules with this tenant's on/off flag
        /// (no CompanyModules row = enabled by default).</summary>
        [HttpGet("modules")]
        public async Task<IActionResult> GetModules()
        {
            var companyId = _common.GetCompanyId();

            var disabled = await _context.CompanyModules.AsNoTracking()
                .Where(cm => cm.CompanyId == companyId && !cm.IsEnabled)
                .Select(cm => cm.ModuleId)
                .ToListAsync();
            var disabledSet = disabled.ToHashSet();

            var modules = await _context.Modules.AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => m.SortOrder)
                .Select(m => new
                {
                    moduleId = m.ModuleId,
                    moduleName = m.ModuleName,
                    icon = m.Icon,
                    displayOrder = m.SortOrder,
                    isEnabled = true
                })
                .ToListAsync();

            return Ok(modules.Select(m => new
            {
                m.moduleId,
                m.moduleName,
                m.icon,
                m.displayOrder,
                isEnabled = !disabledSet.Contains(m.moduleId)
            }));
        }

        /// <summary>Enable/disable one module for the whole tenant.
        /// No CompanyModules row = enabled (default), so disabling upserts
        /// IsEnabled=0 and enabling removes the row.</summary>
        [HttpPut("modules")]
        public async Task<IActionResult> SetModule([FromBody] SetCompanyModuleDto dto)
        {
            var companyId = _common.GetCompanyId();

            var module = await _context.Modules
                .FirstOrDefaultAsync(m => m.ModuleId == dto.ModuleId && m.IsActive);
            if (module == null)
                return NotFound(new { message = "Module not found." });

            var row = await _context.CompanyModules
                .FirstOrDefaultAsync(cm => cm.CompanyId == companyId && cm.ModuleId == dto.ModuleId);

            if (dto.IsEnabled)
            {
                // enabled = no row (default) — drop any off-row
                if (row != null)
                    _context.CompanyModules.Remove(row);
            }
            else
            {
                // disabled = explicit row with IsEnabled = 0
                if (row == null)
                {
                    _context.CompanyModules.Add(new Entities.CompanyModule
                    {
                        CompanyId = companyId,
                        ModuleId = dto.ModuleId,
                        IsEnabled = false
                    });
                }
                else
                {
                    row.IsEnabled = false;
                }
            }

            await _context.SaveChangesAsync();
            return Ok(new
            {
                message = dto.IsEnabled
                    ? $"{module.ModuleName} enabled for this company."
                    : $"{module.ModuleName} disabled for this company."
            });
        }
    }
}
