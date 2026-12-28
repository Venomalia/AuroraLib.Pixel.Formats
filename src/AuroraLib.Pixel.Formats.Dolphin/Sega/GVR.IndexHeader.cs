using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    public sealed partial class GVR
    {
        [StructLayout(LayoutKind.Sequential, Pack = 4)]
        private struct IndexHeader
        {
            public uint RemainingSize; // Always 8
            private uint _globalIndex;
            private uint _null;

            public IndexHeader(uint globalIndex) : this()
            {
                RemainingSize = 8;
                GlobalIndex = globalIndex;
            }

            public uint GlobalIndex
            {
                readonly get => BinaryPrimitives.ReverseEndianness(_globalIndex);
                set => _globalIndex = BinaryPrimitives.ReverseEndianness(value);
            }
        }

    }
}
