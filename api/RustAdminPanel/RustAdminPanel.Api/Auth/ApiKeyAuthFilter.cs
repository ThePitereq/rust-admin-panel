using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace RustAdminPanel.Api.Auth;

public class ApiKeyAuthFilter(IConfiguration config) : IAuthorizationFilter
{
    private const string HeaderName = "X-Api-Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        string? expected = config["Ingest:ApiKey"];
        if (string.IsNullOrEmpty(expected))
        {
            context.Result = new StatusCodeResult(StatusCodes.Status500InternalServerError);
            return;
        }
        if (!context.HttpContext.Request.Headers.TryGetValue(HeaderName, out var provided) || !CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided.ToString()), Encoding.UTF8.GetBytes(expected)))
            context.Result = new UnauthorizedResult();
    }
}
