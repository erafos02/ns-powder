namespace NutrinSports.Admin;

internal sealed class ImagePreviewLoader : IDisposable
{
    private readonly HttpClient http = new() { Timeout = TimeSpan.FromSeconds(20) };
    private readonly SemaphoreSlim slots = new(4);

    public async Task<Image> LoadAsync(string location, bool local, int maxSide, CancellationToken token)
    {
        await slots.WaitAsync(token);
        try
        {
            byte[] bytes;
            if (local)
            {
                using var input = File.OpenRead(location);
                bytes = await ReadLimited(input, token);
            }
            else
            {
                using var response = await http.GetAsync(location, HttpCompletionOption.ResponseHeadersRead, token);
                response.EnsureSuccessStatusCode();
                if (response.Content.Headers.ContentLength > ImagePreviewDecoder.MaxBytes) throw new ArgumentException("Image is too large.");
                using var input = await response.Content.ReadAsStreamAsync(token);
                bytes = await ReadLimited(input, token);
            }
            var png = await Task.Run(() => ImagePreviewDecoder.ToPng(bytes, maxSide), token);
            using var stream = new MemoryStream(png);
            using var decoded = Image.FromStream(stream);
            return new Bitmap(decoded);
        }
        finally { slots.Release(); }
    }
    private static async Task<byte[]> ReadLimited(Stream input, CancellationToken token)
    {
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await input.ReadAsync(buffer, token)) > 0)
        {
            if (output.Length + count > ImagePreviewDecoder.MaxBytes) throw new ArgumentException("Image is too large.");
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }
    public void Dispose() { http.Dispose(); }
}
