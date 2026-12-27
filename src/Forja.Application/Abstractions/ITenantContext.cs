namespace Forja.Application.Abstractions;

public interface ITenantContext
{
    Guid? TenantId { get; }
    Guid? UserId { get; }
    string? Role { get; }
    bool IsAuthenticated { get; }
    void SetTenant(Guid tenantId);
}
