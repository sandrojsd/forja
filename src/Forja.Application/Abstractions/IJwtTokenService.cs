using Forja.Domain.Entities;

namespace Forja.Application.Abstractions;

public interface IJwtTokenService
{
    string GenerateToken(User user, Tenant tenant);
}
