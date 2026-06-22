using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using ResultsApiCalculation.ClassCraete;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using WebCompositionService.Server.DTOModel;
using WebCompositionService.Server.Models;
using static WebCompositionService.Server.DTOModel.AuthResponse;

namespace WebCompositionService.Server.Services
{
    public interface IAuthServices
    {
        Task<AuthResponse> RegisterRequest(RegisterRequest request);
        Task<AuthResponse> LoginRequest(LoginRequest request);
        Task<AuthResponse> RefreshTokenAsync(string refreshToken);  // ← string, не int!
        Task<bool> LogoutAsync(Guid userId);
        Task<User?> GetCurrentAsync(Guid userId);
    }

    public class AuthServices : IAuthServices
    {
        private readonly UserManager<User> _userManager;
        private readonly RoleManager<Role> _roleManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AuthServices> _logger;
        private readonly OptionsDatabase _options;

        public AuthServices(
            UserManager<User> userManager,
            RoleManager<Role> roleManager,
            IConfiguration configuration,
            ILogger<AuthServices> logger,
            OptionsDatabase options)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _configuration = configuration;
            _logger = logger;
            _options = options;
        }

        public async Task<AuthResponse> RegisterRequest(RegisterRequest request)
        {
            try
            {
                _logger.LogInformation("Регистрация пользователя {Email}", request.Email);

                // Проверка существования пользователя по email
                var existingUser = await _userManager.FindByEmailAsync(request.Email);
                if (existingUser != null)
                {
                    return AuthResponse.Failure("Пользователь с таким email уже существует");
                }

                // Создание имени пользователя из email (если не указан отдельно)
                var userName = request.UserName ?? request.Email.Split('@')[0];

                var user = new User
                {
                    UserName = userName,
                    Email = request.Email,
                    FullName = request.FullName,
                    CreateAt = DateTime.UtcNow,
                    IsActive = true
                };

                var result = await _userManager.CreateAsync(user, request.Password);
                if (!result.Succeeded)
                {
                    var errors = string.Join(", ", result.Errors.Select(item => item.Description));
                    return AuthResponse.Failure($"Ошибка регистрации: {errors}");
                }

                // ⚠️ ВАЖНО: Получаем пользователя заново из базы
                var createdUser = await _userManager.FindByEmailAsync(request.Email);
                if (createdUser == null)
                {
                    return AuthResponse.Failure("Ошибка получения созданного пользователя");
                }

                // Создание роли "User" если её нет
                if (!await _roleManager.RoleExistsAsync("User"))
                {
                    await _roleManager.CreateAsync(new Role { Name = "User", Description = "Обычный пользователь" });
                }

                // Используем createdUser, а не user
                await _userManager.AddToRoleAsync(createdUser, "User");

                _logger.LogInformation("Пользователь {Email} зарегистрирован", request.Email);

                var tokens = await GenerateTokensAsync(createdUser);
                return AuthResponse.Ok(tokens.AccessToken, tokens.RefreshToken, createdUser.FullName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка регистрации {Email}", request.Email);
                return AuthResponse.Failure("Внутренняя ошибка сервера");
            }
        }

        public async Task<AuthResponse> LoginRequest(LoginRequest request)
        {
            try
            {
                _logger.LogInformation("Авторизация пользователя {Email}", request.Email);

                var user = await _userManager.FindByEmailAsync(request.Email);
                if (user == null || !user.IsActive)
                {
                    return AuthResponse.Failure("Неверный email или пароль");
                }

                if (!await _userManager.CheckPasswordAsync(user, request.Password))
                {
                    return AuthResponse.Failure("Неверный email или пароль");
                }

                _logger.LogInformation("Пользователь {Email} авторизовался", request.Email);

                var tokens = await GenerateTokensAsync(user);
                return AuthResponse.Ok( tokens.AccessToken, tokens.RefreshToken, user.FullName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка входа {Email}", request.Email);
                return AuthResponse.Failure("Внутренняя ошибка сервера");
            }
        }

        public async Task<AuthResponse> RefreshTokenAsync(string refreshToken)  // ← string
        {
            try
            {
                var storedToken = await _options.UserRefreshTokens
                    .FirstOrDefaultAsync(item => item.Token == refreshToken && !item.IsRevoked && item.ExpiresAt > DateTime.UtcNow);

                if (storedToken == null)
                {
                    return AuthResponse.Failure("Недействительный токен");
                }

                var user = await _userManager.FindByIdAsync(storedToken.UserId.ToString());
                if (user == null)
                {
                    return AuthResponse.Failure("Пользователь не найден");
                }

                // Отзываем старый токен
                storedToken.IsRevoked = true;
                await _options.SaveChangesAsync();

                // Генерируем новые токены
                var tokens = await GenerateTokensAsync(user);
                return AuthResponse.Ok(tokens.AccessToken, tokens.RefreshToken, user.FullName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка обновления токена");
                return AuthResponse.Failure("Внутренняя ошибка сервера");
            }
        }

        public async Task<bool> LogoutAsync(Guid userId)
        {
            try
            {
                var tokens = await _options.UserRefreshTokens
                    .Where(item => item.UserId == userId && !item.IsRevoked)
                    .ToListAsync();

                foreach (var token in tokens)
                {
                    token.IsRevoked = true;
                }
                await _options.SaveChangesAsync();

                _logger.LogInformation("Пользователь {UserId} вышел", userId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка выхода {UserId}", userId);
                return false;
            }
        }

        public async Task<User?> GetCurrentAsync(Guid userId)
        {
            return await _userManager.FindByIdAsync(userId.ToString());
        }

        private async Task<TokenResponse> GenerateTokensAsync(User user)
        {
            var accessToken = GenerateAccessToken(user);
            var refreshToken = GenerateRefreshToken();

            var userRefreshToken = new UserRefreshToken
            {
                UserId = user.Id,
                Token = refreshToken,
                ExpiresAt = DateTime.UtcNow.AddDays(_configuration.GetValue<int>("JwtSettings:RefreshTokenExpirationDays", 7)),
                CreateAt = DateTime.UtcNow,
                IsRevoked = false,
            };

            await _options.UserRefreshTokens.AddAsync(userRefreshToken);
            await _options.SaveChangesAsync();

            return new TokenResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                ExpiresIn = _configuration.GetValue<int>("JwtSettings:ExpirationMinutes", 60) * 60
            };
        }

        private string GenerateAccessToken(User user)
        {
            var jwtSettings = _configuration.GetSection("JwtSettings");
            var secretKey = Encoding.UTF8.GetBytes(jwtSettings["Secret"]!);

            var claims = new List<Claim>
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email!),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
                new Claim(ClaimTypes.Name, user.UserName!),
                new Claim("fullName", user.FullName)
            };

            var roles = _userManager.GetRolesAsync(user).Result;
            foreach (var role in roles)
                claims.Add(new Claim(ClaimTypes.Role, role));

            var key = new SymmetricSecurityKey(secretKey);
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: jwtSettings["Issuer"],
                audience: jwtSettings["Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(jwtSettings.GetValue<int>("ExpirationMinutes", 60)),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private static string GenerateRefreshToken()
        {
            var randomNumber = new byte[32];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(randomNumber);
            return Convert.ToBase64String(randomNumber);
        }
    }
}
