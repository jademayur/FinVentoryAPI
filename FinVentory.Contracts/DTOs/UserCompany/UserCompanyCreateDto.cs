namespace FinVentoryAPI.DTOs.UserCompany
{
    public class UserCompanyCreateDto
    {
        public int UserId { get; set; }
        public int CompanyId { get; set; }
        public int RoleId { get; set; }
        public int FinancialYearId { get; set; }

    }
}
