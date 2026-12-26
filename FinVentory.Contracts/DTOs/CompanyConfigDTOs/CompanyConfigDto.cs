namespace FinVentoryAPI.DTOs.CompanyConfigDTOs
{
    public class CompanyConfigDto
    {
        public int ConfigId { get; set; }
        public string ConfigKey { get; set; } = string.Empty;
        public string? ConfigValue { get; set; }
        public string ConfigType { get; set; } = "string";
        public string? Description { get; set; }
    }

    public class UpsertCompanyConfigDto
    {
        public string ConfigKey { get; set; } = string.Empty;
        public string? ConfigValue { get; set; }
        public string ConfigType { get; set; } = "string";
        public string? Description { get; set; }
    }

    public class BulkUpsertCompanyConfigDto
    {
        public List<UpsertCompanyConfigDto> Configs { get; set; } = new();
    }

    /// <summary>PUT /api/CompanyConfig/modules — tenant module switch (spec: school_modules).</summary>
    public class SetCompanyModuleDto
    {
        public int ModuleId { get; set; }
        public bool IsEnabled { get; set; }
    }
}
