namespace AutoPartsWarehouse.Services
{
    public interface IAuthorizationHelper
    {
        bool HasAccess(string role, string page);
    }
}
