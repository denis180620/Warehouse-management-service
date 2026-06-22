using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using WebCompositionService.Server.DTOModel;
using WebCompositionService.Server.Services;

namespace WebCompositionService.Server.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [EnableCors("AllowFrontend")]
    public class AuthController : ControllerBase
    {
        private readonly IAuthServices _authServices;
        private readonly IAntiforgery _antiforgery;
        private readonly ILogger<AuthController> _logger;

        public AuthController(IAuthServices authServices, ILogger<AuthController> logger, IAntiforgery antiforgery)
        {
            _authServices = authServices;
            _logger = logger;
            _antiforgery = antiforgery;
        }
        [HttpPost("register")]
        public async Task<IActionResult> Register([FromBody] RegisterRequest request)
        {
            var result = await _authServices.RegisterRequest(request);
            if (!result.Success)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }
        [HttpPost("login")]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var result = await _authServices.LoginRequest(request);
            if (!result.Success)
            {
                return Unauthorized(result);
            }
            Response.Cookies.Append("refreshToken", result.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = SameSiteMode.Strict,
                Expires = DateTime.UtcNow.AddHours(3),
                Path = "/api/Auth/refresh"
            });

            var csrfToken = _antiforgery.GetAndStoreTokens(HttpContext).RequestToken;
            return Ok(new
            {
                success = true,
                accessToken = result.AccessToken,
                csrfToken = csrfToken,
                fullName = result.FullName 
            });
        }
        [HttpPost("refresh")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> Refresh()
        {
            var refreshToken = Request.Cookies["refreshToken"];
            if (string.IsNullOrEmpty(refreshToken))
            {
                return Unauthorized(new {success = false, message= "Не авторизован"});
            }
            var result = await _authServices.RefreshTokenAsync(refreshToken);

            if (!result.Success)
            {
                Response.Cookies.Delete("refreshToken");
                return Unauthorized(result);
            }
            Response.Cookies.Append("refreshToken", result.RefreshToken, new CookieOptions
            {
                HttpOnly = true,
                Secure = false,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.UtcNow.AddHours(3),
                Path = "/"
            });
            return Ok(new
            {
                success = true,
                accessToken = result.AccessToken
            });
        }
        [Authorize]
        [HttpPost("logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            var userIdStr = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;
            if (string.IsNullOrEmpty(userIdStr))
            {
                return BadRequest("User not identity");
            }
            if (!Guid.TryParse(userIdStr, out var userId))
            {
                return BadRequest("Invalid user identifier");
            }
            await _authServices.LogoutAsync(userId);
            Response.Cookies.Delete("refreshToken");
            return Ok(new { message = "Logged out successfully"});
        }
        [Authorize]
        [HttpGet("me")]
        [IgnoreAntiforgeryToken]
        public async Task<IActionResult> GetCurrentUser()
        {
            var userIdStr = User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value;

            if (string.IsNullOrEmpty(userIdStr) || !Guid.TryParse(userIdStr, out var userId))
            {
                // Возвращаем 200 с признаком неавторизованности, а не 401
                return Ok(new { success = false, message = "Not authenticated" });
            }

            var user = await _authServices.GetCurrentAsync(userId);
            if (user == null)
            {
                return Ok(new { success = false, message = "User not found" });
            }

            return Ok(new
            {
                success = true,
                userId = user.Id.ToString(),
                email = user.Email,
                fullName = user.FullName,
                roles = User.FindAll(ClaimTypes.Role).Select(r => r.Value).ToList()
            });
        }
        [HttpGet("csrf-token")]
        [IgnoreAntiforgeryToken]
        public IActionResult GetCsrfToken()
        {
            var tokens = _antiforgery.GetAndStoreTokens(HttpContext);
            return Ok(new {csrfToken = tokens.RequestToken});
        }
    }
}
