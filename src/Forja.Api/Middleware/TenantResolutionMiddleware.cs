using System.Security.Claims;
using Forja.Application.Abstractions;
using Forja.Infrastructure.Tenancy;

namespace Forja.Api.Middleware;

public class TenantResolutionMiddleware
{
    private readonly RequestDelegate _next;

    public TenantResolutionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        if (context.User.Identity?.IsAuthenticated == true && tenantContext is TenantContext concrete)
        {
            var tenantClaim = context.User.FindFirst("tenant_id")?.Value;
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? context.User.FindFirst("sub")?.Value;
            var role = context.User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;

            if (Guid.TryParse(tenantClaim, out var tenantId) && Guid.TryParse(userIdClaim, out var userId))
            {
                concrete.Set(tenantId, userId, role);
            }
        }

        await _next(context);
    }
}
