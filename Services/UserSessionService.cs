using System;
using System.Threading.Tasks;
using AutoPartsWarehouse.Models;

namespace AutoPartsWarehouse.Services
{
    public interface IUserSessionService
    {
        Task<User?> GetCurrentUserAsync();
        Task SetUserAsync(User user);
        Task LogoutAsync();
        
        // Add this line
        event Action? OnChange;
    }

    public class UserSessionService : IUserSessionService
    {
        private User? _currentUser;
        public event Action? OnChange;

        public Task<User?> GetCurrentUserAsync() => Task.FromResult(_currentUser);

        public Task SetUserAsync(User user)
        {
            _currentUser = user;
            OnChange?.Invoke();   // add this
            return Task.CompletedTask;
        }

        public Task LogoutAsync()
        {
            _currentUser = null;
            OnChange?.Invoke();   // add this
            return Task.CompletedTask;
        }
    }
}
