using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace TinyAgent.Core.Logging;

public static class LoggingExtensions
{
    public static void AddSerilogLogging(this HostApplicationBuilder builder)
    {
        Log.Logger = new LoggerConfiguration().CreateBootstrapLogger();

        LogOptions options = builder.Configuration.GetRequiredSection(LogOptions.SectionName).Get<LogOptions>()
            ?? throw new InvalidOperationException($"Missing configuration for {LogOptions.SectionName}");
        string timestamp = new DateTimeProvider().GetTimestamp();
        string logPath = Path.Combine(options.Directory, $"log-{timestamp}.txt");

        builder.Services.AddSerilog((services, loggerConfiguration) => loggerConfiguration
            .ReadFrom.Configuration(builder.Configuration)
            .ReadFrom.Services(services)
            .WriteTo.File(logPath));
    }
}

