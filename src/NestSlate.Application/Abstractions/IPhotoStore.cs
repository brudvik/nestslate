namespace NestSlate.Application.Abstractions;

/// <summary>
/// Where family photos lie: files on disk under the data folder, named only by family and photo id, so no name from a
/// user ever becomes part of a path.
/// </summary>
public interface IPhotoStore
{
    /// <summary>Saves a checked photo.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="photoId">The photo.</param>
    /// <param name="jpeg">The file.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>A task.</returns>
    Task SaveAsync(Guid familyId, Guid photoId, ReadOnlyMemory<byte> jpeg, CancellationToken ct);

    /// <summary>Opens a photo for reading.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="photoId">The photo.</param>
    /// <returns>The file, or <c>null</c> when it is gone.</returns>
    Stream? Open(Guid familyId, Guid photoId);

    /// <summary>Removes a photo; a missing file is not an error.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="photoId">The photo.</param>
    void Delete(Guid familyId, Guid photoId);
}
