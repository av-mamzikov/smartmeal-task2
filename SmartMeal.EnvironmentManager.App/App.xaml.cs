using System;
using System.Configuration;
using System.Data;
using System.Windows;

namespace SmartMeal.EnvironmentManager.App;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        try
        {
            base.OnStartup(e);

            var mainWindow = new MainWindow();
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                "Не удалось запустить приложение: ошибка чтения конфигурации или инициализации сервисов. Подробности см. в логах, если они доступны.\n\n" + ex.Message,
                "SmartMeal Environment Manager",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            Shutdown(1);
        }
    }
}

