namespace Alghoritm_lab5.App.ViewModels;

public sealed class MainWindowViewModel
{
    public MainWindowViewModel()
    {
        Traversal = new GraphLaboratoryViewModel(LabTask.Traversal);
        MaxFlow = new GraphLaboratoryViewModel(LabTask.MaxFlow);
        Mst = new GraphLaboratoryViewModel(LabTask.Mst);
        ShortestPath = new GraphLaboratoryViewModel(LabTask.ShortestPath);
    }

    public GraphLaboratoryViewModel Traversal { get; }

    public GraphLaboratoryViewModel MaxFlow { get; }

    public GraphLaboratoryViewModel Mst { get; }

    public GraphLaboratoryViewModel ShortestPath { get; }
}
