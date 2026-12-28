using AuroraLib.Pixel.Formats.Dolphin.GXFormat;
using System.Buffers.Binary;

namespace AuroraLib.Pixel.Formats.Dolphin.Nintendo
{
    public partial class TPL
    {
        private struct PaletteHeader
        {
            private ushort _count;
            public byte Unpacked;
            public byte Pad;
            private uint _format;
            private uint _offset;

            public ushort Count { readonly get => BinaryPrimitives.ReverseEndianness(_count); set => _count = BinaryPrimitives.ReverseEndianness(value); }
            public GXPaletteFormat Format { readonly get => (GXPaletteFormat)BinaryPrimitives.ReverseEndianness(_format); set => _format = BinaryPrimitives.ReverseEndianness((uint)value); }
            public uint Offset { readonly get => BinaryPrimitives.ReverseEndianness(_offset); set => _offset = BinaryPrimitives.ReverseEndianness(value); }

            public PaletteHeader(ushort count, GXPaletteFormat format, uint paletteDataAddress) : this()
            {
                Count = count;
                Format = format;
                Offset = paletteDataAddress;
            }
        }
    }
}
