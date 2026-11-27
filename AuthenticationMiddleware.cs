using System.Text.Json;

public class AuthenticationMiddleware
{
    private readonly RequestDelegate _next;

    public AuthenticationMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (!context.Request.Headers.TryGetValue(
            "Authorization",
            out var authHeader))
        {
            context.Response.StatusCode = 401;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized"
            });

            return;
        }

        var token = authHeader.ToString()
                              .Replace("Bearer ", "");

        if (token != "TechHiveSecretToken")
        {
            context.Response.StatusCode = 401;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized"
            });

            return;
        }

        await _next(context);
    }
}