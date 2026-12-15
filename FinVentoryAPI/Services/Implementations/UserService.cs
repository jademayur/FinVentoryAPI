using FinVentoryAPI.Data;
using FinVentoryAPI.DTOs.UserDTOs;
using FinVentoryAPI.Entities;
using FinVentoryAPI.Migrations;
using FinVentoryAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace FinVentoryAPI.Services.Implementations
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;

        public UserService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<UserResponseDto> CreateAsync(UserCreateDto dto)
        {
            if (await _context.Users.AnyAsync(x => x.Email == dto.Email))
                throw new InvalidOperationException("Email already exists");

            // Username = email local-part (deduped) — login identifier per spec B1
            var baseUsername = dto.Email.Contains('@')
                ? dto.Email[..dto.Email.IndexOf('@')].ToLowerInvariant()
                : dto.Email.ToLowerInvariant();
            var username = baseUsername;
            for (int i = 2; await _context.Users.AnyAsync(x => x.Username == username); i++)
                username = $"{baseUsername}_{i}";

            var user = new User
            {
                Username = username,
                FullName = dto.FullName,
                Email = dto.Email,
                PasswordHash = PasswordHasher.Hash(dto.Password),
                Mobile = dto.Mobile,
                RoleId = dto.roleId
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return MapToResponse(user);
        }

        public async Task<List<UserResponseDto>> GetAllAsync()
        {
            return await _context.Users
                .Include(x => x.Role)
                .Where(x => x.IsActive)
                .Select(x => new UserResponseDto
                {
                    UserId = x.UserId,
                    FullName = x.FullName,
                    Email = x.Email,
                    Mobile = x.Mobile,
                    IsActive = x.IsActive,
                    RoleId = x.RoleId,
                    RoleName = x.Role != null ? x.Role.RoleName : null,

                })
                .ToListAsync();
        }

        public async Task<UserResponseDto?> GetByIdAsync(int id)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.UserId == id && x.IsActive);

            if (user == null)
                return null;

            return MapToResponse(user);
        }

        public async Task<bool> UpdateAsync(int id, UserUpdateDto dto)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.UserId == id && x.IsActive);

            if (user == null)
                return false;

            var email = dto.Email?.Trim();
            if (string.IsNullOrWhiteSpace(email))
                throw new InvalidOperationException("Email is required");

            if (await _context.Users.AnyAsync(x => x.Email == email && x.UserId != id))
                throw new InvalidOperationException("Email already exists");

            user.FullName = dto.FullName;
            user.Email = email;
            user.Mobile = dto.Mobile;
            user.IsActive = dto.IsActive;
            user.ModifiedDate = DateTime.UtcNow;
            user.RoleId = dto.roleId;

            await _context.SaveChangesAsync();

            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(x => x.UserId == id && x.IsActive);

            if (user == null)
                return false;

            user.IsActive = false;
            user.ModifiedDate = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return true;
        }

        private UserResponseDto MapToResponse(User user)
        {
            return new UserResponseDto
            {
                UserId = user.UserId,
                FullName = user.FullName,
                Email = user.Email,
                Mobile = user.Mobile,
                IsActive = user.IsActive,
                RoleId = user.RoleId,
                RoleName = user.Role?.RoleName
            };
        }
    }
}