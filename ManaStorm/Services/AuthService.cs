using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using ManaStorm.Data;
using ManaStorm.Models;
using ManaStorm.ModelsDTO;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace ManaStorm.Services;

    public class AuthService : IAuthService
    {
        private readonly IConfiguration _configuration;
        private readonly ILocalStorageService _localStorage;
        private readonly MyDbContext _dbContext;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public AuthService(
            IConfiguration configuration, 
            ILocalStorageService localStorage, 
            MyDbContext dbContext,
            IHttpContextAccessor httpContextAccessor)
        {
            _configuration = configuration;
            _localStorage = localStorage;
            _dbContext = dbContext;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task<AuthResult> Login(string username, string password)
        {
            // Check database for user with matching username
            var user = await _dbContext.Users
                .FirstOrDefaultAsync(u => u.Username == username);

            if (user != null)
            {
                // Add password verification - only generate token if password matches
                if (user.Password == password)
                {
                    UserDTO userDto = new UserDTO
                    {
                        Id = user.Id,
                        Username = user.Username,
                        Email = user.Email,
                        CreatedAt = user.CreatedAt
                    };
                    string token = GenerateJwtToken(userDto);
                    
                    // Don't create cookie here - we'll do it in a controller endpoint
                    // instead of directly inside the component
                    
                    return new AuthResult
                    {
                        Success = true,
                        Token = token,
                        Message = "Login successful"
                    };
                }
                else
                {
                    return new AuthResult
                    {
                        Success = false,
                        Message = "Invalid username or password"
                    };
                }
            }

            // Fallback to hardcoded admin account for development
            if (username == "admin" && password == "password")
            {
                var adminUser = new UserDTO { Id = 0, Username = "admin", Email = "admin@example.com" };
                var token = GenerateJwtToken(adminUser);
                
                return new AuthResult
                {
                    Success = true,
                    Token = token,
                    Message = "Login successful"
                };
            }

            return new AuthResult
            {
                Success = false,
                Message = "Invalid username or password"
            };
        }

        public async Task<AuthResult> Register(string username, string email, string password)
        {
            // Check if user already exists
            var existingUser = await _dbContext.Users.AnyAsync(u => 
                u.Username == username || u.Email == email);

            if (existingUser)
            {
                return new AuthResult
                {
                    Success = false,
                    Message = "Username or email already exists"
                };
            }

            // Create new user
            // Create new user entity
            var newUser = new User
            {
                Username = username,
                Email = email,
                Password = password, // Note: You should hash this password
                CreatedAt = DateTime.Now
            };

// Add to database and save
            _dbContext.Users.Add(newUser);
            await _dbContext.SaveChangesAsync();

// Create DTO from saved entity
            UserDTO userDto = new UserDTO
            {
                Id = newUser.Id,
                Username = newUser.Username,
                Email = newUser.Email,
                CreatedAt = newUser.CreatedAt
            };

            string token = GenerateJwtToken(userDto);
            
            return new AuthResult
            {
                Success = true,
                Token = token,
                Message = "Registration successful"
            };
        }

        public async Task Logout()
        {
            await _localStorage.RemoveItemAsync("authToken");
            await _localStorage.RemoveItemAsync("authTokenExpiration");
            
            // Sign out of cookie authentication
            if (_httpContextAccessor.HttpContext != null)
            {
                await _httpContextAccessor.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        }

        private string GenerateJwtToken(UserDTO user)
        {
            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"] ?? "defaultSecretKey12345678901234567890"));
            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Name, user.Username)
            };

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"] ?? "defaultIssuer",
                audience: _configuration["Jwt:Audience"] ?? "defaultAudience",
                claims: claims,
                expires: DateTime.Now.AddHours(1),
                signingCredentials: credentials
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }

