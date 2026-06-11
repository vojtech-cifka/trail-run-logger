namespace TrailRunLogger.Services.Abstractions;

public interface IAppNavigationService
{
    Task ShowLoginAsync();
    Task OpenRegisterAsync();
    Task CloseRegisterAsync();
    Task CloseLoginAsync();
    Task OpenActivityEditorAsync(Guid? activityId = null);
    Task CloseCurrentPageAsync();
}
