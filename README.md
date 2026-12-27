# AuroraLib.Pixel.Formats

Provides support for various image and texture file formats built on top of [AuroraLib.Pixel](https://github.com/Venomalia/AuroraLib.Pixel).
The library provides efficient format support while preserving loaded images and storing their pixel data in native image structures.

### AuroraLib.Pixel.Formats
Provides support for common image and texture formats.

[![NuGet Package](https://img.shields.io/nuget/v/AuroraLib.Pixel.Formats.svg?style=flat-square&label=NuGet%20Package)](https://www.nuget.org/packages/AuroraLib.Pixel.Formats)

| Format  | Description                                                               |
|---------|----------------------------------------------------------------------------|
| **PNG** | Portable Network Graphics image format.                                   |
| **BMP** | Windows Bitmap image format.                                              |
| **DDS** | DirectDraw Surface texture format, commonly used for textures. |

> **Note:** All supported formats can be both read and written. BC6 and BC7 texture formats are currently not supported.

### AuroraLib.Pixel.Formats.Dolphin
Provides support for image and texture formats used by Nintendo's GameCube and Wii software.
The also supports generating Dolphin texture hashes.

[![NuGet Package](https://img.shields.io/nuget/v/AuroraLib.Pixel.Formats.Dolphin.svg?style=flat-square&label=NuGet%20Package)](https://www.nuget.org/packages/AuroraLib.Pixel.Formats.Dolphin)

| Format  | Description                                                       |
| ------- | ----------------------------------------------------------------- |
| **BTI** | Nintendo Binary Texture Image for GameCube & Wii.                 |
| **TPL** | Nintendo Texture Palette Library for GameCube & Wii.              |
| **TXE** | Nintendo Dolphin texture format used by *Pikmin*.                 |
| **BNR** | Nintendo GameCube Disc Banner format (*opening.bnr*).             |
| **GVR** | Sega GVR texture file used in Nintendo GameCube and Wii games.    |
| **GVM** | Sega GVM texture archive used in Nintendo GameCube and Wii games. |
| **AvTpl** | Amusement Vision TPL used in F-Zero GX and Super Monkey Ball.   |

> **Note:**
> - All supported formats can be both read and written.
> - Texture formats that contain sampling information preserve this information in the image metadata.
> - The Dolphin texture hash is stored in the image metadata on load or can be calculated directly.

## Example

### Load an Image Using a Specific Image Format
``` csharp
	using IImage image = new PNG().ReadImage("image.png");
```

### Save an Image Using a Specific Image Format
The library preserves the original pixel format whenever supported by the target format, or automatically converts it to the closest compatible equivalent.
``` csharp
	using var image = new MemoryImage<RGB565>(10, 10);
	new PNG().WriteImage(image, "image.png");
```

### Load And Save Multiple Images from an Image Container
``` csharp
	List<IImage> images = new TPL().ReadImages("image.tpl");
	
	new AvTpl().WriteImages(images, "output.tpl");
	
	// Remember to dispose images after use
	images.ForEach(img => img.Dispose());
```

### Convert and Save an Image as a Specific Block Format (BC1)
To save an image using a specific block-compressed format, create or convert it into a `BlockImage` before writing it to a compatible target format.
```csharp
	using IImage source = new PNG().ReadImage("image.png");

	// Create a BC1 block-compressed target image and copy/convert the pixels into it
	using var bc1Image = new BlockImage<RGBA<byte>>(new BC1Block<RGBA<byte>>(), source.Width, source.Height);
	bc1Image.CopyFrom(source);

	// DDS preserves the BC1 block format directly
	new DDS().WriteImage(bc1Image, "image.dds");
```

### Save a Texture with Mipmaps
Single-texture formats that support mipmaps (such as DDS and BTI) use `FlatTexture<TColor>` to store the base image alongside its mipmap levels.

```csharp
	// Automatically allocate empty mip levels from a base image
	using var baseImage = new BlockImage<RGBA<byte>>(new BC1Block<RGBA<byte>>(), 64, 64);
	using var textureFromBase = new FlatTexture<RGBA<byte>>(baseImage, mipLevel: 2); // 64x64, 32x32, 16x16

	// Write the texture with all mipmap levels to a single file
	new DDS().WriteImage(textureFromLevels, "texture_with_mips.dds");
```

### Check If a File Matches a Specific Image Format
``` csharp
	using FileStream source = File.OpenRead("image.png");
	bool isPng = PNG.IsMatchStatic(source);
```

### Automatically Detect a Supported Image Format
``` csharp
FormatDictionary formats = new FormatDictionary(new Assembly[]
{
    typeof(PNG).Assembly, // Base formats assembly
    typeof(BTI).Assembly, // Dolphin formats assembly
});

using FileStream source = new("input.dat", FileMode.Open, FileAccess.Read, FileShare.Read);
ReadOnlySpan<char> fileName = Path.GetFileName("input.dat");

// Identify the image format
if (formats.Identify(source, fileName, out IFormatInfo format) && format.Class != null)
{
    // Create an instance of the detected format
    var instance = format.CreateInstance();

    if (instance is IImageDecoder decoder)
    {
        using IImage image = decoder.ReadImage(source);
    }
	else if (instance is IImageContainerFormat containerDecoder)
	{
		List<IImage> images = containerDecoder.ReadImages(source);
	}
}
```

### Dolphin Texture Hash
The Dolphin texture hash is stored in the image metadata on load or can be calculated directly from an image.
```csharp
using IImage image = new BTI().ReadImage("texture.bti");

// Option 1: Get the stored hash from metadata, recorded when the file was loaded.
if (image.Metadata?.Text.TryGetValue("DolphinHash", out string? hash) == true)
    Console.WriteLine(hash);

// Option 2: Calculate the current hash directly from a GX image.
if (GXTexInfo.TryGetDolphinHash(image, out hash))
    Console.WriteLine(hash);
```
