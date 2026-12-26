namespace BinggoWallpapers.Services.Contracts;

public interface ILoggingSelectorService
{
    long FolderSizeInBytes { get; }
    Task InitializeAsync();
    void CleanUpOldLogs();
}
