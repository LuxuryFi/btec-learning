using MongoDB.Driver;

namespace DigitalAccessibilityResearch1.Data;

/// <summary>Turns common MongoDB connection failures into actionable setup hints.</summary>
public static class MongoStartupErrors
{
    public static bool TryExplain(Exception ex, out string hint)
    {
        hint = ex switch
        {
            MongoAuthenticationException =>
                "MongoDB rejected the username/password in MongoDb:ConnectionString. Check the Atlas 'Database Access' user " +
                "and URL-encode special characters in the password. See README_MONGODB_SETUP.md.",
            TimeoutException =>
                "Could not reach MongoDB. Check that your current IP address is allowed in Atlas 'Network Access', the cluster " +
                "is not paused, your network allows outbound port 27017, and MongoDb:ConnectionString is correct. See README_MONGODB_SETUP.md.",
            MongoConfigurationException =>
                "MongoDb:ConnectionString is not a valid MongoDB URI. Copy it again from Atlas (Connect > Drivers). See README_MONGODB_SETUP.md.",
            _ => string.Empty
        };
        return hint.Length > 0;
    }
}
