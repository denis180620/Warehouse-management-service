using ResultsApiCalculation.ClassCraete;
using WebCompositionService.Server.Common;
using WebCompositionService.Server.DTOModel;
using WebCompositionService.Server.Repositories;
using static WebCompositionService.Server.DTOModel.CompositionResponse;

namespace WebCompositionService.Server.Services
{
    public interface ICompositionService
    {
        Task<Result<CompositionResponse>> CreateCompositionAsync(CreateCompositionRequest request);
        Task<Result<List<CompositionData>>> GetFreeCompositionAsync();

        Task<Result<bool>> DeleteComposition(double name);
    }
    public class CompositionService : ICompositionService
    {
        private readonly ICompositionRepository _composition;
        private readonly ILogger<CompositionService> _logger;

        public CompositionService(ICompositionRepository composition, ILogger<CompositionService> logger)
        {
            _composition = composition;
            _logger = logger;
        }
        public async Task<Result<CompositionResponse>> CreateCompositionAsync(CreateCompositionRequest request)
        {
            try
            {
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
        public async Task<Result<bool>> DeleteComposition(double name)
        {
            try
            {
                var composition = await _composition.GetByNameCompositionAsync(name);
                if (composition == null)
                {
                    return Result<bool>.Failure("Ячека не найден");
                }
                if (composition.NameTourniquest != "0")
                {
                    return Result<bool>.Failure("Ячека не может быть удаленна");
                }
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
        public double Name { get; set; }
        public string NameTourniquest { get; set; }
    }
}

