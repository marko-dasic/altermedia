using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NewsAgency.Api.Database;
using NewsAgency.Api.Database.Models;
using NewsAgency.Api.Dtos;

namespace NewsAgency.Api.Repositories;

public interface INewsRepository
{
    Task<List<GetNewsDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<GetNewsDto?> GetByIdAsync(int id, CancellationToken cancellationToken);
    Task<NewsItem> CreateAsync(CreateNewsDto request, CancellationToken cancellationToken);
    Task<UpdateNewsResult> UpdateAsync(LockValidationResult lockResult, UpdateNewsDto request, CancellationToken cancellationToken);
    GetNewsDto MapToDto(NewsItem news);
}

public class NewsRepository : INewsRepository
{
    private readonly NewsDbContext _dbContext;
    private readonly IValidator<CreateNewsDto> _createValidator;

    public NewsRepository(NewsDbContext dbContext, IValidator<CreateNewsDto> createValidator)
    {
        _dbContext = dbContext;
        _createValidator = createValidator;
    }

    public async Task<List<GetNewsDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var res= await _dbContext.News
            .AsNoTracking()
            .OrderByDescending(n => n.CreatedAt)
            .ToListAsync(cancellationToken);

        return res.Select(MapToDto).ToList();
    }

    public async Task<GetNewsDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var res = await _dbContext.News
            .AsNoTracking()
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);
        
        return res is null ? null : MapToDto(res);
    }

    public async Task<NewsItem> CreateAsync(CreateNewsDto request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAsync(request, cancellationToken);

        var now = DateTimeOffset.UtcNow;
        var news = new NewsItem
        {
            Title = request.Title,
            Body = request.Body,
            CreatedAt = now,
            UpdatedAt = now
        };

        _dbContext.News.Add(news);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return news;
    }

    public async Task<UpdateNewsResult> UpdateAsync(
        LockValidationResult lockResult,
        UpdateNewsDto request,
        CancellationToken cancellationToken)
    {
        switch (lockResult.Status)
        {
            case LockValidationStatus.NotFound:
            case LockValidationStatus.LockedByOther:
            case LockValidationStatus.NoActiveLock:
                return new UpdateNewsResult(lockResult.Status, null, lockResult.LockedBy, lockResult.ExpiresAt);
        }

        var news = lockResult.News!;
        news.Title = request.Title;
        news.Body = request.Body;
        news.UpdatedAt = DateTimeOffset.UtcNow;
        news.LockedBy = null;
        news.LockExpiresAt = null;

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new UpdateNewsResult(LockValidationStatus.Ok, news, null, null);
    }

    public GetNewsDto MapToDto(NewsItem news) =>
        new(news.Id, news.Title, news.Body, news.CreatedAt, news.UpdatedAt, news.LockedBy, news.LockExpiresAt);
}

public record UpdateNewsResult(
    LockValidationStatus Status,
    NewsItem? News,
    string? LockedBy,
    DateTimeOffset? ExpiresAt);

