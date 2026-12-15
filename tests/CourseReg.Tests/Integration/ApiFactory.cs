using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace CourseReg.Tests.Integration;

public class ApiFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"coursereg-test-{Guid.NewGuid()}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "");
        builder.UseSetting("InMemoryDatabaseName", _dbName);
        builder.UseSetting("JwtSettings:Secret", "test-jwt-secret-key-at-least-32-bytes-long-123456");
        builder.UseSetting("JwtSettings:Issuer", "CourseReg");
        builder.UseSetting("JwtSettings:Audience", "CourseReg");
        builder.UseSetting("JwtSettings:ExpiryMinutes", "60");
        builder.UseSetting("JwtSettings:RefreshTokenDays", "7");
        builder.UseSetting("QrSettings:Secret", "test-qr-secret-key-at-least-32-bytes-long-123456");
        builder.UseSetting("QrSettings:ExpiryMinutes", "15");
    }
}
