namespace NoteAgent.Infrastructure;

public class UserDetailMiddleware
{
    private readonly RequestDelegate _next;
    public UserDetailMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task Invoke(HttpContext httpContext)
    {
        if (httpContext.User.Identity.IsAuthenticated)
        {
            var claimPrincipal = httpContext.User;
            
            string userId = claimPrincipal.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            string email = claimPrincipal.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
            
            httpContext.Items["UserId"] = userId;
            httpContext.Items["Email"] = email;
        }
        
        await _next(httpContext);
    }
}

//Extension method for userdetails middleware to inject in the http request pipeline
public static class UserDetailMiddlewareExtensions
{
    public static IApplicationBuilder UseUserDetailMiddleware(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<UserDetailMiddleware>();
    }
}