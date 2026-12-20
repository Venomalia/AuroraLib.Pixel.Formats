using AuroraLib.Core.Format;
using AuroraLib.Core.IO;
using AuroraLib.Pixel.Formats.Dolphin.GXFormat;
using AuroraLib.Pixel.Image;
using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    /// <summary>
    /// Amusement Vision TPL used in F-Zero GX and Super Monkey Ball.
    /// </summary>
    public sealed class AvTpl : IImageContainerFormat
    {
        private const ushort Check = 0x1234;

        /// <inheritdoc/>
        public IFormatInfo Info => _info;

        private static readonly IFormatInfo _info = new FormatInfo<AvTpl>("Amusement Vision TPL", new MediaType(MIMEType.Image, "x-amusement-vision-tpl"), ".tpl");

        /// <inheritdoc/>
        public bool IsMatch(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
            => IsMatchStatic(stream, fileNameAndExtension);

        /// <inheritdoc cref="IsMatch(Stream, ReadOnlySpan{char})"/>
        public static bool IsMatchStatic(Stream stream, ReadOnlySpan<char> fileNameAndExtension = default)
        {
            if (stream.Length - stream.Position < 0x20)
                return false;

            int imageCount = stream.ReadInt32BigEndian();
            Entry entry = stream.Read<Entry>();
            stream.Position -= 4 + Unsafe.SizeOf<Entry>();
            return entry.Check == Check && Enum.IsDefined(typeof(GXImageFormat), entry.Format) && entry.Offset >= (4 + Unsafe.SizeOf<Entry>() * imageCount) && entry.Width > 2 && entry.Height > 2 && entry.Width < 1024 && entry.Height < 1024;
        }

        /// <inheritdoc/>
        public void ReadImages(Stream source, ICollection<IImage> images)
        {
            int imageCount = source.ReadInt32BigEndian();
            Span<Entry> imageEntrys = stackalloc Entry[imageCount];
            source.Read(imageEntrys);
            foreach (var entry in imageEntrys)
            {
                //some entries are just dummy
                if (entry.Offset == 0 || entry.Height == 0 | entry.Width == 0)
                    continue;

                GXTexInfo texInfo = new GXTexInfo() { Width = entry.Width, Height = entry.Height, Format = entry.Format, MipMapCount = (byte)(entry.Level - 1) };

                if (texInfo.IsPaletteFormat)
                    throw new NotSupportedException($"Palette format {entry.Format} is not supported in AV TPL.");

                source.Seek(entry.Offset, SeekOrigin.Begin);
                images.Add(texInfo.ReadGxTexture(source));
            }
        }

        /// <inheritdoc/>
        public void WriteImage<TColor>(IReadOnlyImage<TColor> source, Stream destination) where TColor : unmanaged, IColor<TColor>
            => WriteImages(new IReadOnlyImage[] { source }, destination);

        /// <inheritdoc/>
        public void WriteImages(IEnumerable<IReadOnlyImage> source, Stream destination)
        {
            int imageCount = source.Count();
            destination.Write(imageCount, Endian.Big);
            Span<Entry> imageEntrys = stackalloc Entry[imageCount];
            destination.Write<Entry>(imageEntrys);
            WriteSequentialPadding(destination);

            int i = 0;
            foreach (var image in source)
            {
                var gxInfo = GXTexInfo.Create(image);
                if (gxInfo.IsPaletteFormat)
                {
                    gxInfo.Format = gxInfo.PaletteFormat switch
                    {
                        GXPaletteFormat.IA8 => GXImageFormat.IA8,
                        GXPaletteFormat.RGB565 => GXImageFormat.RGB565,
                        GXPaletteFormat.RGB5A3 => GXImageFormat.RGB5A3,
                        _ => throw new NotImplementedException(),
                    };
                }
                imageEntrys[i] = new Entry() { Format = gxInfo.Format, Offset = (uint)destination.Position, Width = gxInfo.Width, Height = gxInfo.Height, Level = (ushort)(gxInfo.MipMapCount + 1), Check = Check };
                gxInfo.WriteTexture(destination, image);
                i++;
            }

            long endPos = destination.Position;
            destination.Position = 4;
            destination.Write<Entry>(imageEntrys);
            destination.Position = endPos;
        }

        private static void WriteSequentialPadding(Stream destination, int boundary = 0x20)
        {
            int remainder = (int)(destination.Position & (boundary - 1));
            if (remainder != 0)
            {
                int padLength = boundary - remainder;
                Span<byte> padding = stackalloc byte[padLength];
                for (int j = 0; j < padLength; j++)
                    padding[j] = (byte)j;

                destination.Write(padding);
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct Entry
        {
            private uint _format;
            private uint _offset;
            private ushort _width;
            private ushort _height;
            private ushort _level;
            private ushort _check;

            public GXImageFormat Format
            {
                readonly get => (GXImageFormat)BinaryPrimitives.ReverseEndianness(_format);
                set => _format = BinaryPrimitives.ReverseEndianness((uint)value);
            }
            public uint Offset
            {
                readonly get => BinaryPrimitives.ReverseEndianness(_offset);
                set => _offset = BinaryPrimitives.ReverseEndianness(value);
            }
            public ushort Width
            {
                readonly get => BinaryPrimitives.ReverseEndianness(_width);
                set => _width = BinaryPrimitives.ReverseEndianness(value);
            }
            public ushort Height
            {
                readonly get => BinaryPrimitives.ReverseEndianness(_height);
                set => _height = BinaryPrimitives.ReverseEndianness(value);
            }
            public ushort Level
            {
                readonly get => BinaryPrimitives.ReverseEndianness(_level);
                set => _level = BinaryPrimitives.ReverseEndianness(value);
            }
            public ushort Check
            {
                readonly get => BinaryPrimitives.ReverseEndianness(_check);
                set => _check = BinaryPrimitives.ReverseEndianness(value);
            }
        }
    }
}
