namespace AuroraLib.Pixel.Formats.Dolphin.Sega
{
    public sealed partial class GVR
    {
        /// <summary>
        /// Specifies the leading chunk magic used to identify and optionally prepend a global index header in GVR files.
        /// </summary>
        public enum HeaderType : uint
        {
            /// <summary>
            /// Standard GVR texture header (<c>"GVRT"</c>) without a preceding global index chunk.
            /// </summary>
            GVRT = 0x54525647,
            /// <summary>
            /// Legacy Sega Global Index header (<c>"GBIX"</c>) prepended before the <c>"GVRT"</c> chunk, commonly used in early GameCube titles.
            /// </summary>
            GBIX = 0x58494247,
            /// <summary>
            /// GameCube/Wii Global Index header (<c>"GCIX"</c>) prepended before the <c>"GVRT"</c> chunk, commonly used in later GameCube and Wii titles.
            /// </summary>
            GCIX = 0x58494347,
        }

    }
}
