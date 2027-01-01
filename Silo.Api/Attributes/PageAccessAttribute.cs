using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using Silo.Domains.Services;

namespace Silo.Api.Attributes;

/// <summary>Allows Admin, or a user who was granted the given page on the access screen.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class PageAccessAttribute : TypeFilterAttribute
{
    public PageAccessAttribute(string pageUrl) : base(typeof(PageAccessFilter))
    {
        Arguments = new object[] { pageUrl };
    }
}

public sealed class PageAccessFilter(WmsApiContext dbContext, string pageUrl) : IAsyncAuthorizationFilter
{
    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;

        if (user.Identity?.IsAuthenticated != true)
        {
            return;
        }

        if (user.FindAll(ClaimTypes.Role).Any(r => r.Value.Equals("admin", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);

        var allowed = await dbContext.UserClaims.AnyAsync(
            c => c.UserId == userId && c.ClaimType == ClaimTypes.Authentication && c.ClaimValue == pageUrl,
            context.HttpContext.RequestAborted);

        if (!allowed)
        {
            context.Result = new ForbidResult("Bearer");
        }
    }
}
