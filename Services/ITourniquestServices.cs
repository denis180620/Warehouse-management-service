using Microsoft.EntityFrameworkCore;
using ResultsApiCalculation.ClassCraete;
using WebCompositionService.Server.Common;
using WebCompositionService.Server.DTOModel;
using WebCompositionService.Server.Repositories;
using HistoryWebComposition;
using Microsoft.AspNetCore.Identity;
using WebCompositionService.Server.Models;

namespace WebCompositionService.Server.Services
{
    public interface ITourniquestServices
    {
        Task<Result<TourniquestResponse>> CreateTourniquestAsync(CreateTourniquestRequest request);
        Task<Result<TourniquestResponse>> AddToQuantityAsync(string name, int quantity, Guid expectedVersion, Guid userId);
        Task<Result<TourniquestResponse>> RemoveFromQuantityAsync(string name, int quantity, Guid expectedVersion, Guid userId);
        Task<Result<TourniquestResponse>> GetByNameAsync(string name, string sessionToken, TimeSpan date);
        Task<Result<List<TourniquestLowStockDto>>> GetQuantityAsync(int quantity);
        Task<Result<TourniquestResponse>> AddToWiresAsync(string name, int quantity, Guid userId);
        Task<Result<bool>> DeleteTourniquestAsync(string name, Guid userId);
        Task<Result<CursorResult<TourniquestListDto>>> GetTourniquestAsync(string? cursor,
        int limit,
        string? sortBy,
        string? sortOrder);
        Task<Result<CursorResult<TourniquestHistoryDto>>> GetHistoryAsync(
        DateTime? from,
        DateTime? to,
        string? cursor,
        int limit);
        Task<Result<CursorResult<TourniquestListDto>>> GetLowStockAsync(
          int quantity,
          string? cursor,
          int limit);
    }

    public class TourniquestService : ITourniquestServices
    {
        private readonly UserManager<User> userManager;
        private readonly IHistory _history;
        private readonly ITourniquestRepository _repository;
        private readonly ILogger<TourniquestService> _logger;
        private readonly ICompositionRepository _composition;
        private readonly OptionsDatabase _context;

        public TourniquestService(ITourniquestRepository repository, ILogger<TourniquestService> logger, ICompositionRepository composition, OptionsDatabase context, UserManager<User> userManager, IHistory history)
        {
            _repository = repository;
            _logger = logger;
            _composition = composition;
            _context = context;
            this.userManager = userManager;
            this._history = history;
        }
        public async Task<Result<TourniquestResponse>> CreateTourniquestAsync(CreateTourniquestRequest request)
        {
            try
            {
                var user = await userManager.FindByIdAsync(request.UserId.ToString());
                if (user == null)
                {
                    return Result<TourniquestResponse>.Failure("Пользователь не найден");
                }
                _logger.LogInformation("Создание нового жгута {Name}", request.Name);

                if (string.IsNullOrWhiteSpace(request.Name))
                {
                    return Result<TourniquestResponse>.Failure("Пустое имя");
                }
                if (request.Quantity <= 0)
                {
                    return Result<TourniquestResponse>.Failure("Количество должно быть положительным");
                }
                var handler = await _repository.GetByNameAsync(request.Name);
                if (handler != null)
                {
                    return Result<TourniquestResponse>.Failure($"Жгут с таким именем {request.Name} уже существует");
                }
                var handlercomposition = await _composition.GetByNameCompositionAsync(request.Cell);
                if (handlercomposition == null)
                {
                    return Result<TourniquestResponse>.Failure("Ячейки не существет сначало создате");
                }
                else
                {
                    if (handlercomposition.NameTourniquest != "0")
                    {
                        return Result<TourniquestResponse>.Failure("Ячека занята");
                    }
                }

                handlercomposition.NameTourniquest = request.Name;


                var tourniquest = new Tourniquest
                {
                    Name = request.Name,
                    QuantityWires = 0,
                    QuantityRemainder = request.Quantity,
                    QuantityProduct = request.Quantity,
                    QuantityCar = 0,
                    DateTime = DateTime.UtcNow,
                    CreateAt = DateTime.UtcNow,
                    LastModified = DateTime.UtcNow,
                    Version = Guid.NewGuid(),
                    CompositionId = handlercomposition.Id,
                    Composition = handlercomposition

                };
                var history = new HistoryOperation
                {
                    UserName = user.UserName,
                    OperationType = "Создание жгута",
                    TourniquestName = request.Name,
                    Quantity = request.Quantity,
                    OccurredAt = DateTime.UtcNow
                };
                await _history.CreateHistory(history);
                await _composition.UpdateAsync(handlercomposition);
                await _repository.AddAsync(tourniquest);
                await _repository.SaveChangesAsync();
                await _composition.SaveChengesAsync();

                _logger.LogInformation("Жгут с именем {Name} создан успешно", request.Name);
                return Result<TourniquestResponse>.Success(MapToResponse(tourniquest));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при содании жгута {Name}", request.Name);
                return Result<TourniquestResponse>.Failure("Внутреняя ошибка сервера");
            }
        }

