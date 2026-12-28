using System;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    public sealed partial class GVM
    {
        [Flags]
        public enum HeaderFlags : ushort
        {
            None = 0,
            HasNames = 1 << 0,
            HasFormats = 1 << 1,
            HasDimensions = 1 << 2,
            HasGlobalIndexes = 1 << 3,
        }


    }
}
