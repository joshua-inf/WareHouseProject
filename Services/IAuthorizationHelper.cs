namespace HealthRecordsApp.Services
{
    public interface IAuthorizationHelper
    {
        bool HasAccess(string role, string page);
    }
}
