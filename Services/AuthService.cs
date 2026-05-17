using System;
using System.Linq;
using System.Threading.Tasks;
using AutoPartsWarehouse.Models;
using Microsoft.EntityFrameworkCore;
using AutoPartsWarehouse.Data;

namespace AutoPartsWarehouse.Services
{
    public class AuthService : IAuthService
    {
        private readonly HealthDbContext _context;

        public AuthService(HealthDbContext context)
        {
            _context = context;
        }

        public async Task<bool> RegisterUserAsync(string username, string email, string password, string role)
        {
            if (_context.Users.Any(u => u.Username == username))
                return false;

            var user = new User
            {
                Username = username,
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = role
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<User?> LoginAsync(string username, string password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username);
            if (user == null) return null;

            bool isValid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
            return isValid ? user : null;
        }

        public async Task<User?> LoginByEmailAsync(string email, string password)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null) return null;

            bool isValid = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
            return isValid ? user : null;
        }

        public async Task<string?> RecoverPasswordAsync(string username, string email)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Username == username && u.Email == email);
            if (user == null) return null;

            var newPassword = "NewPass" + new Random().Next(1000, 9999);
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            await _context.SaveChangesAsync();
            return newPassword;
        }

        // The following methods (RequestPasswordResetAsync, ResetPasswordAsync, TestSendSms)
        // have been removed because they required email/SMS services not needed in the warehouse system.
    }
}
