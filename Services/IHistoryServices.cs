using Microsoft.EntityFrameworkCore;
using ResultsApiCalculation.ClassCraete;
using WebCompositionService.Server.Common;
using WebCompositionService.Server.DTOModel;
using WebCompositionService.Server.Repositories;
using HistoryWebComposition;
using Microsoft.AspNetCore.Identity;
using WebCompositionService.Server.Models;
using Microsoft.AspNetCore.Http.Features;

namespace WebCompositionService.Server.Services
{
    public interface IHistoryServices
    {
        Task<Result<HistoryResult<TourniquestHistoryDto>>> GetResultAsync(DateTime? from, DateTime? to, string? cursor, int limit);
        Task<Result<bool>> DeleteHistoryAsync(int id);
    }
    public class HistoryServices : IHistoryServices
    {
        private readonly IHistory _history;
        private readonly ILogger<HistoryServices> _logger;

        public HistoryServices(IHistory history, ILogger<HistoryServices> logger)
        {
            _history = history;
            _logger = logger;
        }

        public async Task<Result<HistoryResult<TourniquestHistoryDto>>> GetResultAsync(DateTime? from, DateTime? to, string? cursor, int limit)
        {
            try
            {
                if(from == null && to == null)
                {
                    var result = await _history.GetHistory(limit);
                    var resultList = result
                                    .Take(limit + 1)
                                    .Select(h => new TourniquestHistoryDto
        {
            Id = h.Id,
            TourniquestName = h.TourniquestName,
            OperationType = h.OperationType,
            Quantity = h.Quantity,
            OldVersion = h.OldVersion,
            NewVersion = h.NewVersion,
            OccurredAt = h.OccurredAt,
            UserName = h.UserName,
            CompositionCell = h.CompositionCell
        })
        .ToList();

                    return Result<HistoryResult<TourniquestHistoryDto>>.Success(
                        new HistoryResult<TourniquestHistoryDto>
                        {
                            Items = resultList,
                            period = new HistoryResult<TourniquestHistoryDto>.Period
                            {
                                From=from,
                                To = to

                            }
                        }
                    );
                    
                }
                else if(from !=null && to == null)
                {
                    var result = await _history.GetHistoryPeriodFrom(from, limit);
                    var resultList = result
                                    .Take(limit + 1)
                                    .Select(h => new TourniquestHistoryDto
                                    {
                                        Id = h.Id,
                                        TourniquestName = h.TourniquestName,
                                        OperationType = h.OperationType,
                                        Quantity = h.Quantity,
                                        OldVersion = h.OldVersion,
                                        NewVersion = h.NewVersion,
                                        OccurredAt = h.OccurredAt,
                                        UserName = h.UserName,
                                        CompositionCell = h.CompositionCell
                                    })
        .ToList();

                    return Result<HistoryResult<TourniquestHistoryDto>>.Success(
                        new HistoryResult<TourniquestHistoryDto>
                        {
                            Items = resultList,
                            period = new HistoryResult<TourniquestHistoryDto>.Period
                            {
                                From = from,
                                To = to

                            }
                        }
                    );
                }
                else if(from == null && to != null)
                {
                    var result = await _history.GetHistoryPeriodTo(to, limit);
                    var resultList = result
                                    .Take(limit + 1)
                                    .Select(h => new TourniquestHistoryDto
                                    {
                                        Id = h.Id,
                                        TourniquestName = h.TourniquestName,
                                        OperationType = h.OperationType,
                                        Quantity = h.Quantity,
                                        OldVersion = h.OldVersion,
                                        NewVersion = h.NewVersion,
                                        OccurredAt = h.OccurredAt,
                                        UserName = h.UserName,
                                        CompositionCell = h.CompositionCell
                                    })
        .ToList();

                    return Result<HistoryResult<TourniquestHistoryDto>>.Success(
                        new HistoryResult<TourniquestHistoryDto>
                        {
                            Items = resultList,
                            period = new HistoryResult<TourniquestHistoryDto>.Period
                            {
                                From = from,
                                To = to

                            }
                        }
                    );
                }
                else
                {
                    var result = await _history.GetHistoryPeriod(from, to, limit);
                    var resultList = result
                                    .Take(limit + 1)
                                    .Select(h => new TourniquestHistoryDto
                                    {
                                        Id = h.Id,
                                        TourniquestName = h.TourniquestName,
                                        OperationType = h.OperationType,
                                        Quantity = h.Quantity,
                                        OldVersion = h.OldVersion,
                                        NewVersion = h.NewVersion,
                                        OccurredAt = h.OccurredAt,
                                        UserName = h.UserName,
                                        CompositionCell = h.CompositionCell
                                    })
        .ToList();

                    return Result<HistoryResult<TourniquestHistoryDto>>.Success(
                        new HistoryResult<TourniquestHistoryDto>
                        {
                            Items = resultList,
                            period = new HistoryResult<TourniquestHistoryDto>.Period
                            {
                                From = from,
                                To = to

                            }
                        }
                    );
                }
                
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при получении истории операций");
                return Result<HistoryResult<TourniquestHistoryDto>>.Failure("Ошибка при получении истории операций");
            }
        }

        public async Task<Result<bool>> DeleteHistoryAsync(int id)
        {
            try
            {
                var history = await _history.GetHsitoryId(id);
                if(history == null)
                {
                    return Result<bool>.Failure("Запись истории по указанной Id не найдена");
                }

                var success = await _history.DeleteHistory(history);
                if (success)
                {
                    return Result<bool>.Success(true);
                }
                return Result<bool>.Failure("Не удалось удалить запись истории");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Ошибка при удалении истории операции");
                return Result<bool>.Failure("Ошибка при удалении истории операции");
            }
        }
    }
}