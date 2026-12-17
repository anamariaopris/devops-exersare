using System.Text.RegularExpressions;
using FilesApi.Errors;
using FilesApi.Options;
using FilesApi.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpLogging;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Options;

const long RequestLimitBytes = 101L * 1024 * 1024;

WebApplication app;

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Services.AddOptions<StorageOptions>()
        .Bind(builder.Configuration.GetSection(StorageOptions.Section))
        .ValidateDataAnnotations()
        .ValidateOnStart();
    builder.Services.Configure<FormOptions>(form => form.MultipartBodyLengthLimit = RequestLimitBytes);
    builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = RequestLimitBytes);

    builder.Services.AddSingleton<FileService>();
    builder.Services.AddControllers();
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<ApiExceptionHandler>();
    builder.Services.AddHealthChecks().AddCheck<StorageHealthCheck>("storage");
    builder.Services.AddEndpointsApiExplorer();
    builder.Services.AddSwaggerGen();
    builder.Services.AddHttpLogging(options => options.LoggingFields =
        HttpLoggingFields.RequestMethod | HttpLoggingFields.RequestPath |
        HttpLoggingFields.ResponseStatusCode | HttpLoggingFields.Duration);

    app = builder.Build();

    app.Services.GetRequiredService<IStartupValidator>().Validate();
    app.Services.GetRequiredService<FileService>().EnsureReady();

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
