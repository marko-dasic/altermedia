namespace NewsAgency.Api.Middleware.Utilities;

public static class HttpContextExtensions
{
    public static string GetUserEmail(this HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-User-Email", out var header) &&
            !string.IsNullOrWhiteSpace(header))
        {
            string email = header.ToString().Trim();
            context.Items[HttpContextItemKeys.UserEmail] = email;
            return email;
        }

        throw new InvalidOperationException("User email is not available in the request context.");
    }
}


