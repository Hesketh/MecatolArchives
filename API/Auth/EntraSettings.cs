namespace Hesketh.MecatolArchives.API.Auth;

public static class EntraSettings
{
    public const string SectionName = "AzureAd";

    private static readonly string[] SharedTenants = ["common", "organizations", "consumers"];

    /// <summary>
    /// Stops the application from starting with missing or unsafe settings, as the errors
    /// would otherwise only be seen when somebody tries to log in.
    /// </summary>
    public static IConfigurationSection GetEntraSection(this IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        var missing = new[] { "Instance", "TenantId", "ClientId" }
            .Where(key => string.IsNullOrWhiteSpace(section[key]))
            .Select(key => $"{SectionName}:{key}")
            .ToList();
        if (missing.Count > 0)
            throw new InvalidOperationException(
                $"Missing configuration: {string.Join(", ", missing)}. See docs/authentication.md");

        // These would accept tokens from tenants where somebody else decides who is an admin
        if (SharedTenants.Contains(section["TenantId"], StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"{SectionName}:TenantId must be a specific tenant, not '{section["TenantId"]}'");

        return section;
    }
}
