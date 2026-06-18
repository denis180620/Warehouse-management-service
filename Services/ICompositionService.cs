using ResultsApiCalculation.ClassCraete;
using WebCompositionService.Server.Common;
using WebCompositionService.Server.DTOModel;
using WebCompositionService.Server.Repositories;
using static WebCompositionService.Server.DTOModel.CompositionResponse;
using HistoryWebComposition;
using Microsoft.AspNetCore.Identity;
using WebCompositionService.Server.Models;


namespace WebCompositionService.Server.Services
{
    public interface ICompositionService
    {
        Task<Result<CompositionResponse>> CreateCompositionAsync(CreateCompositionRequest request);
        Task<Result<List<CompositionData>>> GetFreeCompositionAsync();

        Task<Result<bool>> DeleteComposition(double name, Guid userId);
    }
    public class CompositionService : ICompositionService
    {
        private readonly UserManager<User> userManager;
        private readonly IHistory _history;
        private readonly ICompositionRepository _composition;
        private readonly ILogger<CompositionService> _logger;

        public CompositionService(ICompositionRepository composition, ILogger<CompositionService> logger, IHistory history, UserManager<User> userManager)
        {
            _composition = composition;
            _logger = logger;
            _history = history;
            this.userManager = userManager;
        }
        public async Task<Result<CompositionResponse>> CreateCompositionAsync(CreateCompositionRequest request)
        {
            try
            {
                var user = await userManager.FindByIdAsync(request.UserId.ToString());
                if (user == null)
                {
                    return Result<CompositionResponse>.Failure("Пользователь не найден");
                }

                _logger.LogInformation("Создание новоя ячейки на складе {name}", request.Name);

                if (request.Name == 0)
                {
                    return Result<CompositionResponse>.Failure("Пустое имя");
                }
                var handler = await _composition.GetByNameCompositionAsync(request.Name);
                if (handler != null)
                {
                    return Result<CompositionResponse>.Failure("Ячека уже существет");
                }
                var composition = new Composition( request.Name, "0");
                   var history = new HistoryOperation
                   {
                       UserName = user.UserName,
                       OperationType = "Создание ячейки",
                       CompositionCell = request.Name,
                        OccurredAt = DateTime.UtcNow
                   };
                await _history.CreateHistory(history); 
                await _composition.AddCompositionAsync(composition);
                await _composition.SaveChengesAsync();
                _logger.LogInformation("Ячейка с именем {name} создана", request.Name);
                return Result<CompositionResponse>.Success(MapToResponse(composition));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при создании ячейка {Name}", request.Name);
                return Result<CompositionResponse>.Failure("Внутренняяя ошибка сервера");
            }
        }
        public async Task<Result<bool>> DeleteComposition(double name, Guid userId)
        {
            try
            {
                var user = await userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                {
                    return Result<bool>.Failure("Пользователь не найден");
                }

                var composition = await _composition.GetByNameCompositionAsync(name);
                if (composition == null)
                {
                    return Result<bool>.Failure("Ячека не найден");
                }
                if (composition.NameTourniquest != "0")
                {
                    return Result<bool>.Failure("Ячека не может быть удаленна");
                }
                var history = new HistoryOperation
                {
                    UserName = user.UserName,
                    OperationType = "Удаление ячейки",
                    CompositionCell = name,
                    OccurredAt = DateTime.UtcNow
                };
                await _history.CreateHistory(history);
                await _composition.DeleteAsync(composition);
                await _composition.SaveChengesAsync();

                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError("Ошибка при удалении ячейки");
                return Result<bool>.Failure("Внутренняя ошибка сервера");
            }
        }
        public async Task<Result<List<CompositionData>>> GetFreeCompositionAsync()
        {
            try
            {
                var composition = await _composition.GetCompositionsAsync();
                return Result<List<CompositionData>>.Success(composition);
            }
            catch(Exception ex)
            {
                _logger.LogError("Ошибка при получении списка");
                return Result<List<CompositionData>>.Failure("Внутренняя ошибка");
            }
        }


        private CompositionResponse MapToResponse(Composition composition)
        {
            return new CompositionResponse
            {
                Success = true,
                data = new CompositionResponse.CompositionData
                {
                    Name = composition.Cell,
                    NameTourniquest = composition.NameTourniquest
                }
            };
        }
    }

    public class CreateCompositionRequest
    {
        public Guid UserId {get; set;}
        public double Name { get; set; }
        public string NameTourniquest { get; set; }
    }
}

