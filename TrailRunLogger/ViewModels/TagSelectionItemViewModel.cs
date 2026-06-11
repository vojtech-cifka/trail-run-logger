using CommunityToolkit.Mvvm.ComponentModel;

namespace TrailRunLogger.ViewModels;

public partial class TagSelectionItemViewModel : ObservableObject
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;

    [ObservableProperty]
    private bool _isSelected;
}
