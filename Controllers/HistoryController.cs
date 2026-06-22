using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;
using WebCompositionService.Server.Services;

[Authorize]
[ApiController]
[Route("api/[controller]")]
[EnableCors("AllowFrontend")]
public class HistoryController : ControllerBase
{
    private readonly IHistoryServices histryServices;
    private readonly ILogger<HistoryController> _logger;

    public HistoryController(IHistoryServices histryServices, ILogger<HistoryController> logger)
    {
        this.histryServices = histryServices;
        _logger = logger;
    }

    [HttpGet("historys")]
    public async Task<IActionResult> GetHistory([FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] string? cursor,
        [FromQuery] int limit = 50)
    {
        _logger.LogInformation("Получен запрос на получение истории операций");
        var result = await histryServices.GetResultAsync(from, to, cursor, limit);
        if (!result.IsSuccess)
        {
            return BadRequest(new { success = false, message = result.ErrorMessage });
        }
        return Ok(new
        {
            success = true,
            data = result.Data
        });
    }
    [HttpDelete("delete-history/{id}")]
    public async Task<IActionResult> DeleteHistory(int id)
    {
        _logger.LogInformation("Получен запрос на удаление истории операции с id {Id}", id);
        var result = await histryServices.DeleteHistoryAsync(id);
        if (!result.IsSuccess)
        {
            return BadRequest(new { success = false, message = result.ErrorMessage });
        }
        return Ok(new
        {
            success = true,
            message = "История операции удалена"
        });
    }
}