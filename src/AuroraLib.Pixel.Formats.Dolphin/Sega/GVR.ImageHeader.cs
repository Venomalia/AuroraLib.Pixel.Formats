using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    public sealed partial class GVR
    {

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct ImageHeader
        {
            public uint RemainingSize;
            public ushort _null;
            public Format Format;
            private ushort _width;
            private ushort _height;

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
        }
    }
}
