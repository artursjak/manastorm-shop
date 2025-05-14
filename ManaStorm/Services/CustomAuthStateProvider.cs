using System;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Components.Authorization;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Http;
using Microsoft.JSInterop;

namespace ManaStorm.Services
{
    public class CustomAuthStateProvider : AuthenticationStateProvider
    {
        private readonly IManaStormLocalStorageService _localStorage;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly JwtSecurityTokenHandler _tokenHandler = new();
        private static readonly AuthenticationState _anonymousState = new(new ClaimsPrincipal(new ClaimsIdentity()));

        public CustomAuthStateProvider(IManaStormLocalStorageService localStorage, IHttpContextAccessor httpContextAccessor)
        {
            _localStorage = localStorage;
            _httpContextAccessor = httpContextAccessor;
        }

        public override async Task<AuthenticationState> GetAuthenticationStateAsync()
        {
            try
            {
                // First check if we have a user identity from cookie auth
                if (_httpContextAccessor.HttpContext != null)
                {
                    // Check if the user is authenticated via cookies
                    var user = _httpContextAccessor.HttpContext.User;
                    if (user.Identity != null && user.Identity.IsAuthenticated)
                    {
                        return new AuthenticationState(user);
                    }
                }

                // Fall back to checking local storage token
                var token = await _localStorage.GetItemAsStringAsync("authToken");
                var identity = new ClaimsIdentity();

                if (!string.IsNullOrEmpty(token))
                {
                    try
                    {
                        // Validate token expiration
                        var expiration = await _localStorage.GetItemAsStringAsync("authTokenExpiration");
                        if (!string.IsNullOrEmpty(expiration) &&
                            DateTime.TryParse(expiration, out DateTime expirationDate) &&
                            expirationDate > DateTime.Now)
                        {
                            // Add claims from token
                            var tokenData = _tokenHandler.ReadJwtToken(token);
                            identity = new ClaimsIdentity(tokenData.Claims, "jwt");
                        }
                        else
                        {
                            // Token expired, clear it
                            await _localStorage.RemoveItemAsync("authToken");
                            await _localStorage.RemoveItemAsync("authTokenExpiration");
                        }
                    }
                    catch
                    {
                        // Invalid token
                        await _localStorage.RemoveItemAsync("authToken");
                        await _localStorage.RemoveItemAsync("authTokenExpiration");
                    }
                }

                var tokenUser = new ClaimsPrincipal(identity);
                return new AuthenticationState(tokenUser);
            }
            catch (InvalidOperationException)
            {
                // Return anonymous state when JS interop is not available (static rendering)
                return _anonymousState;
            }
        }

        public async Task NotifyUserAuthentication(string token)
        {
            var tokenData = _tokenHandler.ReadJwtToken(token);
            var identity = new ClaimsIdentity(tokenData.Claims, "jwt");
            var user = new ClaimsPrincipal(identity);

            await _localStorage.SetItemAsStringAsync("authToken", token);

            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
        }

        public async Task NotifyUserLogout()
        {
            await _localStorage.RemoveItemAsync("authToken");
            await _localStorage.RemoveItemAsync("authTokenExpiration");

            var identity = new ClaimsIdentity();
            var user = new ClaimsPrincipal(identity);

            NotifyAuthenticationStateChanged(Task.FromResult(new AuthenticationState(user)));
        }
    }
}
