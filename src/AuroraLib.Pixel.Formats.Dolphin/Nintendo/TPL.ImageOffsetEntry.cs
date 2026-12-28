using System.Buffers.Binary;

namespace AuroraLib.Pixel.Formats.Dolphin.Nintendo
{
    public partial class TPL
    {
        protected struct ImageOffsetEntry
        {
            private uint _imageHeaderOffset;
            private uint _paletteHeaderOffset;
            public uint ImageHeaderOffset { readonly get => BinaryPrimitives.ReverseEndianness(_imageHeaderOffset); set => _imageHeaderOffset = BinaryPrimitives.ReverseEndianness(value); }
            public uint PaletteHeaderOffset { readonly get => BinaryPrimitives.ReverseEndianness(_paletteHeaderOffset); set => _paletteHeaderOffset = BinaryPrimitives.ReverseEndianness(value); }
        }
    }
}
