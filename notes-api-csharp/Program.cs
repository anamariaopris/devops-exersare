using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NotesApi.Data;
using NotesApi.Errors;
using NotesApi.Options;
using NotesApi.Services;

WebApplication app;

try
{
    var builder = WebApplication.CreateBuilder(args);

    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException("ConnectionStrings:DefaultConnection is missing.");
    }

    builder.Services.AddOptions<SeedOptions>()
        .Bind(builder.Configuration.GetSection(SeedOptions.Section))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddOptions<FeaturesOptions>()
        .Bind(builder.Configuration.GetSection(FeaturesOptions.Section))
        .ValidateOnStart();
    builder.Services.AddOptions<PagingOptions>()
        .Bind(builder.Configuration.GetSection(PagingOptions.Section))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddOptions<NoteLimitsOptions>()
        .Bind(builder.Configuration.GetSection(NoteLimitsOptions.Section))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services.AddDbContext<AppDbContext>(options => options.UseMySql(
        connectionString, new MySqlServerVersion(new Version(8, 4, 0)), mySql => mySql.EnableRetryOnFailure(maxRetryCount: 3)));
    builder.Services.AddScoped<NoteService>();
    builder.Services.AddScoped<NoteSeeder>();
    builder.Services.AddControllers();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddHttpLogging(options => options.LoggingFields =
        HttpLoggingFields.RequestMethod | HttpLoggingFields.RequestPath |
        HttpLoggingFields.ResponseStatusCode | HttpLoggingFields.Duration);

    app = builder.Build();

    app.Services.GetRequiredService<IStartupValidator>().Validate();

    var forwardedHeaders = new ForwardedHeadersOptions { ForwardedHeaders = ForwardedHeaders.XForwardedPrefix };
    forwardedHeaders.KnownIPNetworks.Clear();
    forwardedHeaders.KnownProxies.Clear();
    app.UseForwardedHeaders(forwardedHeaders);

    app.UseHttpLogging();
    app.UseExceptionHandler();
    app.UseStatusCodePages();
    app.UseSwagger();
    app.UseSwaggerUI();
    app.MapControllers();
    app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
    app.MapHealthChecks("/health/ready");

    using (var scope = app.Services.CreateScope())
    {
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("StartupMigration");
        logger.LogInformation("Applying EF Core migrations...");
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        logger.LogInformation("EF Core migrations applied successfully.");
        await scope.ServiceProvider.GetRequiredService<NoteSeeder>().SeedAsync();
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Startup failed: {Describe(ex)}");
    return 1;
}

app.Run();
return 0;

static string Describe(Exception ex)
{
    if (ex is OptionsValidationException validation)
    {
        return string.Join(" ", validation.Failures.Select(failure => Regex.Replace(
            failure, @"^DataAnnotation validation failed for '[^']*' members: '[^']*' with the error: '(.*)'\.$", "$1")));
    }

    return ex.GetBaseException().Message.ReplaceLineEndings(" ");
}

public partial class Program;
