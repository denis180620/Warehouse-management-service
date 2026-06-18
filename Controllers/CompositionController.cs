using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WebCompositionService.Server.Services;
using System.Security.Claims;

namespace WebCompositionService.Server.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    [EnableCors("AllowFrontend")]
    public class CompositionController : ControllerBase
    {
        private readonly ICompositionService _service;
        private readonly ILogger<CompositionController> _logger;

        public CompositionController(ICompositionService service, ILogger<CompositionController> logger)
        {
            _logger = logger;
            _service = service;
        }

        [HttpPost("creates")]
        public async Task<IActionResult> CreateComposition([FromBody] CreateCompositionRequest request)
        {
            _logger.LogInformation("Получен запрос на создание ячейки");

            request.UserId = GetUserIdFromToken();

            var result = await _service.CreateCompositionAsync(request);
            if (!result.IsSuccess)
            {
                return BadRequest(new { message = result.ErrorMessage, success = false });
            }
            return Ok(new
            {
                success = true,
                message = "Ячека создана",
                data = result.Data
            });
        }
        [HttpGet("free-name")]
        public async Task<IActionResult> FreeCompositionAsync()
        {
            _logger.LogInformation("Получени запрос на поиск совобдных ячеек");
            var result = await _service.GetFreeCompositionAsync();
            if (!result.IsSuccess)
            {
                return NotFound(new { Succces = false, message = result.ErrorMessage });
            }
            return Ok(new
            {
                success = true,
                data = result.Data
            });
        }
        [HttpDelete("delete/{name}")]
        public async Task<IActionResult> DeleteCompositions(double name)
        {
            var userId = GetUserIdFromToken();
            if(name == 0)
            {
                return BadRequest(new { success = false, message = "Пустое имя" });
            }
            var result = await _service.DeleteComposition(name, userId);
            if (!result.IsSuccess)
            {
                return BadRequest(new { success = false, message = result.ErrorMessage });
            }
            return Ok(new { success = true, message = $"Ячейка удаленна" });
        }
    

    private Guid GetUserIdFromToken()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if(!Guid.TryParse(userIdClaim, out var userId))
            {
                throw new UnauthorizedAccessException("UserId not found is token");
            }
            return userId;
        
        }
    }
}
