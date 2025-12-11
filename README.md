# SmartMeal Environment Variable Manager

Приложение позволяет просматривать и редактировать пользовательские переменные среды Windows на основе описания в конфигурационном файле `appsettings.json`.

## Требования

- Windows 10/11 x64
- .NET SDK 8.0


## Сборка

```pwsh
cd .\issue_2

# Сборка в Debug
dotnet build .\SmartMeal.EnvironmentManager.sln -c Debug
```

## Запуск

```pwsh
cd .\issue_2

dotnet run -c Debug --project .\SmartMeal.EnvironmentManager.App\SmartMeal.EnvironmentManager.App.csproj
```

Приложение читает `appsettings.json` из проекта `App` и отображает таблицу переменных среды пользователя.

## Публикация (win-x64)

```pwsh
cd .\issue_2

dotnet publish .\SmartMeal.EnvironmentManager.App\SmartMeal.EnvironmentManager.App.csproj `
  -c Release `
  -r win-x64 `
  --self-contained false `
  -o .\publish\win-x64
```

## Настройка переменных среды

Список переменных и значения по умолчанию задаются в `SmartMeal.EnvironmentManager.App/appsettings.json` в секции `EnvironmentVariables`.

- `Name` — имя переменной среды
- `Comment` — комментарий (отображается только в UI)
- `DefaultValue` — значение по умолчанию
