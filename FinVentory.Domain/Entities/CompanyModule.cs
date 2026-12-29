namespace FinVentoryAPI.Entities
{
    /// <summary>
    /// Tenant-level module switch (spec: school_modules).
    /// A row with IsEnabled = 0 hides the whole module for everyone at that company.
    /// No row = enabled by default.
    /// </summary>
    public class CompanyModule
    {
        public int CompanyModuleId { get; set; }

        /// <summary>→ Companies.CompanyId (the tenant).</summary>
        public int CompanyId { get; set; }

        /// <summary>→ Modules.ModuleId (the sidebar module group).</summary>
        public int ModuleId { get; set; }

        public bool IsEnabled { get; set; } = true;

        public virtual Company Company { get; set; } = null!;
        public virtual Module Module { get; set; } = null!;
    }
}
