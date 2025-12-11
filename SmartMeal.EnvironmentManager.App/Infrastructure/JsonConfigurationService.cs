using System.IO;
using Microsoft.Extensions.Configuration;
using Serilog;
using SmartMeal.EnvironmentManager.App.Domain;

namespace SmartMeal.EnvironmentManager.App.Infrastructure;

internal sealed class JsonConfigurationService : IConfigurationService
{
    private readonly IConfigurationRoot _configurationRoot;

    public JsonConfigurationService(IConfigurationRoot configurationRoot)
    {
        _configurationRoot = configurationRoot;
    }

    public IReadOnlyList<EnvironmentVariableDefinition> GetEnvironmentVariableDefinitions()
    {
        var section = _configurationRoot.GetSection("EnvironmentVariables");
        if (!section.Exists())
        {
            return [];
        }

        var result = new List<EnvironmentVariableDefinition>();

        foreach (var child in section.GetChildren())
        {
            var name = child["Name"];
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var comment = child["Comment"];
            var defaultValue = child["DefaultValue"];

            result.Add(new EnvironmentVariableDefinition(name, comment, defaultValue));
        }

        // При дубликатах имён берём первую запись, остальные отбрасываем.
        return result
            .GroupBy(d => d.Name, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToArray();
    }
}

internal sealed class EnvironmentVariableService : IEnvironmentVariableService
{
    private readonly IAppLogger _logger;

    public EnvironmentVariableService(IAppLogger logger)
    {
        _logger = logger;
    }

    public IReadOnlyList<EnvVariableEntry> Load(IReadOnlyList<EnvironmentVariableDefinition> definitions)
    {
        var result = new List<EnvVariableEntry>(definitions.Count);

        foreach (var def in definitions)
        {
            var currentValue = Environment.GetEnvironmentVariable(def.Name, EnvironmentVariableTarget.User);

            if (currentValue is null)
            {
                currentValue = def.DefaultValue ?? string.Empty;
            }

            result.Add(new EnvVariableEntry(
                def.Name,
                currentValue,
                def.DefaultValue,
                def.Comment ?? string.Empty,
                IsDirty: false));
        }

        return result;
    }

    public void Save(IReadOnlyList<EnvVariableEntry> entries)
    {
        foreach (var entry in entries)
        {
            if (!entry.IsDirty)
            {
                continue;
            }

            var oldValue = Environment.GetEnvironmentVariable(entry.Name, EnvironmentVariableTarget.User);
            var correlationId = Guid.NewGuid().ToString("N");

            try
            {
                Environment.SetEnvironmentVariable(entry.Name, entry.CurrentValue, EnvironmentVariableTarget.User);

                _logger.LogEnvironmentVariableChange(
                    entry.Name,
                    oldValue,
                    entry.CurrentValue,
                    action: "Save",
                    result: "Success",
                    correlationId: correlationId);
            }
            catch (Exception ex)
            {
                _logger.LogEnvironmentVariableChange(
                    entry.Name,
                    oldValue,
                    entry.CurrentValue,
                    action: "Save",
                    result: "Error",
                    correlationId: correlationId);

                _logger.Error($"Failed to save environment variable '{entry.Name}'.", ex);
                throw;
            }
        }
    }
}

internal sealed class SerilogAppLogger : IAppLogger
{
    private readonly ILogger _logger;

    public SerilogAppLogger()
    {
        var baseLogPath = GetLogDirectory();
        var logFilePath = Path.Combine(baseLogPath, "test-sms-wpf-app-.log");

        _logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                logFilePath,
                rollingInterval: RollingInterval.Day,
                outputTemplate:
                "{Timestamp:o} {Level:u3} EnvVar {Action} Name={Name} OldValue={OldValue} NewValue={NewValue} Result={Result} CorrelationId={CorrelationId}")
            .CreateLogger();
    }

    private static string GetLogDirectory()
    {
        try
        {
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrWhiteSpace(localAppData))
            {
                var dir = Path.Combine(localAppData, "SmartMeal", "Logs");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }
        catch
        {
            // Фоллбэк ниже.
        }

        var appDir = AppContext.BaseDirectory ?? Directory.GetCurrentDirectory();
        var fallback = Path.Combine(appDir, "Logs");
        Directory.CreateDirectory(fallback);
        return fallback;
    }

    public void Info(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            _logger.Information(message);
        }
        else
        {
            _logger.Information(exception, message);
        }
    }

    public void Warning(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            _logger.Warning(message);
        }
        else
        {
            _logger.Warning(exception, message);
        }
    }

    public void Error(string message, Exception? exception = null)
    {
        if (exception is null)
        {
            _logger.Error(message);
        }
        else
        {
            _logger.Error(exception, message);
        }
    }

    public void LogEnvironmentVariableChange(
        string name,
        string? oldValue,
        string? newValue,
        string action,
        string result,
        string correlationId)
    {
        _logger.Information(
            "EnvVar {Action} Name={Name} OldValue={OldValue} NewValue={NewValue} Result={Result} CorrelationId={CorrelationId}",
            action,
            name,
            oldValue,
            newValue,
            result,
            correlationId);
    }

}

public static class ServiceFactory
{
    public static IAppLogger CreateLogger()
    {
        return new SerilogAppLogger();
    }

    public static IConfigurationService CreateConfigurationService(IConfigurationRoot configurationRoot)
    {
        return new JsonConfigurationService(configurationRoot);
    }

    public static IConfigurationRoot CreateConfigurationRoot()
    {
        return new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();
    }

    public static IEnvironmentVariableService CreateEnvironmentVariableService(IAppLogger logger)
    {
        return new EnvironmentVariableService(logger);
    }
}
