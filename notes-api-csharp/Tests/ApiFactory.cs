using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using MySqlConnector;
using Testcontainers.MySql;

namespace NotesApi.Tests;

public class MySqlFixture : IAsyncLifetime
{
    private readonly MySqlContainer mysql = new MySqlBuilder("mysql:8.4").WithUsername("root").Build();

    public Task InitializeAsync() => mysql.StartAsync();

    Task IAsyncLifetime.DisposeAsync() => mysql.DisposeAsync().AsTask();

    public string NewDatabaseConnectionString() =>
        new MySqlConnectionStringBuilder(mysql.GetConnectionString()) { Database = $"notes_{Guid.NewGuid():N}" }.ConnectionString;
}

[CollectionDefinition("mysql")]
public class MySqlCollection : ICollectionFixture<MySqlFixture>;

public class ApiFactory(string connectionString, params (string Key, string Value)[] settings) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", connectionString);
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }
    }
}
