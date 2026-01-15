using Microsoft.Extensions.Options;
using NewsAgency.Api.Options;
using NewsAgency.Api.Middleware.Utilities;

namespace NewsAgency.Api.Middleware;

public class EmailUserMiddleware
{
    private readonly RequestDelegate _next;
    private readonly UsersOptions _options;

    public EmailUserMiddleware(RequestDelegate next, IOptions<UsersOptions> options)
    {
        _next = next;
        _options = options.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue("X-User-Email", out var header) ||
            string.IsNullOrWhiteSpace(header))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Missing X-User-Email header.");
            return;
        }

        var email = header.ToString().Trim();
        if (_options.Allowed.Any() &&
            !_options.Allowed.Contains(email, StringComparer.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsync("Email not allowed.");
            return;
        }

        context.Items[HttpContextItemKeys.UserEmail] = email;
        await _next(context);
    }
}

