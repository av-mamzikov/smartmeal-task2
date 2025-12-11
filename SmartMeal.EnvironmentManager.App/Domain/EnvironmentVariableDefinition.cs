namespace SmartMeal.EnvironmentManager.App.Domain;

public sealed record EnvironmentVariableDefinition(
  string Name,
  string? Comment,
  string? DefaultValue);
