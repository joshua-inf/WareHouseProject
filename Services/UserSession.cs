using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using AutoPartsWarehouse.Models;

namespace AutoPartsWarehouse.Services
{
    public class UserSession : IUserSession
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public UserSession(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Task<User?> GetCurrentUserAsync()
        {
            var httpUser = _httpContextAccessor.HttpContext?.User;

            if (httpUser?.Identity?.IsAuthenticated != true)
                return Task.FromResult<User?>(null);

            var user = new User
            {
                Username = httpUser.Identity!.Name ?? "",
                Role = httpUser.FindFirst(ClaimTypes.Role)?.Value ?? "User"
            };

            return Task.FromResult<User?>(user);
        }
    }
}
