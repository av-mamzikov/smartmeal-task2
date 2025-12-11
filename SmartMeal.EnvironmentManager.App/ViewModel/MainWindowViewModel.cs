using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using SmartMeal.EnvironmentManager.App.Domain;
using SmartMeal.EnvironmentManager.App.Infrastructure;

namespace SmartMeal.EnvironmentManager.App;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly IConfigurationService _configurationService;
    private readonly IEnvironmentVariableService _environmentVariableService;

    public ObservableCollection<EnvVariableRowViewModel> Variables { get; } = [];

    public ICommand LoadCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand ResetCommand { get; }
    public ICommand SaveCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public MainWindowViewModel()
    {
      var logger = ServiceFactory.CreateLogger();
        var configurationRoot = ServiceFactory.CreateConfigurationRoot();
        _configurationService = ServiceFactory.CreateConfigurationService(configurationRoot);
        _environmentVariableService = ServiceFactory.CreateEnvironmentVariableService(logger);

        LoadCommand = new RelayCommand(_ => Load());
        RefreshCommand = new RelayCommand(_ => Load());
        ResetCommand = new RelayCommand(_ => ResetToDefaults());
        SaveCommand = new RelayCommand(_ => Save());

        Load();
    }

    private void Load()
    {
        Variables.Clear();

        var definitions = _configurationService.GetEnvironmentVariableDefinitions();
        var entries = _environmentVariableService.Load(definitions);

        foreach (var entry in entries)
        {
            Variables.Add(new EnvVariableRowViewModel(entry));
        }
    }

    private void ResetToDefaults()
    {
        foreach (var row in Variables)
        {
            row.ResetToDefault();
        }
    }

    private void Save()
    {
        var entries = Variables
            .Select(v => v.ToEntry())
            .ToArray();

        try
        {
            _environmentVariableService.Save(entries);

            foreach (var row in Variables)
            {
                row.AcceptChanges();
            }
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                "Не удалось сохранить переменные среды. Проверьте права доступа и попробуйте ещё раз.\n\n" + ex.Message,
                "SmartMeal Environment Manager",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class EnvVariableRowViewModel : INotifyPropertyChanged
{
    private string? _currentValue;
    private bool _isDirty;

    public string Name { get; }
    public string? DefaultValue { get; }
    public string Comment { get; }

    public string? CurrentValue
    {
        get => _currentValue;
        set
        {
            if (_currentValue == value)
            {
                return;
            }

            _currentValue = value;
            IsDirty = true;
            OnPropertyChanged();
        }
    }

    public bool IsDirty
    {
        get => _isDirty;
        private set
        {
            if (_isDirty == value)
            {
                return;
            }

            _isDirty = value;
            OnPropertyChanged();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public EnvVariableRowViewModel(EnvVariableEntry entry)
    {
        Name = entry.Name;
        DefaultValue = entry.DefaultValue;
        Comment = entry.Comment;
        _currentValue = entry.CurrentValue;
        _isDirty = entry.IsDirty;
    }

    public EnvVariableEntry ToEntry()
    {
        return new EnvVariableEntry(Name, CurrentValue, DefaultValue, Comment, IsDirty);
    }

    public void ResetToDefault()
    {
        CurrentValue = DefaultValue;
    }

    public void AcceptChanges()
    {
        IsDirty = false;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

internal sealed class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public event EventHandler? CanExecuteChanged;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
    {
        return _canExecute?.Invoke(parameter) ?? true;
    }

    public void Execute(object? parameter)
    {
        _execute(parameter);
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
