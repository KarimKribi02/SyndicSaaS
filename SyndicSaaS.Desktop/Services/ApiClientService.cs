using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using SyndicSaaS.Desktop.Models;

namespace SyndicSaaS.Desktop.Services;

public class ApiClientService
{
    private static readonly Lazy<ApiClientService> _instance = new(() => new ApiClientService());
    public static ApiClientService Instance => _instance.Value;

    public HttpClient Http { get; }
    public JsonSerializerOptions JsonOptions { get; } = new() { PropertyNameCaseInsensitive = true };

    public string? Token { get; private set; }
    public string? Role { get; private set; }
    public int ResidenceId { get; private set; }
    public string? FullName { get; private set; }
    public string? ResidenceName { get; private set; }

    private ApiClientService()
    {
        Http = new HttpClient
        {
            BaseAddress = new Uri("http://localhost:5231/")
        };
    }

    public void SetSession(AuthResponse auth)
    {
        Token = auth.Token;
        Role = auth.Role;
        ResidenceId = auth.ResidenceId;
        FullName = auth.FullName;
        ResidenceName = auth.ResidenceName;

        Http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.Token);
    }

    public void ClearSession()
    {
        Token = null;
        Role = null;
        ResidenceId = 0;
        FullName = null;
        ResidenceName = null;
        Http.DefaultRequestHeaders.Authorization = null;
    }

    public async Task<T?> GetAsync<T>(string endpoint)
    {
        var response = await Http.GetAsync(endpoint);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<T>(JsonOptions);
    }

    public async Task<TResponse?> PostAsync<TRequest, TResponse>(string endpoint, TRequest payload)
    {
        var response = await Http.PostAsJsonAsync(endpoint, payload);
        if (!response.IsSuccessStatusCode)
        {
            var error = await response.Content.ReadAsStringAsync();
            throw new Exception($"Erreur API ({(int)response.StatusCode}) : {error}");
        }
        return await response.Content.ReadFromJsonAsync<TResponse>(JsonOptions);
    }

    public async Task<byte[]> GetBytesAsync(string endpoint)
    {
        var response = await Http.GetAsync(endpoint);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync();
    }
}