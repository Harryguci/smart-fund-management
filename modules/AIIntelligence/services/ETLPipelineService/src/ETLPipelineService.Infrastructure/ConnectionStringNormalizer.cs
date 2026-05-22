namespace ETLPipelineService.Infrastructure;

/// <summary>
/// Converts docker .env URI forms (postgresql://, redis://) to formats expected by Npgsql and StackExchange.Redis.
/// </summary>
public static class ConnectionStringNormalizer
{
    public static string ToNpgsql(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return string.Empty;
        }

        var value = connectionString.Trim();
        if (!value.StartsWith("postgres", StringComparison.OrdinalIgnoreCase))
        {
            return value;
        }

        if (!value.Contains("://", StringComparison.Ordinal))
        {
            return value;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
        {
            return value;
        }

        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
        var database = uri.AbsolutePath.TrimStart('/');
        var port = uri.Port > 0 ? uri.Port : 5432;

        return string.Join(
            ";",
            $"Host={uri.Host}",
            $"Port={port}",
            $"Database={database}",
            $"Username={username}",
            $"Password={password}",
            "SSL Mode=Prefer",
            "Trust Server Certificate=true");
    }

    public static string ToRedisConfiguration(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "localhost:6379";
        }

        var config = value.Trim();
        if (!config.StartsWith("redis://", StringComparison.OrdinalIgnoreCase))
        {
            return config;
        }

        if (!Uri.TryCreate(config, UriKind.Absolute, out var uri))
        {
            return config;
        }

        var port = uri.Port > 0 ? uri.Port : 6379;
        var parts = new List<string> { $"{uri.Host}:{port}" };

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            var segments = uri.UserInfo.Split(':', 2);
            var password = segments.Length > 1 ? Uri.UnescapeDataString(segments[1]) : Uri.UnescapeDataString(segments[0]);
            if (!string.IsNullOrEmpty(password))
            {
                parts.Add($"password={password}");
            }
        }

        var db = uri.AbsolutePath.TrimStart('/');
        if (!string.IsNullOrEmpty(db) && int.TryParse(db, out var dbIndex))
        {
            parts.Add($"defaultDatabase={dbIndex}");
        }

        return string.Join(",", parts);
    }
}
