namespace SmartMeal.EnvironmentManager.App.Domain;

public interface IConfigurationService
{
    IReadOnlyList<EnvironmentVariableDefinition> GetEnvironmentVariableDefinitions();
}

public interface IEnvironmentVariableService
{
    IReadOnlyList<EnvVariableEntry> Load(IReadOnlyList<EnvironmentVariableDefinition> definitions);

    void Save(IReadOnlyList<EnvVariableEntry> entries);
}

public interface IAppLogger
{
    void Info(string message, Exception? exception = null);

    void Warning(string message, Exception? exception = null);

    void Error(string message, Exception? exception = null);

    void LogEnvironmentVariableChange(
        string name,
        string? oldValue,
        string? newValue,
        string action,
        string result,
        string correlationId);
}
