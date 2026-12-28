using SkiaSharp;

namespace NutrinSports.Admin;

internal static class ImagePreviewDecoder
{
    public const int MaxBytes = 10 * 1024 * 1024;
    public static byte[] ToPng(byte[] bytes, int maxSide = 600)
    {
        if (bytes.Length is 0 or > MaxBytes || maxSide < 1) throw new ArgumentException("Image size is invalid.");
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data) ?? throw new ArgumentException("Cannot read this image.");
        if (codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw new ArgumentException("Choose a JPG, PNG or WebP image.");
        var info = codec.Info;
        if (info.Width < 1 || info.Height < 1 || (long)info.Width * info.Height > 16_000_000)
            throw new ArgumentException("Image dimensions are too large for preview.");
        using var source = SKBitmap.Decode(codec) ?? throw new ArgumentException("Cannot read this image.");
        double scale = Math.Min(1d, (double)maxSide / Math.Max(info.Width, info.Height));
        using var thumbnail = new SKBitmap(Math.Max(1, (int)Math.Round(info.Width * scale)), Math.Max(1, (int)Math.Round(info.Height * scale)));
        using (var canvas = new SKCanvas(thumbnail))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.DrawBitmap(source, new SKRect(0, 0, thumbnail.Width, thumbnail.Height));
        }
        using var image = SKImage.FromBitmap(thumbnail);
        using var png = image.Encode(SKEncodedImageFormat.Png, 100) ?? throw new ArgumentException("Cannot preview this image.");
        return png.ToArray();
    }
}
