using System.Text.Json;
using Microsoft.JSInterop;

namespace Hesketh.MecatolArchives.Website.Services;

public sealed class LocalStoragePreferenceStore(IJSRuntime jsRuntime) : IPreferenceStore
{
    public async Task<T> GetPreferenceAsync<T>(string key, T defaultValue)
    {
        var json = await jsRuntime.InvokeAsync<string?>("localStorage.getItem", key);
        if (string.IsNullOrEmpty(json))
            return defaultValue;

        try
        {
            return JsonSerializer.Deserialize<T>(json) ?? defaultValue;
        }
        catch (JsonException)
        {
            return defaultValue;
        }
    }

    public async Task SetPreferenceAsync<T>(string key, T value)
    {
        await jsRuntime.InvokeVoidAsync("localStorage.setItem", key, JsonSerializer.Serialize(value));
    }

    public async Task RemovePreferenceAsync(string key)
    {
        await jsRuntime.InvokeVoidAsync("localStorage.removeItem", key);
    }
}
