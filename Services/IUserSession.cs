using System.Threading.Tasks;
using AutoPartsWarehouse.Models;

namespace AutoPartsWarehouse.Services
{
    public interface IUserSession
    {
        Task<User?> GetCurrentUserAsync();
    }
}
