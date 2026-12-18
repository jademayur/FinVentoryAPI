namespace FinVentoryAPI.DTOs.RoleDTOs
{
    public class RoleUpdateDto
    {
        public int RoleId { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }

        /// <summary>Spec: roles.has_full_access — 1 = bypass the permission table.</summary>
        public bool HasFullAccess { get; set; } = false;
    }
}
