namespace CyberLabAI.Application.Common.Security;

/// <summary>
/// Named authorization policies enforced across CyberLab AI APIs.
/// </summary>
public static class AuthorizationPolicies
{
    public const string RequireSuperAdmin = "RequireSuperAdmin";
    public const string RequireAdmin = "RequireAdmin";
    public const string RequireInstructor = "RequireInstructor";
    public const string RequireAuthenticatedUser = "RequireAuthenticatedUser";
}
