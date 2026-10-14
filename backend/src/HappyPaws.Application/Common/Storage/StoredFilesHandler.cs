using HappyPaws.Application.Common.Abstractions;

namespace HappyPaws.Application.Common.Storage;

/// <summary>
/// The two storage routes of the local adapter: receiving an upload, and serving a download.
/// <para>
/// The signed token is the whole of the authorisation, as it is for an S3 URL.
/// </para>
/// </summary>
public sealed class StoredFilesHandler(IFileStorage storage)
{
    /// <summary>True when the file was accepted.</summary>
    public async Task<bool> ReceiveAsync(
        string token,
        string? contentType,
        Stream content,
        CancellationToken cancellationToken = default) =>
        await storage.ReceiveAsync(token, contentType, content, cancellationToken) is not null;

    public Task<StoredFile?> OpenAsync(string token, CancellationToken cancellationToken = default) =>
        storage.OpenAsync(token, cancellationToken);
}
