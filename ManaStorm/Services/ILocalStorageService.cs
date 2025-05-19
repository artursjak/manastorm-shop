namespace ManaStorm.Services;
public interface IManaStormLocalStorageService
{
    Task<string> GetItemAsStringAsync(string key);
    Task SetItemAsStringAsync(string key, string value);
    Task RemoveItemAsync(string key);
}