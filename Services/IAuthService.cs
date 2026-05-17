using System.Threading.Tasks;
using AutoPartsWarehouse.Models;

public interface IAuthService
{
    Task<bool> RegisterUserAsync(string username, string email, string password, string role);
    Task<User?> LoginAsync(string username, string password);
    Task<User?> LoginByEmailAsync(string email, string password);
    Task<string?> RecoverPasswordAsync(string username, string email);
}
