using TodoApi.Configuration;

namespace TodoApi.Tests;

public class DotEnvLoaderTests
{
    [Fact]
    public void LoadLocalIfDevelopment_LoadsMissingVarsAndDoesNotOverwriteExisting()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"dotenv_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        var envKeyNew = $"TODOAPI_TEST_NEW_{Guid.NewGuid():N}";
        var envKeyExisting = $"TODOAPI_TEST_EXISTING_{Guid.NewGuid():N}";
        var originalAspNetEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        try
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
            Environment.SetEnvironmentVariable(envKeyExisting, "from-os");

            File.WriteAllText(Path.Combine(tempDir, ".env"), $"""
                # Comment line
                {envKeyNew}="hello-local"
                {envKeyExisting}=from-dotenv
                """);

            DotEnvLoader.LoadLocalIfDevelopment(tempDir);

            Assert.Equal("hello-local", Environment.GetEnvironmentVariable(envKeyNew));
            Assert.Equal("from-os", Environment.GetEnvironmentVariable(envKeyExisting));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", originalAspNetEnv);
            Environment.SetEnvironmentVariable(envKeyNew, null);
            Environment.SetEnvironmentVariable(envKeyExisting, null);
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadLocalIfDevelopment_SkipsWhenProduction()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"dotenv_prod_test_{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);

        var envKey = $"TODOAPI_TEST_PROD_{Guid.NewGuid():N}";
        var originalAspNetEnv = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        try
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production");
            File.WriteAllText(Path.Combine(tempDir, ".env"), $"{envKey}=should-not-load\n");

            DotEnvLoader.LoadLocalIfDevelopment(tempDir);

            Assert.Null(Environment.GetEnvironmentVariable(envKey));
        }
        finally
        {
            Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", originalAspNetEnv);
            Environment.SetEnvironmentVariable(envKey, null);
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
