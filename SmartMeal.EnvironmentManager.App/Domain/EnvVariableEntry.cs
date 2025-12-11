namespace SmartMeal.EnvironmentManager.App.Domain;

public sealed record EnvVariableEntry(
  string Name,
  string? CurrentValue,
  string? DefaultValue,
  string Comment,
  bool IsDirty);
