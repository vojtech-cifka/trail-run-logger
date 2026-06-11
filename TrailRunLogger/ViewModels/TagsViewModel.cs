using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using TrailRunLogger.Models;
using TrailRunLogger.Services.Abstractions;

namespace TrailRunLogger.ViewModels;

public partial class TagsViewModel : ObservableObject
{
    private readonly ITagService _tagService;

    public ObservableCollection<Tag> Tags { get; } = new();

    [ObservableProperty]
    private string _title = "Tags";

    [ObservableProperty]
    private string _newTagName = string.Empty;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    public TagsViewModel(ITagService tagService)
    {
        _tagService = tagService;
    }

    public async Task LoadTagsAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var tags = await _tagService.GetTagsAsync(cancellationToken);
            Tags.Clear();
            foreach (var tag in tags)
            {
                Tags.Add(tag);
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task AddTagAsync(CancellationToken cancellationToken = default)
    {
        ErrorMessage = string.Empty;
        try
        {
            await _tagService.CreateTagAsync(NewTagName, cancellationToken);
            NewTagName = string.Empty;
            await LoadTagsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public async Task RenameTagAsync(Guid tagId, string newName, CancellationToken cancellationToken = default)
    {
        ErrorMessage = string.Empty;
        try
        {
            await _tagService.UpdateTagAsync(tagId, newName, cancellationToken);
            await LoadTagsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }

    public async Task DeleteTagAsync(Guid tagId, CancellationToken cancellationToken = default)
    {
        ErrorMessage = string.Empty;
        try
        {
            await _tagService.DeleteTagAsync(tagId, cancellationToken);
            await LoadTagsAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            ErrorMessage = ex.Message;
        }
    }
}
