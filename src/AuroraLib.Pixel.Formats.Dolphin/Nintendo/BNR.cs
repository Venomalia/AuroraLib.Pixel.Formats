using AuroraLib.Core.Exceptions;
using AuroraLib.Core.Format;
using AuroraLib.Core.IO;
using AuroraLib.Pixel.Formats.Dolphin.BlockProcessor;
using AuroraLib.Pixel.Formats.Dolphin.PixelFormats;
using AuroraLib.Pixel.Image;
using AuroraLib.Pixel.Metadata;
using AuroraLib.Pixel.Processing;
using AuroraLib.Pixel.Processing.Resampler;
using System;
using System.Buffers;
using System.IO;
using System.Text;

namespace AuroraLib.Pixel.Formats.Dolphin.Nintendo
{
    /// <summary>
    /// Nintendo GameCube Disc Banner format (opening.bnr).
    /// </summary>
    public sealed class BNR : IImageFormat
    {
        private const int ImageWidth = 96, ImageHeight = 32;
        private static readonly string[] Languages = new string[] { "", ":de", ":fr", ":es", ":it", ":nl" };

        /// <inheritdoc/>
        public IFormatInfo Info => _info;

        private static readonly IFormatInfo _info = new FormatInfo<BNR>("Nintendo GameCube Banner", new MediaType(MIMEType.Image, "x-nintendo-bnr"), ".bnr");

        /// <summary>
        /// Gets or sets the BNR format version used when writing banner files.
        /// </summary>
        public VersionType Version { get; set; } = VersionType.BNR1;

        /// <summary>
        /// Gets or sets the text encoding used when reading and writing BNR metadata strings. Defaults to Latin1.
        /// </summary>
        public Encoding Encoding { get; set; } = Encoding.GetEncoding(28591);

        /// <inheritdoc/>
        public bool IsMatch(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
            => IsMatchStatic(stream, fileNameAndExtension);

        /// <inheritdoc cref="IsMatch(Stream, ReadOnlySpan{char})"/>
        public static bool IsMatchStatic(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
            => stream.Position == 0 && (stream.Length == 0x1960 || stream.Length == 0x1FA0) && stream.Peek(s => Enum.IsDefined(typeof(VersionType), s.ReadUInt32LittleEndian()));

        /// <inheritdoc/>
        public IImage ReadImage(Stream source)
        {
            VersionType version = (VersionType)source.ReadUInt32LittleEndian();
            if (!Enum.IsDefined(typeof(VersionType), version))
                throw new InvalidIdentifierException($"Invalid BNR magic identifier: 0x{version:X8}");

            source.Position += 0x1C;

            IImage image = ImageStreamHelper.ReadImage(source, ImageWidth, ImageHeight, new GxRGB5A3Block());

            image.Metadata ??= new ImageMetadata();
            bool isBNR1 = version == VersionType.BNR1;
            int count = isBNR1 ? 1 : Languages.Length;

            for (int i = 0; i < count; i++)
            {
                string shortTitle = source.ReadString(0x20, Encoding);
                string shortAuthor = source.ReadString(0x20, Encoding);
                string fullTitle = source.ReadString(0x40, Encoding);
                string fullAuthor = source.ReadString(0x40, Encoding);
                string description = source.ReadString(0x80, Encoding);

                string title = !string.IsNullOrWhiteSpace(fullTitle) ? fullTitle : shortTitle;
                string author = !string.IsNullOrWhiteSpace(fullAuthor) ? fullAuthor : shortAuthor;

                if (!string.IsNullOrWhiteSpace(title))
                    image.Metadata.Text[$"Title{Languages[i]}"] = title;
                if (!string.IsNullOrWhiteSpace(author))
                    image.Metadata.Text[$"Author{Languages[i]}"] = author;
                if (!string.IsNullOrWhiteSpace(description))
                    image.Metadata.Text[$"Description{Languages[i]}"] = description;
            }

            return image;
        }

        /// <inheritdoc/>
        public void WriteImage<TColor>(IReadOnlyImage<TColor> source, Stream destination) where TColor : unmanaged, IColor<TColor>
        {
            destination.Write(Version);
            destination.Write(stackalloc byte[0x1C]);

            if (source.Width == ImageWidth && source.Height == ImageHeight && source is IBlockImage b && b.BlockFormat is GxRGB5A3Block)
            {
                destination.Write(b.Raw);
            }
            else
            {
                using var rgb5a3Image = new BlockImage<RGB5A3>(new GxRGB5A3Block(), ImageWidth, ImageHeight);
                rgb5a3Image.ResizeFrom(source, Resamplers.Box);
                destination.Write(rgb5a3Image.Raw);
            }

            bool isBNR1 = Version == VersionType.BNR1;
            int count = isBNR1 ? 1 : Languages.Length;

            for (int i = 0; i < count; i++)
            {
                string suffix = Languages[i];

                string title = GetMetadataValue(source.Metadata, "Title", suffix);
                string author = GetMetadataValue(source.Metadata, "Author", suffix);
                string description = GetMetadataValue(source.Metadata, "Description", suffix);

                destination.WriteString(title.AsSpan(), Encoding, 0x20);
                destination.WriteString(author.AsSpan(), Encoding, 0x20);
                destination.WriteString(title.AsSpan(), Encoding, 0x40);
                destination.WriteString(author.AsSpan(), Encoding, 0x40);
                destination.WriteString(description.AsSpan(), Encoding, 0x80);
            }
        }

        private static string GetMetadataValue(ImageMetadata? metadata, string key, string suffix)
        {
            if (metadata == null)
                return string.Empty;

            if (metadata.Text.TryGetValue($"{key}{suffix}", out string? localized))
                return localized;

            if (suffix.Length > 0 && metadata.Text.TryGetValue(key, out string? fallback))
                return fallback;

            return string.Empty;
        }

        /// <summary>
        /// Specifies the format version of a Nintendo GameCube banner file.
        /// </summary>
        public enum VersionType : uint
        {
            /// <summary>
            /// Single-language banner format used in NTSC-U (North America) and NTSC-J (Japan) regions.
            /// </summary>
            BNR1 = 0x31524E42,

            /// <summary>
            /// Multi-language banner format containing six localized text blocks (English, German, French, Spanish, Italian, and Dutch) used in PAL regions.
            /// </summary>
            BNR2 = 0x32524E42
        }

    }
}
