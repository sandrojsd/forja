using Forja.Application.Abstractions;

namespace Forja.Infrastructure.Tenancy;

public class TenantContext : ITenantContext
{
    public Guid? TenantId { get; private set; }
    public Guid? UserId { get; private set; }
    public string? Role { get; private set; }
    public bool IsAuthenticated => TenantId.HasValue && UserId.HasValue;

    public void Set(Guid tenantId, Guid userId, string role)
    {
        TenantId = tenantId;
        UserId = userId;
        Role = role;
    }

    public void SetTenant(Guid tenantId)
    {
        TenantId = tenantId;
    }
}
