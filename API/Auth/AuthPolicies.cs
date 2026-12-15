namespace Hesketh.MecatolArchives.API.Auth;

public static class AuthPolicies
{
    /// <summary>The value of the app role defined on the API's app registration</summary>
    public const string AdminRole = "Admin";

    /// <summary>Required by every endpoint that can change data</summary>
    public const string Admin = "Admin";
}
