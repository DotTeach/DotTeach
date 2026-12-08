namespace DotTeach.Application.Interfaces;

public interface IFileStorageService
{
    Task<string> SaveAsync(Stream content, string extension, string folder, CancellationToken ct = default);
    Task DeleteAsync(string relativeUrl, CancellationToken ct = default);
}