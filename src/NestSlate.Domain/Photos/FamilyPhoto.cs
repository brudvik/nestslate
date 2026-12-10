using NestSlate.Domain.Common;

namespace NestSlate.Domain.Photos;

/// <summary>
/// A family photo for the photo widget. The picture itself lies on disk (never in the database); this records who
/// added it and its size. The portal scales pictures down and re-encodes them before upload, which also drops EXIF
/// data such as where a photo was taken; the server only accepts what passes <see cref="Jpeg.Read"/>.
/// </summary>
public sealed class FamilyPhoto : AggregateRoot
{
    /// <summary>The largest file accepted, in bytes.</summary>
    public const int MaxBytes = 2 * 1024 * 1024;

    /// <summary>The most photos a family can keep.</summary>
    public const int MaxPerFamily = 200;

    /// <summary>The longest side accepted, in pixels; the portal sends at most 1920.</summary>
    public const int MaxSide = 4096;

    private FamilyPhoto() { }

    /// <summary>Records a photo that has been checked.</summary>
    /// <param name="id">The new id.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="uploadedBy">The member who added it.</param>
    /// <param name="size">Width and height from <see cref="Jpeg.Read"/>.</param>
    /// <param name="bytes">The file size.</param>
    /// <param name="nowUtc">The current time.</param>
    public FamilyPhoto(Guid id, Guid familyId, Guid uploadedBy, (int Width, int Height) size, int bytes, DateTime nowUtc)
    {
        Id = id;
        FamilyId = familyId;
        UploadedBy = uploadedBy;
        Width = size.Width;
        Height = size.Height;
        Bytes = bytes;
        UploadedAtUtc = nowUtc;
    }

    /// <summary>The family.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The member who added it; they and family administrators may remove it.</summary>
    public Guid UploadedBy { get; private set; }

    /// <summary>When it was added (UTC).</summary>
    public DateTime UploadedAtUtc { get; private set; }

    /// <summary>Width in pixels.</summary>
    public int Width { get; private set; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; private set; }

    /// <summary>The file size in bytes.</summary>
    public int Bytes { get; private set; }
}
