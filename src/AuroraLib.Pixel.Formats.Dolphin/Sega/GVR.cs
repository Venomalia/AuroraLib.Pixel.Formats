using AuroraLib.Core.Format;
using AuroraLib.Core.Format.Identifier;
using AuroraLib.Core.IO;
using AuroraLib.Pixel.BlockProcessor;
using AuroraLib.Pixel.Formats.Dolphin.GXFormat;
using AuroraLib.Pixel.Image;
using System;
using System.IO;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    /// <summary>
    /// Represents a Sega GVR texture file used in Nintendo GameCube and Wii games.
    /// </summary>
    public sealed partial class GVR : IImageFormat
    {

        /// <inheritdoc/>
        public IFormatInfo Info => _info;

        private static readonly IFormatInfo _info = new FormatInfo<GVR>("Sega GVR Texture", new MediaType(MIMEType.Image, "x-sega-gvr"), ".gvr");

        /// <summary>
        /// Gets or sets the container header type prepended when writing GVR textures.
        /// </summary>
        public HeaderType Type { get; set; } = HeaderType.GCIX;

        /// <inheritdoc/>
        public bool IsMatch(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
            => IsMatchStatic(stream, fileNameAndExtension);

        /// <inheritdoc cref="IsMatch(Stream, ReadOnlySpan{char})"/>
        public static bool IsMatchStatic(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
            => stream.Length - stream.Position >= 0x20 && stream.Peek(s =>
            {
                HeaderType identifier = (HeaderType)s.ReadUInt32LittleEndian();
                if (identifier == HeaderType.GVRT)
                    return true;

                return (identifier == HeaderType.GBIX || identifier == HeaderType.GCIX) && s.Read<IndexHeader>().RemainingSize == 8 && (HeaderType)s.ReadUInt32LittleEndian() == HeaderType.GVRT;
            });

        /// <inheritdoc/>
        public IImage ReadImage(Stream source)
        {
            uint globalIndex = 0;

            HeaderType type = (HeaderType)source.ReadUInt32LittleEndian();
            if (type != HeaderType.GVRT)
            {
                globalIndex = source.Read<IndexHeader>().GlobalIndex;
                source.MatchThrow(new Identifier32((uint)HeaderType.GVRT));
            }
            Type = type;

            ImageHeader header = source.Read<ImageHeader>();

            if (source.Length - source.Position < header.RemainingSize - 8)
                throw new InvalidDataException("The GVR stream is truncated or contains an invalid remaining size.");

            if (header.Format.PixelFormat == GXImageFormat.C14X2)
                throw new InvalidDataException($"Unsupported GVR pixel format: {header.Format.PixelFormat}.");

            bool hasInternalPalette = header.Format.Flags.HasFlag(Format.DataFlags.InternalPalette);
            ushort paletteCount = (ushort)header.Format.PixelFormat.GetMaxPaletteCapacity();

            GXTexInfo texInfo = new GXTexInfo
            {
                Format = header.Format.PixelFormat,
                PaletteFormat = header.Format.PaletteFormat,
                Width = header.Width,
                Height = header.Height,
                PaletteCount = paletteCount,
                EnableMips = header.Format.Flags.HasFlag(Format.DataFlags.HasMipmaps),
                MipMapCount = (byte)header.Format.PixelFormat.GetBlockFormat().CalculateMipMapCount(header.Width, header.Height, (int)(header.RemainingSize - 8 - (hasInternalPalette ? paletteCount * 2 : 0)))
            };

            Span<byte> palette = stackalloc byte[texInfo.PaletteCount * 2];
            if (hasInternalPalette)
                source.ReadExactly(palette);

            IImage image = texInfo.ReadGxTexture(source, palette);

            if (type != HeaderType.GVRT)
                image.Metadata!.Text["GlobalIndex"] = globalIndex.ToString();

            return image;
        }

        /// <inheritdoc/>
        public void WriteImage<TColor>(IReadOnlyImage<TColor> source, Stream destination) where TColor : unmanaged, IColor<TColor>
        {
            var gxInfo = GXTexInfo.Create(source);
            if (gxInfo.Format == GXImageFormat.C14X2)
                gxInfo.Format = GXImageFormat.C8;

            gxInfo.PaletteCount = (ushort)gxInfo.Format.GetMaxPaletteCapacity();

            ImageHeader header = new ImageHeader()
            {
                RemainingSize = (uint)(8 + gxInfo.Format.GetBlockFormat().CalculatedDataSize(gxInfo.Width, gxInfo.Height, gxInfo.MipMapCount) + gxInfo.PaletteCount * 2),
                Format = new Format(gxInfo),
                Width = gxInfo.Width,
                Height = gxInfo.Height
            };

            if (Type != HeaderType.GVRT)
            {
                uint globalIndex = 0;
                if (source.Metadata?.Text.TryGetValue("GlobalIndex", out string? raw) == true)
                    _ = uint.TryParse(raw, out globalIndex);

                destination.Write((uint)Type);
                destination.Write(new IndexHeader(globalIndex));
            }

            destination.Write((uint)HeaderType.GVRT);
            destination.Write(header);
            gxInfo.WriteTexture(destination, source);
        }

    }
}
