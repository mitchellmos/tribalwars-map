using System.Net;

namespace TWAUMM.Utility
{
    public sealed class DownloadException : Exception
    {
        public string Uri { get; }
        public HttpStatusCode? StatusCode { get; }

        public DownloadException(string uri, Exception innerException)
            : base($"Failed to download {uri}.", innerException)
        {
            Uri = uri;
            StatusCode = (innerException as HttpRequestException)?.StatusCode;
        }
    }

    public static class Downloader
    {
        // Reuse one HttpClient
        private static readonly HttpClient _http = new HttpClient(new HttpClientHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            // Avoid CookieContainer static init (calls GetDomainName) which can throw in minimal/sandboxed hosts
            UseCookies = false
        })
        {
            Timeout = TimeSpan.FromSeconds(30)
        };

        public static async Task DownloadFile(string uri, string filepath)
        {
            Console.WriteLine($"[Downloader] GET {uri} -> {filepath}");

            try
            {
                // Add a small delay to avoid rate limiting
                await Task.Delay(100);
                
                using var resp = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead);
                Console.WriteLine($"[Downloader] Status {(int)resp.StatusCode} {resp.ReasonPhrase} for {uri}");

                resp.EnsureSuccessStatusCode();

                // Safe directory creation
                var dir = Path.GetDirectoryName(filepath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }
                else
                {
                    Console.WriteLine($"[Downloader][WARN] No directory in '{filepath}'. Writing to CWD: {Environment.CurrentDirectory}");
                }

                await using var stream = await resp.Content.ReadAsStreamAsync();
                await using var fs = File.Create(filepath);
                await stream.CopyToAsync(fs);

                Console.WriteLine($"[Downloader] SAVED {filepath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Downloader] ERROR for {uri}: {ex.GetType().Name} - {ex.Message}");
                throw new DownloadException(uri, ex);
            }
        }
    }
}
