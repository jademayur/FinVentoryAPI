using FinVentoryAPI.Data;
using FinVentoryAPI.DTOs.CompanySelectionDtos;
using FinVentoryAPI.DTOs.LoginDtos;
using FinVentoryAPI.Entities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using FinVentoryAPI.Services.Interfaces;

namespace FinVentoryAPI.Services.Implementations
{
    public class AuthService : IAuthService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;

        public AuthService(AppDbContext context, IConfiguration configuration)
        {
            _context = context;
            _configuration = configuration;
        }

        /// <summary>
        /// Spec B1 — login by username OR email.
        /// One generic failure (null) for unknown user / inactive / bad password —
        /// the caller must always answer with the SAME 401 message.
        /// On success: transparent upgrade of a legacy BCrypt hash to PBKDF2,
        /// then a bootstrap token (no CompanyId yet) + company list for the picker.
        /// </summary>
        public async Task<object?> LoginAsync(LoginDto dto)
        {
            // 1. identifier = request.UserOrEmail.Trim()
            var identifier = dto.Identifier?.Trim();
            if (string.IsNullOrEmpty(identifier) || string.IsNullOrWhiteSpace(dto.Password))
                return null;

            // 2. contains('@') ? email (lowercased) : username
            var user = identifier.Contains('@')
                ? await _context.Users
                    .Include(x => x.Role)
                    .FirstOrDefaultAsync(x => x.Email == identifier.ToLowerInvariant())
                : await _context.Users
                    .Include(x => x.Role)
                    .FirstOrDefaultAsync(x => x.Username == identifier);

            // 3. ONE generic failure — never reveal which part was wrong
            if (user == null || !user.IsActive)
                return null;

            if (!PasswordHasher.Verify(dto.Password, user.PasswordHash))
                return null;

            // Transparent BCrypt → PBKDF2 upgrade on next successful login
            if (PasswordHasher.NeedsRehash(user.PasswordHash))
            {
                user.PasswordHash = PasswordHasher.Hash(dto.Password);
                user.ModifiedDate = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            // 4. (token, expiresAt) = tokenGenerator.Generate(user) — bootstrap token
            var (token, expiresAt) = GenerateBootstrapToken(user);

            // Check if any company exists in the system at all
            var hasAnyCompany = await _context.Companies.AnyAsync(c => c.IsActive);

            if (!hasAnyCompany)
            {
                return new
                {
                    token,
                    expiresAt,
                    user = UserPayload(user),
                    userId = user.UserId,          // legacy fields for the existing picker
                    roleId = user.RoleId,
                    needsCompanySetup = true,
                    companies = new List<object>()
                };
            }

            // User has companies — load them (include companies even if no FY exists yet)
            var userCompanyRecords = await _context.UserCompany
                .Where(x => x.UserId == user.UserId && x.IsActive
                    && x.Company != null && x.Company.IsActive)
                .Include(x => x.Company)
                .Include(x => x.FinancialYear)
                .ToListAsync();

            // All companies the user has access to
            var allCompanies = userCompanyRecords
                .GroupBy(x => new { x.CompanyId, x.Company.CompanyName })
                .Select(g => new
                {
                    companyId = g.Key.CompanyId,
                    companyName = g.Key.CompanyName,
                    years = g.Where(x => x.FinancialYear != null && x.FinancialYear.IsActive)
                             .Select(y => new
                             {
                                 financialYearId = y.FinancialYearId,
                                 yearName = y.FinancialYear!.YearName
                             }).ToList()
                })
                .ToList();

            // 5. return { token, expiresAt, user } (+ companies for the existing picker)
            return new
            {
                token,
                expiresAt,
                user = UserPayload(user),
                userId = user.UserId,              // legacy fields for the existing picker
                roleId = user.RoleId,
                needsCompanySetup = false,
                companies = allCompanies
            };
        }

        private static object UserPayload(User user) => new
        {
            userId = user.UserId,
            username = user.Username,
            fullName = user.FullName,
            email = user.Email,
            isSuperAdmin = user.IsSuperAdmin,
            roleId = user.RoleId
        };

        /// <summary>
        /// Spec B1 — JWT generation: HMAC-SHA256 with Jwt:Key / Jwt:Issuer / Jwt:Audience,
        /// expiry Jwt:ExpiryMinutes (default 60; falls back to DurationInHours × 60).
        /// Claims: sub, email, name, jti (+ UserId/RoleId/Role — see deviations:
        /// the rest of this API reads those claims for tenant scoping).
        /// </summary>
        private (string Token, DateTime ExpiresAt) GenerateBootstrapToken(User user)
        {
            var claims = new List<Claim>
            {
                new Claim("sub", user.UserId.ToString()),                  // spec: subject = user id
                new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new Claim("UserId", user.UserId.ToString()),               // app compat (change-password, middleware)
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Name, user.FullName),
                new Claim("jti", Guid.NewGuid().ToString()),               // spec: unique token id
                new Claim("RoleId", user.RoleId.ToString()),
                new Claim(ClaimTypes.Role, user.Role?.RoleName ?? string.Empty),
            };

            return GenerateJwt(claims);
        }

