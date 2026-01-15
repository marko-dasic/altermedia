
namespace NewsAgency.Api.Database.Models;

public class NewsItem
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public string? LockedBy { get; set; }
    public DateTimeOffset? LockExpiresAt { get; set; }
}

