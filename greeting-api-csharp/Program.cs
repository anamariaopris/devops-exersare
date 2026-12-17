using System.Text.RegularExpressions;
using GreetingApi.Errors;
using GreetingApi.Options;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

WebApplication app;

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddOptions<AppOptions>()
        .Bind(builder.Configuration.GetSection(AppOptions.Section))
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services.AddControllers();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddHealthChecks();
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
