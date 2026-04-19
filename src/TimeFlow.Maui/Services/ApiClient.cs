using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace TimeFlow.Maui.Services;

public class ApiClient
{
    private readonly HttpClient _http;

    public static string BaseUrl { get; set; } =
#if ANDROID
        "http://10.0.2.2:5055/";
#elif IOS
        "http://localhost:5055/";
#else
        "http://localhost:5055/";
#endif

    public ApiClient()
    {
        _http = new HttpClient { BaseAddress = new Uri(BaseUrl) };
    }

    public void SetToken(string? token)
    {
        _http.DefaultRequestHeaders.Authorization = string.IsNullOrEmpty(token)
            ? null
            : new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task<T?> GetAsync<T>(string path) =>
        await _http.GetFromJsonAsync<T>(path);

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string path, TRequest body)
    {
        var response = await _http.PostAsJsonAsync(path, body);
        if (!response.IsSuccessStatusCode) return default;
        return await response.Content.ReadFromJsonAsync<TResponse>();
    }
}
