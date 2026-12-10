using NestSlate.Application.Abstractions;

namespace NestSlate.Infrastructure.Photos;

/// <summary><see cref="IPhotoStore"/> in <c>{DataPath}/photos/{family}/{photo}.jpg</c>.</summary>
/// <param name="root">The photos folder.</param>
internal sealed class FilePhotoStore(string root) : IPhotoStore
{
    /// <inheritdoc />
    public async Task SaveAsync(Guid familyId, Guid photoId, ReadOnlyMemory<byte> jpeg, CancellationToken ct)
    {
        var path = PathOf(familyId, photoId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        // Written beside and moved into place, so a reader never sees half a picture.
        var temp = path + ".tmp";
        await File.WriteAllBytesAsync(temp, jpeg.ToArray(), ct);
        File.Move(temp, path, overwrite: true);
    }

    /// <inheritdoc />
    public Stream? Open(Guid familyId, Guid photoId)
    {
        var path = PathOf(familyId, photoId);
        return File.Exists(path) ? new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 64 * 1024, useAsync: true) : null;
    }

    /// <inheritdoc />
    public void Delete(Guid familyId, Guid photoId)
    {
        var path = PathOf(familyId, photoId);
        if (File.Exists(path)) File.Delete(path);
    }

    private string PathOf(Guid familyId, Guid photoId) => Path.Combine(root, familyId.ToString("N"), photoId.ToString("N") + ".jpg");
}
