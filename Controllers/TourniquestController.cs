using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WebCompositionService.Server.DTOModel;
using WebCompositionService.Server.Services;
using System.Security.Claims;

namespace WebCompositionService.Server.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowFrontend")]
public class TourniquestController : ControllerBase
{
    private readonly ITourniquestServices _services;
    private readonly ILogger<TourniquestController> _logger;

    public TourniquestController(ITourniquestServices services, ILogger<TourniquestController> logger)
    {
        _logger = logger;
        _services = services;
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateTourniquest([FromBody] CreateTourniquestRequest request)
    {
        _logger.LogInformation("Получен запрос на  создание жгута {Name}", request.Name); 

        request.UserId = GetUserIdFromToken();
        var result = await _services.CreateTourniquestAsync(request);

        if (!result.IsSuccess)
        {
            return BadRequest(new { success = false, message = result.ErrorMessage });
        }
        var sessionToken = result.Data.Data.Version;
        Response.Headers.Add("X-Session-Token", sessionToken.ToString());
        return Ok(new
        {
            success = true,
            message = $"Жгут создан",
            data = result.Data,
            sessionToken = sessionToken
        });
    }
    [HttpPut("add-to-stock")]
    public async Task<IActionResult> AddToQuantity([FromBody] UpdateTourniqiestRequest request)
    {
        _logger.LogInformation("Получен запрос на добавление жгутов на склад");
        if (request.Quantity <= 0)
        {
            return BadRequest(new { success = false, message = "Число жгутов должно быть полохительным и больше нуля" });
        }

        request.UserId = GetUserIdFromToken();

        var result = await _services.AddToQuantityAsync(request.Name, request.Quantity, request.ExpectedVersion, request.UserId);

        if (!result.IsSuccess)
        {
            return BadRequest(new { success = false, message = result.ErrorMessage });
        }
        
        Response.Headers.Add("X-Session-Token", result.Data.Data.Version.ToString());
        
        return Ok(new { success = true, data = result.Data, newVersion = result.Data.Data.Version });
    }
    [HttpPut("remove-from-stock")]
    public async Task<IActionResult> RemoveFromStock([FromBody] UpdateTourniqiestRequest request)
    {
        _logger.LogInformation("Принят запрос на списание жгутов со скалада");
        if (request.Quantity <= 0)
        {
            return BadRequest(new { success = false, message = "Число жгутов должно быть положительным и больше нуля" });
        }

        request.UserId = GetUserIdFromToken();
        var result = await _services.RemoveFromQuantityAsync(request.Name, request.Quantity, request.ExpectedVersion, request.UserId);
        if (!result.IsSuccess)
        {
            return result.ErrorMessage.Contains("недостаточно")
                ? BadRequest(new { success = false, message = result.ErrorMessage })
                : NotFound(new { success = false, message = result.ErrorMessage });
        }
        
        Response.Headers.Add("X-Session-Token", result.Data.Data.Version.ToString());
        
        return Ok(new { success = true, data = result.Data, newVersion = result.Data.Data.Version });
    }
    [HttpGet("by-name/{name}")]
    public async Task<IActionResult> GetByName(string name)
    {
        _logger.LogInformation("Принят запрос на поиск жгута на складе");
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { success = false, message = "Пустое имя" });
        }

        var sessionToken = Request.Headers["X-Session-Token"].FirstOrDefault();

        var timeoutMs = Request.Headers["X-Timeout-Ms"].FirstOrDefault();
        var timeout = string.IsNullOrEmpty(timeoutMs)
            ? TimeSpan.FromSeconds(5)
            : TimeSpan.FromMilliseconds(int.Parse(timeoutMs));

        var result = await _services.GetByNameAsync(name, sessionToken, timeout);

        Response.Headers.Add("X-Session-Token", result.Data.Data.Version.ToString());

        if (!result.IsSuccess)
        {
            return result.ErrorMessage.Contains("таймаут")
            ? StatusCode(504, new { success = false, message = result.ErrorMessage })
            : NotFound(new { success = false, message = result.ErrorMessage });
        }
        return Ok(new
        {
            success = true,
            data = result.Data
        });
    }
    [HttpGet("byget-quantity/{quantity}")]
    public async Task<IActionResult> ByTagQuantity(int quantity, [FromQuery] int limit = 100, [FromQuery] string? cursor = null)
    {
        if(limit > 200) limit = 200;

        var result = await _services.GetLowStockAsync(quantity, cursor, limit);
        if (!result.IsSuccess)
        {
            return StatusCode(500, new { success = false, message = result.ErrorMessage });
        }

        return Ok(new
        {
            success = true,
            data = result.Data.Items,
            nextCursor = result.Data.NextCursor,
            hasMore = result.Data.HasMore,
            totalLowStock = result.Data.TotalCount
        });
    }
    [HttpDelete("delete/{name}")]
    public async Task<IActionResult> DeleteTourniquest(string name)
    {
        var userId = GetUserIdFromToken();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest(new { success = false, message = "Пустое имя" });
        }
        var result = await _services.DeleteTourniquestAsync(name, userId);
        if (!result.IsSuccess)
        {
            return NotFound(new { success = false, message = result.ErrorMessage });
        }
        return Ok(new { success = true, message = $"Жгут удален" });
    }
    [HttpPut("update-wires")]
    public async Task<IActionResult> UpdateWires(UpdateTourniqiestRequest request)
    {
        _logger.LogInformation("Принят запрос на добавление заготовок");
        
        request.UserId = GetUserIdFromToken();

        var result = await _services.AddToWiresAsync(request.Name, request.Quantity, request.UserId);
        if (!result.IsSuccess)
        {
            return NotFound(new { success = false, message = result.ErrorMessage });
        }
        return Ok(new { succces = true, data = result.Data, message = "Заготовки добавлены", newVersion = result.Data.Data.Version });
    }
    [HttpGet("list")]
    public async Task<IActionResult> GetTourniquest(
        [FromQuery] string? cursor = null,
        [FromQuery] int limit = 20,
        [FromQuery] string? sortBy = "createAt",
        [FromQuery] string? sortOrder = "desc")
    {
        _logger.LogInformation("Запрос списка жгутов: cursor={Cursor}, limit={Limit}", cursor, limit);

        if(limit > 100) limit = 100;
        if(limit < 1) limit = 1;

        var result = await _services.GetTourniquestAsync(cursor, limit, sortBy, sortOrder);

        if (!result.IsSuccess)
        {
            return StatusCode(500, new {success = false, message = result.ErrorMessage});   
        }
        Response.Headers.Add("X-Total-Count", result.Data.TotalCount.ToString());

        return Ok(new
        {
            succes = true,
            data = result.Data.Items,
            nextCursor = result.Data.NextCursor,
            hasMore = result.Data.HasMore,
            total = result.Data.TotalCount,
            limit = limit
        });
    }
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory(
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] string? cursor = null,
        [FromQuery] int limit = 50)
    {
        _logger.LogInformation("Запрос истории операций: from={From}, to={To}", from, to);

        if(limit > 200) limit =200;

        var result = await _services.GetHistoryAsync(from, to, cursor, limit);

        if (!result.IsSuccess)
        {
            return StatusCode(500, new {success=false, messsage = result.ErrorMessage});
        }
        return Ok(new
        {
            success = true,
            data = result.Data.Items,
            nextCursor = result.Data.NextCursor,
            hasMore = result.Data.HasMore,
            period = new {from, to}
        });
    }
    private Guid GetUserIdFromToken()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
        {
            throw new UnauthorizedAccessException("UserId not found is token");
        }
        return userId;

    }
}
