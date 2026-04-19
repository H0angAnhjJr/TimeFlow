namespace TimeFlow.Maui.Services;

public class AuthService
{
    private readonly ApiClient _api;
    public string? Token { get; private set; }
    public string? Email { get; private set; }
    public string? FullName { get; private set; }

    public AuthService(ApiClient api)
    {
        _api = api;
    }

    public record LoginRequest(string Email, string Password);
    public record LoginResponse(string Token, string Email, string FullName, List<string> Roles);

    public async Task<bool> LoginAsync(string email, string password)
    {
        var result = await _api.PostAsync<LoginRequest, LoginResponse>("api/auth/login",
            new LoginRequest(email, password));
        if (result == null) return false;

        Token = result.Token;
        Email = result.Email;
        FullName = result.FullName;
        _api.SetToken(result.Token);

        await SaveAsync("token", Token);
        await SaveAsync("email", Email);
        await SaveAsync("fullName", FullName);
        return true;
    }

    public async Task<bool> TryRestoreAsync()
    {
        Token = await LoadAsync("token");
        Email = await LoadAsync("email");
        FullName = await LoadAsync("fullName");
        if (!string.IsNullOrEmpty(Token))
        {
            _api.SetToken(Token);
            return true;
        }
        return false;
    }

    public void Logout()
    {
        Token = null;
        Email = null;
        FullName = null;
        _api.SetToken(null);
        Remove("token");
        Remove("email");
        Remove("fullName");
    }

    private static async Task SaveAsync(string key, string? value)
    {
        if (string.IsNullOrEmpty(value)) return;
        try { await SecureStorage.SetAsync(key, value); }
        catch { Preferences.Set(key, value); }
    }

    private static async Task<string?> LoadAsync(string key)
    {
        try { return await SecureStorage.GetAsync(key); }
        catch { return Preferences.Get(key, (string?)null); }
    }

    private static void Remove(string key)
    {
        try { SecureStorage.Remove(key); } catch { }
        try { Preferences.Remove(key); } catch { }
    }
}
