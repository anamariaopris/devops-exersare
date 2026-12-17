using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Options;

namespace NoteCloud.Tests;

public class StartupTests
{
    [Fact]
    public void Startup_WithoutJwtKey_FailsWithOptionsValidationException()
    {
        // Arrange
        using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionStrings:Default", "server=localhost;port=1;database=none;user=none;password=none");
            builder.UseSetting("Jwt:Key", "");
        });

        // Act
        var exception = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());

        // Assert
        Assert.Contains("Key", exception.Message);
    }
}
