using FluentValidation;
using Microsoft.EntityFrameworkCore;
using NewsAgency.Api.Database;
using NewsAgency.Api.Dtos;

namespace NewsAgency.Api.Validators;

public class LockRequestDtoValidator : AbstractValidator<LockRequestDto>
{
    private readonly NewsDbContext _dbContext;

    public LockRequestDtoValidator(NewsDbContext dbContext)
    {
        _dbContext = dbContext;

        RuleFor(x => x)
            .Custom(ValidateLockAvailability);
    }

    private void ValidateLockAvailability(
        LockRequestDto request,
        ValidationContext<LockRequestDto> context)
    {
        if (!context.RootContextData.TryGetValue("UserEmail", out var emailObj) ||
            emailObj is not string userEmail ||
            string.IsNullOrWhiteSpace(userEmail))
        {
            return;
        }

        var news = _dbContext.News
            .AsNoTracking()
            .FirstOrDefault(x => x.Id == request.Id);

        if (news is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(news.LockedBy) &&
            news.LockExpiresAt.HasValue &&
            news.LockExpiresAt > DateTimeOffset.UtcNow &&
            !string.Equals(news.LockedBy, userEmail, StringComparison.OrdinalIgnoreCase))
        {
            context.AddFailure("News is locked by another user.");
        }
    }
}

public record UnlockRequest(int Id, string UserEmail);

public class UnlockRequestValidator : AbstractValidator<UnlockRequest>
{
    public const string NotLockedErrorCode = "NotLocked";
    public const string NotOwnerErrorCode = "NotOwner";

    private readonly NewsDbContext _dbContext;

    public UnlockRequestValidator(NewsDbContext dbContext)
    {
        _dbContext = dbContext;

        RuleFor(x => x)
            .CustomAsync(ValidateUnlockRequestAsync);
    }

    private async Task ValidateUnlockRequestAsync(
        UnlockRequest request,
        ValidationContext<UnlockRequest> context,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.UserEmail))
        {
            return;
        }

        var news = await _dbContext.News
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.Id, cancellationToken);

        if (news is null)
        {
            return;
        }

        if (string.IsNullOrWhiteSpace(news.LockedBy))
        {
            context.AddFailure(new FluentValidation.Results.ValidationFailure(
                nameof(UnlockRequest.Id),
                "News is not locked.")
            {
                ErrorCode = NotLockedErrorCode
            });
            return;
        }

        if (!string.Equals(news.LockedBy, request.UserEmail, StringComparison.OrdinalIgnoreCase))
        {
            context.AddFailure(new FluentValidation.Results.ValidationFailure(
                nameof(UnlockRequest.Id),
                "Cannot release lock owned by another user.")
            {
                ErrorCode = NotOwnerErrorCode
            });
        }
    }
}



