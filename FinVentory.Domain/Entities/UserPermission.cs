namespace FinVentoryAPI.Entities
{
    /// <summary>
    /// Per-assignment screen permission (spec: user_permissions).
    /// One row per (user-company assignment, screen). Only rows with CanView = 1
    /// make the screen visible for that assignment.
    /// </summary>
    public class UserPermission
    {
        public int UserPermissionId { get; set; }

        /// <summary>→ UserCompany.UserCompanyId (the user↔tenant assignment; role hangs off it).</summary>
        public int UserCompanyId { get; set; }

        /// <summary>→ MenuItems.MenuItemId (the screen).</summary>
        public int MenuItemId { get; set; }

        public bool CanView { get; set; } = false;
        public bool CanAdd { get; set; } = false;
        public bool CanEdit { get; set; } = false;
        public bool CanDelete { get; set; } = false;

        public virtual UserCompany UserCompany { get; set; } = null!;
        public virtual MenuItem MenuItem { get; set; } = null!;
    }
}
