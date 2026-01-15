using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NewsAgency.Api.Database;
using NewsAgency.Api.Database.Models;
using NewsAgency.Api.Dtos;
using NewsAgency.Api.Options;
using NewsAgency.Api.Validators;

namespace NewsAgency.Api.Repositories;

public interface ILockRepository
{
    Task<LockResult> TakeLockAsync(LockRequestDto request, string userEmail, CancellationToken cancellationToken);
    Task<UnlockResult> UnlockAsync(int newsId, string userEmail, CancellationToken cancellationToken);
    Task<LockValidationResult> EnsureLockAsync(int newsId, string userEmail, CancellationToken cancellationToken);
}

public class LockRepository : ILockRepository
{
    private readonly NewsDbContext _dbContext;
    private readonly LockingOptions _options;
    private readonly IValidator<LockRequestDto> _lockRequestValidator;
    private readonly IValidator<UnlockRequest> _unlockRequestValidator;

    public LockRepository(
        NewsDbContext dbContext,
        IOptions<LockingOptions> options,
        IValidator<LockRequestDto> lockRequestValidator,
        IValidator<UnlockRequest> unlockRequestValidator)
    {
        _dbContext = dbContext;
        _options = options.Value;
        _lockRequestValidator = lockRequestValidator;
        _unlockRequestValidator = unlockRequestValidator;
    }

    public async Task<LockResult> TakeLockAsync(LockRequestDto request, string userEmail, CancellationToken cancellationToken)
    {
        var validationContext = new ValidationContext<LockRequestDto>(request);
        validationContext.RootContextData["UserEmail"] = userEmail;

        var validationResult = await _lockRequestValidator.ValidateAsync(validationContext, cancellationToken);
        if (!validationResult.IsValid) throw new ValidationException(validationResult.Errors);

        var news = await _dbContext.News.FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);
        if (news is null) return new LockResult(LockResultStatus.NotFound, null, null);

        ClearIfExpired(news);

        var now = DateTimeOffset.UtcNow;
        news.LockedBy = userEmail;
        news.LockExpiresAt = now.AddMinutes(_options.DefaultMinutes);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new LockResult(LockResultStatus.Success, news.LockedBy, news.LockExpiresAt);
    }

    public async Task<UnlockResult> UnlockAsync(int newsId, string userEmail, CancellationToken cancellationToken)
    {
        var news = await _dbContext.News.FirstOrDefaultAsync(x => x.Id == newsId, cancellationToken);
        if (news is null)
        {
            return new UnlockResult(UnlockResultStatus.NotFound, null);
        }

        ClearIfExpired(news);

        var validationResult = await _unlockRequestValidator.ValidateAsync(new UnlockRequest(newsId, userEmail), cancellationToken);

        if (!validationResult.IsValid)
        {
            var hasNotLocked = validationResult.Errors.Any(x =>
                x.ErrorCode == UnlockRequestValidator.NotLockedErrorCode);
            if (hasNotLocked)
            {
                return new UnlockResult(UnlockResultStatus.NotLocked, null);
            }

            var hasNotOwner = validationResult.Errors.Any(x =>
                x.ErrorCode == UnlockRequestValidator.NotOwnerErrorCode);
            if (hasNotOwner)
            {
                return new UnlockResult(UnlockResultStatus.NotOwner, news.LockedBy);
            }
        }

        news.LockedBy = null;
        news.LockExpiresAt = null;
        await _dbContext.SaveChangesAsync(cancellationToken);

        return new UnlockResult(UnlockResultStatus.Released, null);
    }

    public async Task<LockValidationResult> EnsureLockAsync(int newsId, string userEmail, CancellationToken cancellationToken)
    {
        var news = await _dbContext.News.FirstOrDefaultAsync(x => x.Id == newsId, cancellationToken);
        if (news is null)
        {
            return new LockValidationResult(LockValidationStatus.NotFound, null, null, null);
        }

        ClearIfExpired(news);

        if (string.IsNullOrWhiteSpace(news.LockedBy) || news.LockExpiresAt is null)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return new LockValidationResult(LockValidationStatus.NoActiveLock, news, null, null);
        }

        if (!string.Equals(news.LockedBy, userEmail, StringComparison.OrdinalIgnoreCase))
        {
            return new LockValidationResult(LockValidationStatus.LockedByOther, news, news.LockedBy, news.LockExpiresAt);
        }

        return new LockValidationResult(LockValidationStatus.Ok, news, news.LockedBy, news.LockExpiresAt);
    }

    private void ClearIfExpired(NewsItem news)
    {
        if (news.LockExpiresAt.HasValue && news.LockExpiresAt <= DateTimeOffset.UtcNow)
        {
            news.LockedBy = null;
            news.LockExpiresAt = null;
        }
    }

}

public record LockResult(LockResultStatus Status, string? LockedBy, DateTimeOffset? ExpiresAt);

public enum LockResultStatus
{
    Success,
    LockedByOther,
    NotFound
}

public record UnlockResult(UnlockResultStatus Status, string? LockedBy);

public enum UnlockResultStatus
{
    Released,
    NotOwner,
    NotFound,
    NotLocked
}

public record LockValidationResult(LockValidationStatus Status, NewsItem? News, string? LockedBy, DateTimeOffset? ExpiresAt);

public enum LockValidationStatus
{
    Ok,
    LockedByOther,
    NotFound,
    NoActiveLock
}

