using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Tiff;
using SixLabors.ImageSharp.Formats.Tiff.Constants;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Metadata.Profiles.Exif;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Web;
using SixLabors.ImageSharp.Web.DependencyInjection;
using SixLabors.ImageSharp.Web.Middleware;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Imaging.ImageSharp.Media;
using Xunit;

namespace ProjectEnergy.Web.Tests;

public class ImagePipelineTests
{
    [Fact]
    public void RuntimeUsesThePatchedAssembly()
    {
        var version = typeof(Image).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        Assert.StartsWith("3.2.1", version);
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    [InlineData("tiff")]
    public void UmbracoDimensionExtractorReadsSupportedFormats(string format)
    {
        using var image = new Image<Rgba32>(80, 40, Color.CornflowerBlue);
        using var stream = new MemoryStream();
        image.Save(stream, Encoder(format));
        stream.Position = 0;
        var dimensions = new ImageSharpDimensionExtractor(Configuration.Default).GetDimensions(stream);
        Assert.NotNull(dimensions);
        Assert.Equal(80, dimensions.Value.Width);
        Assert.Equal(40, dimensions.Value.Height);
    }

    [Fact]
    public void UmbracoDimensionsRespectPhonePhotoExifOrientation()
    {
        using var image = new Image<Rgba32>(80, 40, Color.CornflowerBlue);
        var profile = new ExifProfile();
        profile.SetValue(ExifTag.Orientation, (ushort)6);
        image.Metadata.ExifProfile = profile;
        using var stream = new MemoryStream();
        image.SaveAsJpeg(stream);
        stream.Position = 0;
        var size = new ImageSharpDimensionExtractor(Configuration.Default).GetDimensions(stream);
        Assert.Equal(40, size!.Value.Width);
        Assert.Equal(80, size.Value.Height);
    }

    [Theory]
    [InlineData("png")]
    [InlineData("jpeg")]
    [InlineData("webp")]
    public void ThumbnailCanBeCroppedEncodedAndReadAgain(string format)
    {
        using var image = new Image<Rgba32>(80, 40, Color.CornflowerBlue);
        image.Mutate(x => x.Resize(new ResizeOptions { Size = new Size(24, 24), Mode = ResizeMode.Crop }));
        using var stream = new MemoryStream();
        image.Save(stream, Encoder(format)); stream.Position = 0;
        using var decoded = Image.Load(stream);
        Assert.Equal(24, decoded.Width); Assert.Equal(24, decoded.Height);
    }

    [Fact]
    public void SmallLegalFaxTiffCanBeEncodedAndDecoded()
    {
        // Regressão: imagem válida 1x1, sem payload malicioso nem ficheiros de terceiros.
        RuntimeUsesThePatchedAssembly();
        using var image = new Image<L8>(1, 1, new L8(255));
        using var stream = new MemoryStream();
        image.Save(stream, new TiffEncoder { BitsPerPixel = TiffBitsPerPixel.Bit1, Compression = TiffCompression.CcittGroup4Fax });
        stream.Position = 0;
        using var decoded = Image.Load(stream);
        Assert.Equal(1, decoded.Width); Assert.Equal(1, decoded.Height);
    }

    [Fact]
    public void UmbracoCropGeneratorProducesSignedUrlsWithUpdatedMiddleware()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddImageSharp(options => options.HMACSecretKey = Enumerable.Repeat((byte)42, 64).ToArray());
        using var provider = services.BuildServiceProvider();
        var generator = new ImageSharpImageUrlGenerator(Configuration.Default,
            provider.GetRequiredService<RequestAuthorizationUtilities>(),
            provider.GetRequiredService<IOptions<ImageSharpMiddlewareOptions>>());
        var url = generator.GetImageUrl(new ImageUrlGenerationOptions("/media/test/image.png")
            { Width = 32, Height = 32, ImageCropMode = ImageCropMode.Crop });
        Assert.Contains("width=32", url);
        Assert.Contains("height=32", url);
        Assert.Contains("hmac=", url);
        Assert.DoesNotContain("hmac=&", url);
    }

    private static IImageEncoder Encoder(string format) => format switch
    {
        "png" => new PngEncoder(), "jpeg" => new JpegEncoder(), "webp" => new WebpEncoder(), "tiff" => new TiffEncoder(),
        _ => throw new ArgumentOutOfRangeException(nameof(format)),
    };
}
