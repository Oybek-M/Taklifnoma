namespace Taklifnoma.Application.Media;

public interface IBlobStore
{
    Task PutAsync(string key, Stream content, CancellationToken ct = default);
    Task<Stream?> OpenReadAsync(string key, CancellationToken ct = default);
    Task DeleteAsync(string key, CancellationToken ct = default);
    bool Exists(string key);
}