        /// <summary>Shared JWT writer: symmetric key HMAC-SHA256, configured expiry.</summary>
        private (string Token, DateTime ExpiresAt) GenerateJwt(List<Claim> claims)
        {
            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expiresAt = DateTime.UtcNow.AddMinutes(GetExpiryMinutes());

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: expiresAt,
                signingCredentials: creds);

            return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
        }

        /// <summary>Jwt:ExpiryMinutes (default 60) → Jwt:DurationInHours × 60 → 60.</summary>
        private int GetExpiryMinutes()
        {
            var configured = _configuration["Jwt:ExpiryMinutes"];
            if (int.TryParse(configured, out var minutes) && minutes > 0)
                return minutes;

            var hours = _configuration["Jwt:DurationInHours"];
            if (int.TryParse(hours, out var h) && h > 0)
                return h * 60;

            return 60; // spec default
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(int userId, ChangePasswordDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.CurrentPassword))
                return (false, "Current password is required.");
            if (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 6)
                return (false, "New password must be at least 6 characters.");
            if (dto.NewPassword == dto.CurrentPassword)
                return (false, "New password must be different from the current password.");

            var user = await _context.Users.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive);
            if (user == null)
                return (false, "User not found.");

            if (!PasswordHasher.Verify(dto.CurrentPassword, user.PasswordHash))
                return (false, "Current password is incorrect.");

            user.PasswordHash = PasswordHasher.Hash(dto.NewPassword);
            user.ModifiedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return (true, "Password changed successfully.");
        }

        public async Task<string> GenerateTokenAsync(CompanySelectionDto dto)
        {
            var mapping = await _context.UserCompany
                .Include(x => x.Role)
                .Include(x => x.User)
                .FirstOrDefaultAsync(x =>
                    x.UserId == dto.UserId &&
                    x.CompanyId == dto.CompanyId  &&
                    x.FinancialYearId == dto.FinancialYearId &&
                    x.IsActive
                    );

            if (mapping == null)
                return null;

            var claims = new List<Claim>
            {
                new Claim("UserId", mapping.UserId.ToString()),
                new Claim("CompanyId", mapping.CompanyId.ToString()),
                new Claim("FinancialYearId", mapping.FinancialYearId.ToString()),
                new Claim(ClaimTypes.Name, mapping.User.FullName),
                new Claim(ClaimTypes.Email, mapping.User.Email),
                new Claim("RoleId", mapping.RoleId.ToString()),
                new Claim(ClaimTypes.Role, mapping.Role.RoleName),
            };

            return GenerateJwt(claims).Token;
        }
    }
}