        public async Task<Result<TourniquestResponse>> AddToQuantityAsync(string name, int quantity, Guid expectedVersion, Guid userId)
        {
            try
            {
                var user = await userManager.FindByIdAsync(userId.ToString());
                if(user == null)
                {
                    return Result<TourniquestResponse>.Failure("Пользователь не найден");
                }
                _logger.LogInformation("Добавление жгутов в количестве {Quantity} к жгуту {Name}", name, quantity);
                if (string.IsNullOrEmpty(name))
                {
                    _logger.LogWarning("пустое имя");
                    return Result<TourniquestResponse>.Failure("Пустое имя");
                }
                
                if (expectedVersion == Guid.Empty)
                {
                    return Result<TourniquestResponse>.Failure("Требуется токен");
                }

                if (quantity < 0)
                {
                    return Result<TourniquestResponse>.Failure("Отрицательное количество");
                }
                var tourniquest = await _repository.GetByNameAsync(name);
                if (tourniquest == null)
                {
                    return Result<TourniquestResponse>.Failure($"Жгута с именем {name} не существет сначало создайте его");
                }
                
                if(tourniquest.QuantityWires < quantity)
                {
                    return Result<TourniquestResponse>.Failure($"Количество заготовок меньше готовой продукции. Доступно {tourniquest.QuantityWires}");
                }
                var resultupdate = await _repository.AddToQuantityWithVersionAsync(name, quantity, expectedVersion);

                if (resultupdate < 0)
                {
                    return Result<TourniquestResponse>.Failure("Ошибка обновления повторите попытку позже");
                }
                var result = await _repository.GetByNameAsync(name);
                var history = new HistoryOperation
                {
                    UserName = user.UserName,
                    OperationType = "Доавление жгутов на склад и списание заготовок с рабочего места",
                    TourniquestName = name,
                    Quantity = quantity,
                    OldVersion = expectedVersion.ToString(),
                    NewVersion = result.Version.ToString(),
                    OccurredAt = DateTime.UtcNow
                };
                await _history.CreateHistory(history);
                await _composition.SaveChengesAsync();
                await _repository.SaveChangesAsync();

                return Result<TourniquestResponse>.Success(MapToResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при добавлении к жгуту {Name}", name);
                return Result<TourniquestResponse>.Failure("Внутренняя ошибка сервера");
            }
        }
        public async Task<Result<TourniquestResponse>> RemoveFromQuantityAsync(string name, int quantity, Guid expectedVersion, Guid userId)
        {
            try
            {
                var user = await userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                {
                    return Result<TourniquestResponse>.Failure("Пользователь не найден");
                }
                _logger.LogInformation("Списание {quantity} жгутов с {Name}", name, quantity);
                if (string.IsNullOrEmpty(name))
                {
                    _logger.LogWarning("пустое имя");
                    return Result<TourniquestResponse>.Failure("Пустое имя");
                }
                
                if (expectedVersion == Guid.Empty)
                {
                    return Result<TourniquestResponse>.Failure("Требуется токен");
                }

                if (quantity < 0)
                {
                    return Result<TourniquestResponse>.Failure("Отрицательное количество");
                }
                var tourniquest = await _repository.GetByNameAsync(name);
                if (tourniquest == null)
                {
                    return Result<TourniquestResponse>.Failure($"Жгута с именем {name} не существет сначало создайте его");
                }
                
                if(tourniquest.QuantityProduct < quantity)
                {
                    return Result<TourniquestResponse>.Failure($"Количество заготовок меньше готовой продукции. Доступно {tourniquest.QuantityProduct}");
                }
                var resultupdate = await _repository.RemoveFromQuantityWithVersionAsync(name, quantity, expectedVersion);

                if (resultupdate == 0)
                {
                    return Result<TourniquestResponse>.Failure("Ошибка обновления повторите попытку позже");
                }
                var result = await _repository.GetByNameAsync(name);
                var history = new HistoryOperation
                {
                    UserName = user.UserName,
                    OperationType = "Списание жгутов со скалада",
                    TourniquestName = name,
                    Quantity = quantity,
                    OldVersion = expectedVersion.ToString(),
                    NewVersion = result.Version.ToString(),
                    OccurredAt = DateTime.UtcNow
                };
                await _history.CreateHistory(history);
                await _composition.SaveChengesAsync();
                await _repository.SaveChangesAsync();

                return Result<TourniquestResponse>.Success(MapToResponse(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при добавлении к жгуту {Name}", name);
                return Result<TourniquestResponse>.Failure("Внутренняя ошибка сервера");
            }
        }
        public async Task<Result<TourniquestResponse>> GetByNameAsync(string name, string? sessionToken, TimeSpan date)
        {
            try
            {
                var tourniquest = await _repository.GetByNameWithCompositionAsync(name);
                if (tourniquest == null)
                {
                    return Result<TourniquestResponse>.Failure("Такого жгута не существует, пробойте его создать");
                }
                
                await _repository.UpdateAsync(tourniquest);

                await _repository.SaveChangesAsync();

                var tourniquest1 = await _repository.GetByNameWithCompositionAsync(name);
                Console.WriteLine(tourniquest1.Version);
                return Result<TourniquestResponse>.Success(MapToResponse(tourniquest1));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка  при получении данных о жгуте {Name}", name);
                return Result<TourniquestResponse>.Failure("Внутренняя ошибка сервера");
            }
        }
        public async Task<Result<List<TourniquestLowStockDto>>> GetQuantityAsync(int quantity)
        {
            try
            {
                var items = await _repository.GetLowStockItemAsync(quantity);
                return Result<List<TourniquestLowStockDto>>.Success(items);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка остатков");
                return Result<List<TourniquestLowStockDto>>.Failure("Внутренняя ошибка сервера");
            }
        }
        public async Task<Result<bool>> DeleteTourniquestAsync(string name, Guid userId)
        {
            try
            {
                var user = await userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                {
                    return Result<bool>.Failure("Пользователь не найден");
                }
                var tourniquest = await _repository.GetByNameAsync(name);
                if (tourniquest == null)
                {
                    return Result<bool>.Failure("Жгут не найден");
                }
                var handlercomposition = await _composition.GetByNameTourniquestAsync(name);
                if(handlercomposition == null)
                {
                    return Result<bool>.Failure("Ячейкка не найдена");
                }
                handlercomposition.NameTourniquest = "0";
                var history = new HistoryOperation
                {
                    UserName = user.UserName,
                    OperationType = "Удаление жгута",
                    TourniquestName = name,
                    OccurredAt = DateTime.UtcNow
                };
                await _history.CreateHistory(history);
                await _composition.UpdateAsync(handlercomposition);
                await _composition.SaveChengesAsync();
                await _repository.DeleteAsync(tourniquest);
                await _repository.SaveChangesAsync();

                return Result<bool>.Success(true);
            }
            catch (Exception ex)
            {
                _logger.LogError("Ошибка при удалении жгута");
                return Result<bool>.Failure("Внутренняя ошибка сервера");
            }
        }
        
        public async Task <Result<TourniquestResponse>> AddToWiresAsync(string name, int quantity, Guid userId)
        {
            try
            {
                var user = await userManager.FindByIdAsync(userId.ToString());
                if (user == null)
                {
                    return Result<TourniquestResponse>.Failure("Пользователь не найден");
                }
                _logger.LogInformation("Добавление заготовок на рабочее место {name}", name);
                if (string.IsNullOrWhiteSpace(name))
                {
                    return Result<TourniquestResponse>.Failure("Пустое имя жгута. Напишите имя жгута");
                }
                if (quantity <= 0)
                {
                    return Result<TourniquestResponse>.Failure("Отрицительно количество. Ввудите положительное");
                }
                var handlername = await _repository.GetByNameAsync(name);
                if (handlername == null)
                {
                    return Result<TourniquestResponse>.Failure("Жгут не найден");
                }
                handlername.QuantityWires += quantity;

                var history = new HistoryOperation
                {
                    UserName = user.UserName,
                    OperationType = "Добавление заготовок на рабочее место",
                    TourniquestName = name,
                    Quantity = quantity,
                    OccurredAt = DateTime.UtcNow
                };
                await _history.CreateHistory(history);
                await _repository.UpdateAsync(handlername);
                await _repository.SaveChangesAsync();

                return Result<TourniquestResponse>.Success(MapToResponse(handlername));
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Ошибка  при добавлении данных о жгуте {Name}", name);
                return Result<TourniquestResponse>.Failure("Внутренняя ошибка сервера");
            }
        }
        private TourniquestResponse MapToResponse(Tourniquest tourniquest)
        {
            return new TourniquestResponse
            {
                Success = true,
                Data = new TourniquestResponse.TourniquestData
                {
                    Id = tourniquest.Id,  // ← добавить Id
                    Name = tourniquest.Name,
                    QuantityProduct = tourniquest.QuantityProduct,  // ← добавить
                    QuantityWires = tourniquest.QuantityWires,
                    DateTime = tourniquest.DateTime,  // ← добавить
                    QuantityRemainder = tourniquest.QuantityRemainder,
                    QuantityCar = tourniquest.QuantityCar,  // ← добавить
                    Version = tourniquest.Version,
                    Composition = tourniquest.Composition == null ? null : new TourniquestResponse.TourniquestData.CompositionInfo
                    {
                        Name = tourniquest.Composition.Cell,
                        
                    }
                }
            };

        }
        public async Task<Result<CursorResult<TourniquestListDto>>> GetTourniquestAsync(string? cursor, int limit, string? sortBy, string? sortOrder)
        {
            try
            {
                _logger.LogInformation("Получение списка жгутов: cursor={Cursor}, limit={Limit}, sortBy={SortBy}, sortOrder={SortOrder}",
                cursor, limit, sortBy, sortOrder);
                var query = _context.Tourniquests.AsQueryable();
                if (!string.IsNullOrEmpty(cursor))
                {
                    var lastId = DecodeCursor(cursor);
                    query = query.Where(ietm => ietm.Id < lastId);
                }
                    query = (sortBy?.ToLower(), sortOrder?.ToLower()) switch
                    {
                        ("name", "asc") => query.OrderBy(t => t.Name),
                        ("name", "desc") => query.OrderByDescending(t => t.Name),
                        ("quantity", "asc") => query.OrderBy(t => t.QuantityRemainder),
                        ("quantity", "desc") => query.OrderByDescending(t => t.QuantityRemainder),
                        ("wires", "asc") => query.OrderBy(t => t.QuantityWires),
                        ("wires", "desc") => query.OrderByDescending(t => t.QuantityWires),
                        ("modified", "asc") => query.OrderBy(t => t.LastModified),
                        ("modified", "desc") => query.OrderByDescending(t => t.LastModified),
                        _ => query.OrderByDescending(t => t.CreateAt)
                    };

                    var totalCount = await _context.Tourniquests.CountAsync();

                    var items = await query.Take(limit + 1)
                    .Select(t => new TourniquestListDto
                    {
                        Id = t.Id,
                        Name = t.Name,
                        QuantityRemainder = t.QuantityRemainder,
                        QuantityWires = t.QuantityWires,
                        QuantityProduct = t.QuantityProduct,
                        QuantityCar = t.QuantityCar,
                        CreatedAt = t.CreateAt,
                        LastModified = t.LastModified,
                        Version = t.Version,
                        Status = GetStatusString(t.QuantityRemainder, t.QuantityWires),
                        Cell = t.Composition != null ? t.Composition.Cell : 0
                    })
                    .ToListAsync();
                    
                    var hasMore = items.Count > limit;
                    var resultItems = items.Take(limit).ToList();

                    var nextCursor = hasMore && resultItems.Any()
                    ? EncodeCursor(resultItems.Last().Id)
                    : null;

                    return Result<CursorResult<TourniquestListDto>>.Success(new CursorResult<TourniquestListDto>
                    {
                        Items = resultItems,
                        NextCursor = nextCursor,
                        HasMore = hasMore,
                        TotalCount = totalCount
                    });
                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка жгутов");
                return Result<CursorResult<TourniquestListDto>>.Failure("Ошибка при получении данных");
            }
        }
        public async Task<Result<CursorResult<TourniquestHistoryDto>>> GetHistoryAsync( DateTime? from, DateTime? to, string? cursor, int limit)
        {
            try
            {
                _logger.LogInformation("Получение истории операций: from={From}, to={To}, cursor={Cursor}, limit={Limit}",
                from, to, cursor, limit);

                var query = _context.HistoryOperations.AsQueryable();

                if(from.HasValue)
                    query = query.Where(h => h.OccurredAt >= from.Value);
                if(to.HasValue)
                    query = query.Where(h => h.OccurredAt <= to.Value);

                if (!string.IsNullOrEmpty(cursor))
                {
                    var lastId = DecodeCursor(cursor);
                    query = query.Where(h => h.Id < lastId);
                }
                query = query.OrderByDescending(h => h.OccurredAt);

                var totalCount = await query.CountAsync();

                var items = await query.Take(limit + 1)
                            .Select(h => new TourniquestHistoryDto
                            {
                                Id = h.Id,
                                TourniquestName = h.TourniquestName,
                                OperationType = h.OperationType,
                                Quantity = h.Quantity,
                                OldVersion = h.OldVersion,
                                NewVersion = h.NewVersion,
                                OccurredAt = h.OccurredAt,
                                UserName = h.UserName
                            }).ToListAsync();
                var hasMore = items.Count > limit; 
                var resultItems = items.Take(limit).ToList();

                var nextCursor = hasMore && resultItems.Any()
                ? EncodeCursor(resultItems.Last().Id) : null;

                return Result<CursorResult<TourniquestHistoryDto>>.Success(new CursorResult<TourniquestHistoryDto>
                {
                    Items = resultItems,
                    NextCursor = nextCursor,
                    HasMore = hasMore,
                    TotalCount = totalCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении истории операций");
                return Result<CursorResult<TourniquestHistoryDto>>.Failure("Ошибка при получении истории");
            }
        }
        public async Task<Result<CursorResult<TourniquestListDto>>> GetLowStockAsync( int quantity, string? cursor, int limit)
        {
            try
            {
                _logger.LogInformation("Получение жгутов с низким остатком: quantity={Quantity}, cursor={Cursor}, limit={Limit}",
                    quantity, cursor, limit);

                var query = _context.Tourniquests.Where(t => t.QuantityRemainder <= quantity);

                if (!string.IsNullOrEmpty(cursor))
                {
                    var lastId = DecodeCursor(cursor);
                    query = query.Where(t => t.Id < lastId);
                }
                query = query.OrderBy(t => t.QuantityRemainder)
                    .ThenByDescending(t => t.CreateAt);

                var totalCount = await query.CountAsync();

                var items = await query.Take(limit + 1)
                                .Select(t => new TourniquestListDto
                                {
                                    Id = t.Id,
                                    Name = t.Name,
                                    QuantityRemainder = t.QuantityRemainder,
                                    QuantityWires = t.QuantityWires,
                                    QuantityProduct = t.QuantityProduct,
                                    QuantityCar = t.QuantityCar,
                                    CreatedAt = t.CreateAt,
                                    LastModified = t.LastModified,
                                    Version = t.Version,
                                    Status = GetStatusString(t.QuantityRemainder, t.QuantityWires),
                                    Cell = t.Composition != null ? t.Composition.Cell : 0
                                }).ToListAsync();

                var hasMore = items.Count > limit;
                var resultItems = items.Take(limit).ToList();

                var nextCursor = hasMore && resultItems.Any()
                    ? EncodeCursor(resultItems.Last().Id)
                    : null;

                return Result<CursorResult<TourniquestListDto>>.Success(new CursorResult<TourniquestListDto>
                {
                    Items = resultItems,
                    NextCursor = nextCursor,
                    HasMore = hasMore,
                    TotalCount = totalCount
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении списка жгутов с низким остатком");
                return Result<CursorResult<TourniquestListDto>>.Failure("Ошибка при получении данных");
            }
        }
        private static string GetStatusString(int QuantityRemainder, int QuantityWires)
        {
            if(QuantityRemainder <= 0) return "out_of_stock";
            if(QuantityRemainder <= 10) return "critical";
            if(QuantityRemainder <= 50) return "low";
            if(QuantityWires <= 0) return "no_wires";
            if(QuantityWires <= 50) return "low_wires";
            return "ok";
        }

        private string EncodeCursor(int id)
        {
            var cursorData = System.Text.Encoding.UTF8.GetBytes($"{id}");
            return Convert.ToBase64String(cursorData);
        }
        private int DecodeCursor(string cursor)
        {
            var decoded = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(cursor));
            return int.Parse(decoded);
        }
    }
}
