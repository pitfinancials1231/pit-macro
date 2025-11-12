using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace pit_macro.Services
{
    public static class HttpHelper
    {
        private static readonly HttpClient _http = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };

        public static async Task<JsonDocument?> GetJsonAsync(string url)
        {
            using var resp = await _http.GetAsync(url);
            if (!resp.IsSuccessStatusCode) return null;
            var stream = await resp.Content.ReadAsStreamAsync();
            return await JsonDocument.ParseAsync(stream);
        }
    }
}
