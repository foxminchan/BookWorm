using System.Collections.Frozen;

namespace BookWorm.Catalog.Features.Books;

internal static class ImageRules
{
    private const int MaxFileSize = 1048576;

    private static readonly FrozenDictionary<string, FrozenSet<string>> _allowedTypes =
        new Dictionary<string, FrozenSet<string>>
        {
            [MediaTypeNames.Image.Jpeg] = FrozenSet.Create(
                StringComparer.OrdinalIgnoreCase,
                ".jpg",
                ".jpeg"
            ),
            [MediaTypeNames.Image.Png] = FrozenSet.Create(StringComparer.OrdinalIgnoreCase, ".png"),
            [MediaTypeNames.Image.Webp] = FrozenSet.Create(
                StringComparer.OrdinalIgnoreCase,
                ".webp"
            ),
        }.ToFrozenDictionary();

    private static ReadOnlySpan<byte> PngSignature =>
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    extension<T>(IRuleBuilderInitial<T, IFormFile?> ruleBuilder)
    {
        public void ApplyImageRules()
        {
            ruleBuilder
                .Cascade(CascadeMode.Stop)
                .NotNull()
                .Must(x => x?.Length > 0)
                .WithMessage("The file must not be empty.")
                .Must(x => x?.Length <= MaxFileSize)
                .WithMessage($"The file size should not exceed {MaxFileSize / 1024} KB.")
                .Must(x => x?.ContentType is not null && _allowedTypes.ContainsKey(x.ContentType))
                .WithMessage(
                    "File type is not allowed. Allowed file types are JPEG, PNG, and WebP."
                )
                .Must(x =>
                {
                    var ext = Path.GetExtension(x!.FileName);

                    return _allowedTypes.TryGetValue(x.ContentType, out var extensions)
                        && extensions.Contains(ext);
                })
                .WithMessage("The file extension does not match its content type.")
                .Must(x => HasValidMagicBytes(x!))
                .WithMessage("The file content does not match a supported image format.");
        }
    }

    internal static bool HasValidMagicBytes(IFormFile file)
    {
        using var stream = file.OpenReadStream();
        Span<byte> header = stackalloc byte[12];
        var bytesRead = stream.ReadAtLeast(header, header.Length, false);

        return file.ContentType switch
        {
            MediaTypeNames.Image.Jpeg => bytesRead >= 3
                && header[0] == 0xFF
                && header[1] == 0xD8
                && header[2] == 0xFF,
            MediaTypeNames.Image.Png => bytesRead >= 8 && header[..8].SequenceEqual(PngSignature),
            MediaTypeNames.Image.Webp => bytesRead >= 12
                && header[..4].SequenceEqual("RIFF"u8)
                && header[8..12].SequenceEqual("WEBP"u8),
            _ => false,
        };
    }
}
