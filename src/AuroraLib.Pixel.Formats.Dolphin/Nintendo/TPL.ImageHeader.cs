using AuroraLib.Pixel.Formats.Dolphin.GXFormat;
using AuroraLib.Pixel.Metadata;
using System.Buffers.Binary;

namespace AuroraLib.Pixel.Formats.Dolphin.Nintendo
{
    public partial class TPL
    {
        protected struct ImageHeader
        {
            private ushort _height;
            private ushort _width;
            private uint _format;
            private uint _offset;
            private uint _wrapS;
            private uint _wrapT;
            private uint _minFilter;
            private uint _maxFilter;
            private uint _LODBias;
            public byte EdgeLOD;
            public byte MinLOD;
            public byte MaxLOD;
            public byte Unpacked;

            public ImageHeader(GXTexInfo texInfo, SamplingInfos? samplingInfos, uint offset) : this()
            {
                Width = texInfo.Width;
                Height = texInfo.Height;
                Format = texInfo.Format;
                MaxLOD = texInfo.MipMapCount;
                Offset = offset;
                if (samplingInfos != null)
                {
                    WrapS = samplingInfos.WrapS;
                    WrapT = samplingInfos.WrapT;
                    MinFilter = samplingInfos.MinFilter;
                    MagFilter = samplingInfos.MagFilter;
                    LODBias = samplingInfos.LODBias;
                    MinLOD = (byte)samplingInfos.MinLOD;
                }
                if (WrapS > TextureWrapMode.MirroredRepeat)
                    WrapS = TextureWrapMode.ClampToEdge;

                if (WrapT > TextureWrapMode.MirroredRepeat)
                    WrapT = TextureWrapMode.ClampToEdge;

                if (MagFilter > TextureFilter.Linear)
                    MagFilter = TextureFilter.Linear;
            }

            public ushort Width { readonly get => BinaryPrimitives.ReverseEndianness(_width); set => _width = BinaryPrimitives.ReverseEndianness(value); }
            public ushort Height { readonly get => BinaryPrimitives.ReverseEndianness(_height); set => _height = BinaryPrimitives.ReverseEndianness(value); }
            public GXImageFormat Format { readonly get => (GXImageFormat)BinaryPrimitives.ReverseEndianness(_format); set => _format = BinaryPrimitives.ReverseEndianness((uint)value); }
            public uint Offset { readonly get => BinaryPrimitives.ReverseEndianness(_offset); set => _offset = BinaryPrimitives.ReverseEndianness(value); }
            public TextureWrapMode WrapS { readonly get => (TextureWrapMode)BinaryPrimitives.ReverseEndianness(_wrapS); set => _wrapS = BinaryPrimitives.ReverseEndianness((uint)value); }
            public TextureWrapMode WrapT { readonly get => (TextureWrapMode)BinaryPrimitives.ReverseEndianness(_wrapT); set => _wrapT = BinaryPrimitives.ReverseEndianness((uint)value); }
            public TextureFilter MinFilter { readonly get => (TextureFilter)BinaryPrimitives.ReverseEndianness(_minFilter); set => _minFilter = BinaryPrimitives.ReverseEndianness((uint)value); }
            public TextureFilter MagFilter { readonly get => (TextureFilter)BinaryPrimitives.ReverseEndianness(_maxFilter); set => _maxFilter = BinaryPrimitives.ReverseEndianness((uint)value); }
            public float LODBias { readonly get => (float)BinaryPrimitives.ReverseEndianness(_LODBias); set => _LODBias = BinaryPrimitives.ReverseEndianness((uint)value); }
        }
    }
}
