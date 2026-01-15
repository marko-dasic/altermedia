using Microsoft.AspNetCore.Mvc;
using NewsAgency.Api.Dtos;
using NewsAgency.Api.Repositories;
using NewsAgency.Api.Middleware.Utilities;

namespace NewsAgency.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NewsController : ControllerBase
{
    private readonly INewsRepository _newsRepository;
    private readonly ILockRepository _lockRepository;

    public NewsController(INewsRepository newsRepository, ILockRepository lockRepository)
    {
        _newsRepository = newsRepository;
        _lockRepository = lockRepository;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GetNewsDto>>> GetAll(CancellationToken cancellationToken)
    {
        var news = await _newsRepository.GetAllAsync(cancellationToken);

        return Ok(news);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GetNewsDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var news = await _newsRepository.GetByIdAsync(id, cancellationToken);

        return news is null ? NotFound() : Ok(news);
    }

    [HttpPost]
    public async Task<ActionResult<GetNewsDto>> Create([FromBody] CreateNewsDto request, CancellationToken cancellationToken)
    {
        var news = await _newsRepository.CreateAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = news.Id }, _newsRepository.MapToDto(news));
    }

    [HttpPost("lock")]
    public async Task<ActionResult> TakeLock([FromBody] LockRequestDto request, CancellationToken cancellationToken)
    {
        var email = HttpContext.GetUserEmail();
        var result = await _lockRepository.TakeLockAsync(request, email, cancellationToken);

        return result.Status switch
        {
            LockResultStatus.NotFound => NotFound(),
            LockResultStatus.LockedByOther => Conflict(ConflictPayload("News is locked by another user", result.LockedBy, result.ExpiresAt)),
            _ => Ok(new { lockedBy = result.LockedBy, lockExpiresAt = result.ExpiresAt })
        };
    }

    [HttpDelete("{id:int}/lock")]
    public async Task<ActionResult> Unlock(int id, CancellationToken cancellationToken)
    {
        var email = HttpContext.GetUserEmail();
        var result = await _lockRepository.UnlockAsync(id, email, cancellationToken);

        return result.Status switch
        {
            UnlockResultStatus.NotFound => NotFound(),
            UnlockResultStatus.NotOwner => Conflict(ConflictPayload("Can't release lock because it's owned by another user", result.LockedBy, null)),
            _ => NoContent()
        };
    }

    [HttpPut]
    public async Task<ActionResult<GetNewsDto>> Update([FromBody] UpdateNewsDto request, CancellationToken cancellationToken)
    {
        var email = HttpContext.GetUserEmail();
        var lockResult = await _lockRepository.EnsureLockAsync(request.Id, email, cancellationToken);
        var updateResult = await _newsRepository.UpdateAsync(lockResult, request, cancellationToken);

        return updateResult.Status switch
        {
            LockValidationStatus.NotFound => NotFound(),
            LockValidationStatus.LockedByOther => Conflict(ConflictPayload("News is locked by anohter user", updateResult.LockedBy, updateResult.ExpiresAt)),
            LockValidationStatus.NoActiveLock => Conflict(ConflictPayload("A lock is required to edit this news item", updateResult.LockedBy, updateResult.ExpiresAt)),
            _ => Ok(_newsRepository.MapToDto(updateResult.News!))
        };
    }

    private static object ConflictPayload(string message, string? lockedBy, DateTimeOffset? expiresAt) =>
        new { message, lockedBy, lockExpiresAt = expiresAt };
}

