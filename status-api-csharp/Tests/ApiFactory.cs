using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using StatusApi.Services;

namespace StatusApi.Tests;

public class ApiFactory(params (string Key, string Value)[] settings) : WebApplicationFactory<Program>
{
    public static (string Key, string Value)[] AllServices =>
    [
        ("Services:Greeting", "http://greeting.test"),
        ("Services:Notes", "http://notes.test"),
        ("Services:Files", "http://files.test")
    ];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
            services.AddHttpClient(ServiceChecker.ClientName)
                .ConfigurePrimaryHttpMessageHandler(() => new FakeServicesHandler()));
    }
}
