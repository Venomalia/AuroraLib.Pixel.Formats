using AuroraLib.Core.Format;
using AuroraLib.Core.Format.Identifier;
using AuroraLib.Core.IO;
using AuroraLib.Pixel.Image;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    /// <summary>
    /// Represents a Sega GVM texture archive used in Nintendo GameCube and Wii games.
    /// </summary>
    public sealed partial class GVM : IImageContainerFormat
    {
        private static readonly Identifier32 Identifier = new Identifier32((byte)'G', (byte)'V', (byte)'M', (byte)'H');

        /// <inheritdoc/>
        public IFormatInfo Info => _info;

        private static readonly IFormatInfo _info = new FormatInfo<GVM>("Sega GVM Texture Archive", new MediaType(MIMEType.Image, "x-sega-gvm"), ".gvm", Identifier);

        /// <summary>
        /// Gets or sets the <see cref="HeaderFlags"/> specifying which metadata fields are written during encoding.
        /// </summary>
        public HeaderFlags Flags { get; set; } = HeaderFlags.HasNames | HeaderFlags.HasFormats | HeaderFlags.HasDimensions | HeaderFlags.HasGlobalIndexes;

        /// <inheritdoc/>
        public bool IsMatch(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
            => IsMatchStatic(stream, fileNameAndExtension);

        /// <inheritdoc cref="IsMatch(Stream, ReadOnlySpan{char})"/>
        public static bool IsMatchStatic(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
            => stream.Length - stream.Position >= 0x20 && stream.Peek(s => s.Match(Identifier));

        /// <inheritdoc/>
        public void ReadImages(Stream source, ICollection<IImage> images)
        {
            source.MatchThrow(Identifier);

            uint headerSize = source.ReadUInt32LittleEndian();
            long dataStart = source.Position + headerSize;

            HeaderFlags flags = (HeaderFlags)source.ReadUInt16BigEndian();
            ushort imageCount = source.ReadUInt16BigEndian();

            var entrys = new ImageInfo[imageCount];
            for (int i = 0; i < imageCount; i++)
                entrys[i] = new ImageInfo(source, flags);

            GVR decoder = new GVR();
            source.Seek(dataStart, SeekOrigin.Begin);
            for (int i = 0; i < imageCount; i++)
            {
                var image = decoder.ReadImage(source);
                source.Align(0x10);

                if (flags.HasFlag(HeaderFlags.HasNames))
                    image.Metadata!.Text["Title"] = entrys[i].Name;
                if (flags.HasFlag(HeaderFlags.HasGlobalIndexes))
                    image.Metadata!.Text["GlobalIndex"] = entrys[i].GlobalIndex.ToString();
                images.Add(image);
            }
        }
        /// <inheritdoc/>
        public void WriteImage<TColor>(IReadOnlyImage<TColor> source, Stream destination) where TColor : unmanaged, IColor<TColor>
            => WriteImages(new IReadOnlyImage[] { source }, destination);

        /// <inheritdoc/>
        public void WriteImages(IEnumerable<IReadOnlyImage> source, Stream destination)
        {
            int imageCount = source.Count();

            int entrySize = ImageInfo.GetSize(Flags);

            int alignedChunkSize = (8 + 4 + (entrySize * imageCount) + (0x20 - 1)) & ~(0x20 - 1);
            Span<byte> buffer = alignedChunkSize > 1024 ? new byte[alignedChunkSize - 12] : stackalloc byte[alignedChunkSize - 12];

            destination.Write(Identifier);
            destination.Write(alignedChunkSize - 8);
            destination.Write((ushort)Flags, Endian.Big);
            destination.Write((ushort)imageCount, Endian.Big);
            long infoPos = destination.Position;
            destination.Write(buffer);

            ushort i = 0;
            var encoder = new GVR() { Type = GVR.HeaderType.GVRT };
            foreach (var image in source)
            {
                ImageInfo.Write(i, image, Flags, buffer.Slice(i++ * entrySize, entrySize));
                encoder.WriteImage(image, destination);
            }

            long endPos = destination.Position;
            destination.Position = infoPos;
            destination.Write(buffer);
            destination.Position = endPos;
        }

    }
}
