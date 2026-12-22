using Npgsql;
using TodoApi.Data;

namespace TodoApi.Tests;

public class ConnectionStringHelperTests
{
    [Fact]
    public void NormalizeForNpgsql_ConvertsPostgresUriWithQueryParams()
    {
        var uri = "postgresql://demo_user:p%40ssword@ep-test-pooler.aws.neon.tech/neondb?sslmode=require&channel_binding=require";

        var result = ConnectionStringHelper.NormalizeForNpgsql(uri);
        var builder = new NpgsqlConnectionStringBuilder(result);

        Assert.Equal("ep-test-pooler.aws.neon.tech", builder.Host);
        Assert.Equal(5432, builder.Port);
        Assert.Equal("neondb", builder.Database);
        Assert.Equal("demo_user", builder.Username);
        Assert.Equal("p@ssword", builder.Password);
        Assert.Equal(SslMode.Require, builder.SslMode);
        Assert.Equal(ChannelBinding.Require, builder.ChannelBinding);
    }

    [Fact]
    public void NormalizeForNpgsql_LeavesAdoNetStringUnchanged()
    {
        var ado = "Host=localhost;Port=5432;Database=todoapp;Username=postgres;Password=postgres";

        var result = ConnectionStringHelper.NormalizeForNpgsql(ado);

        Assert.Equal(ado, result);
    }
}
