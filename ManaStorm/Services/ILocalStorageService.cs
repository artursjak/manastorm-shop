using System.Threading.Tasks;
        using Blazored.LocalStorage;

        namespace ManaStorm.Services
        {
            public interface IManaStormLocalStorageService
            {
                Task<string> GetItemAsStringAsync(string key);
                Task SetItemAsStringAsync(string key, string value);
                Task RemoveItemAsync(string key);

                Task<T> GetItemAsync<T>(string key);
                Task SetItemAsync<T>(string key, T value);
            }

            public class LocalStorageService : IManaStormLocalStorageService
            {
                private readonly ILocalStorageService _blazoredLocalStorage;

                public LocalStorageService(ILocalStorageService blazoredLocalStorage)
                {
                    _blazoredLocalStorage = blazoredLocalStorage;
                }

                public async Task<string> GetItemAsStringAsync(string key)
                {
                    string? result = await _blazoredLocalStorage.GetItemAsStringAsync(key);
                    return result ?? string.Empty;
                }

                public async Task SetItemAsStringAsync(string key, string value)
                {
                    await _blazoredLocalStorage.SetItemAsStringAsync(key, value);
                }

                public async Task RemoveItemAsync(string key)
                {
                    await _blazoredLocalStorage.RemoveItemAsync(key);
                }

                public async Task<T> GetItemAsync<T>(string key)
                {
                    return await _blazoredLocalStorage.GetItemAsync<T>(key);
                }

                public async Task SetItemAsync<T>(string key, T value)
                {
                    await _blazoredLocalStorage.SetItemAsync(key, value);
                }
            }
        }