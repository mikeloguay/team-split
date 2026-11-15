namespace TeamSplit.Api;

public static class DatabaseConnection
{
    /// <summary>
    /// Converts a PostgreSQL URL (postgres://user:pass@host:port/db?sslmode=...)
    /// into an Npgsql connection string. Plain connection strings pass through.
    /// </summary>
    public static string FromUrl(string databaseUrl)
    {
        if (!databaseUrl.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase) &&
            !databaseUrl.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase))
        {
            return databaseUrl;
        }

        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':', 2);
        var host = uri.Host;
        var port = uri.IsDefaultPort ? 5432 : uri.Port;
        var database = uri.AbsolutePath.TrimStart('/');
        var query = System.Web.HttpUtility.ParseQueryString(uri.Query);
        var sslMode = query["sslmode"] switch
        {
            "require" or "verify-ca" or "verify-full" => "Require",
            "disable" => "Disable",
            _ => "Prefer"
        };

        return $"Host={host};Port={port};Database={database};Username={userInfo[0]};Password={userInfo[1]};SSL Mode={sslMode};Trust Server Certificate=true";
    }
}
