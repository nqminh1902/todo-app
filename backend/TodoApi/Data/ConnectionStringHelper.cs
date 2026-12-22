using Microsoft.AspNetCore.WebUtilities;
using Npgsql;

namespace TodoApi.Data;

public static class ConnectionStringHelper
{
    /// <summary>
    /// Converts a PostgreSQL URI (e.g. from Neon: postgresql://user:pass@host/db?sslmode=require)
    /// into an Npgsql ADO.NET connection string. Returns non-URI strings unchanged.
    /// </summary>
    public static string NormalizeForNpgsql(string connectionString)
    {
        var trimmed = connectionString.Trim();
        if (!trimmed.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) &&
            !trimmed.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed;
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException("Invalid PostgreSQL connection URI format.");
        }

        var userInfo = uri.UserInfo.Split(':', 2);
        var username = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = username,
            Password = password
        };

        var query = QueryHelpers.ParseQuery(uri.Query);
        if (query.TryGetValue("sslmode", out var sslModeRaw) &&
            Enum.TryParse<SslMode>(sslModeRaw.ToString(), ignoreCase: true, out var sslMode))
        {
            builder.SslMode = sslMode;
        }

        if (query.TryGetValue("channel_binding", out var cbRaw) &&
            Enum.TryParse<ChannelBinding>(cbRaw.ToString(), ignoreCase: true, out var channelBinding))
        {
            builder.ChannelBinding = channelBinding;
        }

        return builder.ConnectionString;
    }
}
