using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace HearthDb.CardDefsDownloader
{
    class Program
    {
        static void Main(string[] args)
        {
	        var outdir = args[0];
	        Directory.CreateDirectory(outdir);
            var httpClient = new HttpClient(new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate });

			// CardDefs.base.xml contains non localized tags and enUS tag
	        // Other languages can be found under e.g. CardDefs.deDE.xml
            // read from the environment (MSBuild properties would unescape %XX in presigned URLs)
            var url = Environment.GetEnvironmentVariable("HEARTHDB_CARDDEFS_URL");
            if(string.IsNullOrEmpty(url))
            {
                // bypass the cloudflare cache, which may serve stale carddefs for up to ~30 minutes after an update
                url = $"https://api.hearthstonejson.com/v1/latest/CardDefs.base.xml?t={DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";
            }
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("gzip"));
            request.Headers.AcceptEncoding.Add(new StringWithQualityHeaderValue("deflate"));

			var response = httpClient.SendAsync(request).Result;
			response.EnsureSuccessStatusCode();
			var data = response.Content.ReadAsStringAsync().Result;
			File.WriteAllText(Path.Combine(outdir, "CardDefs.base.xml"), data);

			var etag = response.Headers.ETag?.Tag ?? throw new InvalidOperationException("CardDefs response has no ETag header");
			var lastModified = response.Content.Headers.LastModified ?? throw new InvalidOperationException("CardDefs response has no Last-Modified header");
			File.WriteAllText(Path.Combine(outdir, "CardDefs.base.etag"), $"{etag}\n{lastModified:yyyy-MM-dd hh:mm:ss tt zzzz}");
        }
    }
}