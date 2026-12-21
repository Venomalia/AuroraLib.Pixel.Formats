using AuroraLib.Pixel.Formats.Dolphin.GXFormat;
using System;
using System.Runtime.InteropServices;

namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    public sealed partial class GVR
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        internal struct Format
        {
            private byte _paletteAndFlags;
            public GXImageFormat PixelFormat;

            public Format(GXTexInfo gxInfo) : this()
            {
                PixelFormat = gxInfo.Format;
                PaletteFormat = gxInfo.PaletteFormat;
                Flags = (gxInfo.MipMapCount != 0 ? Format.DataFlags.HasMipmaps : Format.DataFlags.None) | (gxInfo.IsPaletteFormat ? Format.DataFlags.InternalPalette : Format.DataFlags.None);
            }

            public GXPaletteFormat PaletteFormat
            {
                readonly get => (GXPaletteFormat)(_paletteAndFlags >> 4);
                set => _paletteAndFlags = (byte)((byte)value << 4 | _paletteAndFlags & 0xF);
            }
            public DataFlags Flags
            {
                readonly get => (DataFlags)(_paletteAndFlags & 0xF);
                set => _paletteAndFlags = (byte)((byte)value | _paletteAndFlags & 0xF0);
            }

            [Flags]
            public enum DataFlags : byte
            {
                None = 0x0,
                HasMipmaps = 0x1,
                ExternalPalette = 0x2,
                InternalPalette = 0x8,
            }
        }

    }
}
