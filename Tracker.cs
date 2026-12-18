using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Watchdog;

public static class Tracker
{
    private static readonly HttpClient Client = new(new HttpClientHandler
    {
        AllowAutoRedirect = false, UseCookies = false
    }) { Timeout = TimeSpan.FromSeconds(10) };

    internal static HttpRequestMessage Request(string endpoint, string site, string name,
        string path, IDictionary<string, string>? props = null)
    {
        var uri = new Uri(endpoint, UriKind.Absolute);
        if (uri.Scheme != Uri.UriSchemeHttps || uri.UserInfo != "" || uri.Query != "" ||
            uri.Fragment != "" || string.IsNullOrWhiteSpace(site))
            throw new ArgumentException("Invalid configuration");

        props ??= new Dictionary<string, string>();
        if (string.IsNullOrWhiteSpace(name) || Encoding.UTF8.GetByteCount(name) > 80 ||
            (name + path).Any(char.IsControl) || !path.StartsWith('/') ||
            path.Contains('?') || path.Contains('#') || Encoding.UTF8.GetByteCount(path) > 1024 ||
            JsonSerializer.SerializeToUtf8Bytes(props).Length > 2048)
            throw new ArgumentException("Invalid event");

        var body = JsonSerializer.SerializeToUtf8Bytes(new { site, events = new[] { new { name, path, props } } });
        if (body.Length > 32768) throw new ArgumentException("Batch too large");
        var request = new HttpRequestMessage(HttpMethod.Post, uri) { Content = new ByteArrayContent(body) };
        request.Content.Headers.Add("Content-Type", "text/plain;charset=UTF-8");
        request.Headers.UserAgent.ParseAdd("WatchdogDotNet/1");
        return request;
    }

    public static async Task<int> SendAsync(string endpoint, string site, string name,
        string path, IDictionary<string, string>? props = null, CancellationToken cancellation = default)
    {
        using var request = Request(endpoint, site, name, path, props);
        using var result = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead,
            cancellation).ConfigureAwait(false);
        return (int)result.StatusCode;
    }
}
