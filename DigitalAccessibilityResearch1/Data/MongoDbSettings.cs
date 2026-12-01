using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Data;

/// <summary>
/// Bound from the "MongoDb" configuration section.
/// The connection string is a secret: keep it in User Secrets or an
/// environment variable (MongoDb__ConnectionString), never in appsettings.json.
/// </summary>
public sealed class MongoDbSettings
{
    public const string SectionName = "MongoDb";

    public string ConnectionString { get; set; } = string.Empty;

    public string DatabaseName { get; set; } = "accesslearn";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            throw new InvalidOperationException(
                "MongoDb:ConnectionString is not configured. " +
                "Set it with 'dotnet user-secrets set \"MongoDb:ConnectionString\" \"<your Atlas URI>\"' " +
                "or the MongoDb__ConnectionString environment variable. See README_MONGODB_SETUP.md.");

        if (string.IsNullOrWhiteSpace(DatabaseName))
            throw new InvalidOperationException("MongoDb:DatabaseName must not be empty.");

        // Throws a clear MongoConfigurationException if the URI is malformed.
        _ = MongoUrl.Create(ConnectionString);
    }

    /// <summary>
    /// The Identity store reads the database name from the URI path.
    /// A database in the path also becomes the default authentication database,
    /// while Atlas users authenticate against "admin", so keep authSource explicit.
    /// </summary>
    public string BuildConnectionStringWithDatabase()
    {
        // MongoUrlBuilder.ToString() redacts the password, so the original string is edited instead.
        // URI shape: scheme://[user:pass@]hosts[/database][?options]; '/' and '?' in credentials
        // must already be percent-encoded, so the first '/' or '?' after the hosts ends that part.
        var url = MongoUrl.Create(ConnectionString);
        var schemeEnd = ConnectionString.IndexOf("://", StringComparison.Ordinal) + 3;
        var rest = ConnectionString[schemeEnd..];
        var hostsEnd = rest.IndexOfAny(new[] { '/', '?' });
        var hosts = hostsEnd < 0 ? rest : rest[..hostsEnd];
        var queryStart = rest.IndexOf('?');
        var query = queryStart < 0 ? string.Empty : rest[(queryStart + 1)..];

        if (!string.IsNullOrEmpty(url.Username) && string.IsNullOrEmpty(url.AuthenticationSource))
            query = string.IsNullOrEmpty(query) ? "authSource=admin" : query + "&authSource=admin";

        var result = ConnectionString[..schemeEnd] + hosts + "/" + Uri.EscapeDataString(DatabaseName)
            + (string.IsNullOrEmpty(query) ? string.Empty : "?" + query);
        _ = MongoUrl.Create(result); // fail fast if the rebuilt URI is invalid
        return result;
    }
}
