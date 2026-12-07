using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Alghoritm_lab5.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    public MainWindowViewModel()
    {
        Traversal = new GraphLaboratoryViewModel(LabTask.Traversal);
        MaxFlow = new GraphLaboratoryViewModel(LabTask.MaxFlow);
        Mst = new GraphLaboratoryViewModel(LabTask.Mst);
        ShortestPath = new GraphLaboratoryViewModel(LabTask.ShortestPath);
    }

    [ObservableProperty]
    private bool _isLightTheme;

    public GraphLaboratoryViewModel Traversal { get; }

    public GraphLaboratoryViewModel MaxFlow { get; }

    public GraphLaboratoryViewModel Mst { get; }

    public GraphLaboratoryViewModel ShortestPath { get; }

    /// <summary>Подпись кнопки: показывает тему, на которую переключится приложение.</summary>
    public string ThemeToggleText => IsLightTheme ? "☾ Тёмная тема" : "☀ Светлая тема";

    partial void OnIsLightThemeChanged(bool value) => OnPropertyChanged(nameof(ThemeToggleText));

    [RelayCommand]
    private void ToggleTheme()
    {
        IsLightTheme = !IsLightTheme;

        if (Application.Current is { } application)
        {
            application.RequestedThemeVariant = IsLightTheme ? ThemeVariant.Light : ThemeVariant.Dark;
        }
    }
}
