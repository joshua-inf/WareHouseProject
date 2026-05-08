using System.Threading.Tasks;
using HealthRecordsApp.Models;

namespace HealthRecordsApp.Services
{
    public interface IUserSession
    {
        Task<User?> GetCurrentUserAsync();
    }
}
