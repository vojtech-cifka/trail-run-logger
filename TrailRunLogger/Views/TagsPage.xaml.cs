using Microsoft.Extensions.DependencyInjection;
using TrailRunLogger.ViewModels;

namespace TrailRunLogger.Views;

public partial class TagsPage : ContentPage
{
    private readonly TagsViewModel _viewModel;

    public TagsPage()
    {
        InitializeComponent();
        _viewModel = ResolveRequiredService<TagsViewModel>();
        BindingContext = _viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await _viewModel.LoadTagsAsync();
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        await _viewModel.AddTagAsync();
    }

    private async void OnEditClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not Guid tagId)
        {
            return;
        }

        var tag = _viewModel.Tags.FirstOrDefault(t => t.Id == tagId);
        if (tag is null)
        {
            return;
        }

        var newName = await DisplayPromptAsync("Rename tag", "Enter a new tag name:", initialValue: tag.Name);
        if (newName is null)
        {
            return;
        }

        await _viewModel.RenameTagAsync(tagId, newName);
    }

    private async void OnDeleteClicked(object? sender, EventArgs e)
    {
        if (sender is not Button button || button.CommandParameter is not Guid tagId)
        {
            return;
        }

        var shouldDelete = await DisplayAlertAsync(
            "Delete tag",
            "Do you really want to delete this tag?",
            "Delete",
            "Cancel");
        if (!shouldDelete)
        {
            return;
        }

        await _viewModel.DeleteTagAsync(tagId);
    }

    private static T ResolveRequiredService<T>() where T : notnull
    {
        var services = Application.Current?.Handler?.MauiContext?.Services
            ?? throw new InvalidOperationException("Service provider is not available.");
        return services.GetRequiredService<T>();
    }
}
