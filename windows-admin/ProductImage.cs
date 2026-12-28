using SkiaSharp;

namespace NutrinSports.Admin;

internal sealed record ProductImage(byte[] Bytes, byte[] PreviewPng, string Extension, string MediaType, int Width, int Height)
{
    public static async Task<ProductImage> ReadAsync(string filePath)
    {
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        if (extension == ".jpeg") extension = ".jpg";
        var (expected, mediaType) = extension switch
        {
            ".jpg" => (SKEncodedImageFormat.Jpeg, "image/jpeg"),
            ".png" => (SKEncodedImageFormat.Png, "image/png"),
            ".webp" => (SKEncodedImageFormat.Webp, "image/webp"),
            _ => throw new ArgumentException("Choose a JPG, PNG or WebP image.")
        };
        using var input = File.OpenRead(filePath);
        if (input.Length is 0 or > ImagePreviewDecoder.MaxBytes) throw new ArgumentException("Image must be between 1 byte and 10 MB.");
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int count;
        while ((count = await input.ReadAsync(chunk)) > 0)
        {
            if (buffer.Length + count > ImagePreviewDecoder.MaxBytes) throw new ArgumentException("Image must be between 1 byte and 10 MB.");
            buffer.Write(chunk, 0, count);
        }
        byte[] bytes = buffer.ToArray();
        return await Task.Run(() =>
        {
            using var data = SKData.CreateCopy(bytes);
            using var codec = SKCodec.Create(data) ?? throw new ArgumentException("Cannot read this image.");
            if (codec.EncodedFormat != expected) throw new ArgumentException("The file contents do not match the image extension.");
            int width = codec.Info.Width, height = codec.Info.Height;
            var preview = ImagePreviewDecoder.ToPng(bytes);
            return new ProductImage(bytes, preview, extension, mediaType, width, height);
        });
    }
}
