using System.ComponentModel;
using Alghoritm_lab5.App.ViewModels;
using Avalonia;
using Avalonia.Controls;

namespace Alghoritm_lab5.App.Views;

public sealed partial class GraphLabView : UserControl
{
    private INotifyPropertyChanged? _viewModel;

    public GraphLabView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        }

        _viewModel = DataContext as INotifyPropertyChanged;

        if (_viewModel is not null)
        {
            _viewModel.PropertyChanged += OnViewModelPropertyChanged;
        }
    }

    /// <summary>При смене шага пояснение всегда показывается с начала.</summary>
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(GraphLaboratoryViewModel.CurrentStep) or nameof(GraphLaboratoryViewModel.CurrentStepIndex))
        {
            DetailScroll.Offset = default;
        }
    }
}
