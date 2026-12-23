using Clinora.Entities.Common;
using Clinora.Entities.Exceptions;

namespace Clinora.Entities.Clinical;

/// <summary>One picture of an imaging examination, kept in the database so that a backup contains it.</summary>
public sealed class ImagingImage : BaseEntity
{
    public const int MaxBytes = 10 * 1024 * 1024;

    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF];

    public Guid ImagingOrderId { get; private set; }

    public ImagingOrder? ImagingOrder { get; private set; }

    /// <summary>Pictures keep the order in which they were added.</summary>
    public int Position { get; private set; }

    public string FileName { get; private set; } = string.Empty;

    public byte[] Content { get; private set; } = [];

    /// <summary>Judged by the first bytes: the ending of a file name proves nothing.</summary>
    public static bool IsPicture(ReadOnlySpan<byte> content) => content.StartsWith(Png) || content.StartsWith(Jpeg);

    internal static ImagingImage For(ImagingOrder order, int position, string fileName, byte[] content)
    {
        if (!IsPicture(content))
        {
            throw new DomainException($"{fileName} bir JPG veya PNG görüntüsü değil.");
        }

        if (content.Length > MaxBytes)
        {
            throw new DomainException($"{fileName} çok büyük; bir görüntü en fazla {MaxBytes / 1024 / 1024} MB olabilir.");
        }

        return new ImagingImage { ImagingOrderId = order.Id, Position = position, FileName = fileName, Content = content };
    }
}
