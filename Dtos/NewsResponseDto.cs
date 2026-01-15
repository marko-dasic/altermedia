namespace NewsAgency.Api.Dtos;

public record GetNewsDto(
    int Id,
    string Title,
    string Body,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    string? LockedBy,
    DateTimeOffset? LockExpiresAt);

