using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;
using StatusApi.Errors;
using StatusApi.Options;
using StatusApi.Services;

WebApplication app;

try
{
    var builder = WebApplication.CreateBuilder(args);

    foreach (var key in new[] { "Services:Greeting", "Services:Notes", "Services:Files" })
    {
        if (string.IsNullOrWhiteSpace(builder.Configuration[key]))
        {
            throw new InvalidOperationException($"{key} is missing.");
        }
    }

    builder.Services.AddOptions<ServicesOptions>()
        .Bind(builder.Configuration.GetSection(ServicesOptions.Section))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddOptions<HttpOptions>()
        .Bind(builder.Configuration.GetSection(HttpOptions.Section))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.AddOptions<StatusOptions>()
        .Bind(builder.Configuration.GetSection(StatusOptions.Section))
        .ValidateOnStart();

    builder.Services.AddHttpClient(ServiceChecker.ClientName, client => client.Timeout = Timeout.InfiniteTimeSpan);
    builder.Services.AddSingleton<ServiceChecker>();
    builder.Services.AddControllers();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddHealthChecks().AddCheck<ServicesHealthCheck>("services");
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
