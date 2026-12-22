using AuroraLib.Core.IO;
using AuroraLib.Core.Text;
using AuroraLib.Pixel.Formats.Dolphin.GXFormat;
using AuroraLib.Pixel.Image;
using System;
using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    public sealed partial class GVM
    {
        private sealed class ImageInfo
        {
            public ushort Index { get; set; }
            public string Name { get; set; } = string.Empty;
            public GVR.Format Format { get; set; }
            public ushort Dimension { get; set; }
            public uint GlobalIndex { get; set; }

            public ImageInfo()
            { }

            public ImageInfo(Stream stream, HeaderFlags properties)
            {
                Index = stream.ReadUInt16BigEndian();
                if (properties.HasFlag(HeaderFlags.HasNames))
                    Name = stream.ReadString(0x1C);
                if (properties.HasFlag(HeaderFlags.HasFormats))
                    Format = stream.Read<GVR.Format>();
                if (properties.HasFlag(HeaderFlags.HasDimensions))
                    Dimension = stream.ReadUInt16BigEndian();
                if (properties.HasFlag(HeaderFlags.HasGlobalIndexes))
                    GlobalIndex = stream.ReadUInt32BigEndian();
            }

            public static void Write(ushort index, IReadOnlyImage source, HeaderFlags properties, Span<byte> buffer)
            {
                int offset = 0;

                BinaryPrimitives.WriteUInt16BigEndian(buffer.Slice(offset, 2), index);
                offset += 2;

                if (properties.HasFlag(HeaderFlags.HasNames))
                {
                    Span<byte> nameSpan = buffer.Slice(offset, 0x1C);
                    nameSpan.Clear();

                    if (source.Metadata != null && source.Metadata.Text.TryGetValue("Title", out string title))
                    {
                        int charCount = Math.Min(title.Length, 0x1C - 1);
                        Encoding.ASCII.GetBytes(title.AsSpan(0, charCount), nameSpan);
                    }
                    offset += 0x1C;
                }

                if (properties.HasFlag(HeaderFlags.HasFormats))
                {
                    var gxInfo = GXTexInfo.Create(source);
                    if (gxInfo.Format == GXImageFormat.C14X2)
                        gxInfo.Format = GXImageFormat.C8;

                    GVR.Format format = new GVR.Format(gxInfo);
                    MemoryMarshal.Write(buffer.Slice(offset, 2), ref format);
                    offset += 2;
                }

                if (properties.HasFlag(HeaderFlags.HasDimensions))
                {
                    buffer[offset] = 0;
                    buffer[offset + 1] = (byte)(((byte)Math.Log(source.Width, 2) - 2) & 0xF);
                    buffer[offset + 1] |= (byte)((((byte)Math.Log(source.Height, 2) - 2) & 0xF) << 4);
                    offset += 2;
                }

                if (properties.HasFlag(HeaderFlags.HasGlobalIndexes))
                {
                    uint globalIndex = 0;
                    if (source.Metadata != null && source.Metadata.Text.TryGetValue("GlobalIndex", out string? giText))
                        _ = uint.TryParse(giText, out globalIndex);

                    BinaryPrimitives.WriteUInt32BigEndian(buffer.Slice(offset, 4), globalIndex);
                }
            }

            public static int GetSize(HeaderFlags properties)
            {
                int size = 2;

                if (properties.HasFlag(HeaderFlags.HasNames)) size += 0x1C;
                if (properties.HasFlag(HeaderFlags.HasFormats)) size += 2;
                if (properties.HasFlag(HeaderFlags.HasDimensions)) size += 2;
                if (properties.HasFlag(HeaderFlags.HasGlobalIndexes)) size += 4;
                return size;
            }
        }
    }
}
