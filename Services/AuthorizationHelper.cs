using System.Collections.Generic;

namespace AutoPartsWarehouse.Services
{
    public static class AuthorizationHelper
    {
        // Mapping from role to allowed pages (paths)
        private static readonly Dictionary<string, HashSet<string>> rolePageAccess = new()
        {
            ["Administrator"] = new HashSet<string>
            {
                "/dashboard", "/receiving", "/stocking", "/fulfillment", "/shipping", "/notifications"
            },
            ["Receiving Clerk"] = new HashSet<string>
            {
                "/dashboard", "/receiving", "/notifications"
            },
            ["Stock Clerk"] = new HashSet<string>
            {
                "/dashboard", "/stocking"
            },
            ["Fulfillment Officer"] = new HashSet<string>
            {
                "/dashboard", "/fulfillment", "/notifications"
            },
            ["Shipping Officer"] = new HashSet<string>
            {
                "/dashboard", "/shipping"
            },
            ["Accounts Payable"] = new HashSet<string>
            {
                "/dashboard", "/notifications"
            }
        };

        // Check if a role has access to a specific page path
        public static bool HasAccessToPage(string role, string pagePath)
        {
            if (string.IsNullOrEmpty(role) || string.IsNullOrEmpty(pagePath)) return false;
            if (rolePageAccess.TryGetValue(role, out var pages))
            {
                // Normalize path (remove leading slash, lower case)
                string normalized = pagePath.TrimStart('/').ToLower();
                normalized = "/" + normalized;
                return pages.Contains(normalized);
            }
            return false;
        }

        // Simple check if a user's role matches a required role (used in NavMenu)
        public static bool HasAccess(string userRole, string requiredRole)
        {
            if (userRole == "Administrator") return true;
            return userRole == requiredRole;
        }
    }
}
