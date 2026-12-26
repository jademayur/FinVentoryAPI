namespace FinVentoryAPI.DTOs.LoginDtos
{
    public class LoginDto
    {
        /// <summary>Spec field: username or email (trimmed; contains '@' ⇒ email lookup).</summary>
        public string? UserOrEmail { get; set; }

        /// <summary>Legacy field so older clients sending { email, password } keep working.</summary>
        public string? Email { get; set; }

        public string Password { get; set; } = string.Empty;

        /// <summary>UserOrEmail if present, otherwise the legacy Email field.</summary>
        public string? Identifier => !string.IsNullOrWhiteSpace(UserOrEmail) ? UserOrEmail : Email;
    }
}
