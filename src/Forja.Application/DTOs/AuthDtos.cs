using Forja.Domain.Enums;

namespace Forja.Application.DTOs;

public record RegisterTenantRequest(
    string TenantName,
    string? Slug,
    string PrimaryColor,
    string FullName,
    string Email,
    string Password);

public record LoginRequest(string Email, string Password);

public record AuthResponse(
    string Token,
    Guid UserId,
    string FullName,
    string Email,
    string Role,
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    string PrimaryColor,
    string? LogoUrl,
    Guid? StudentId);

public record MeResponse(
    Guid UserId,
    string FullName,
    string Email,
    string Role,
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    string PrimaryColor,
    string? LogoUrl,
    Guid? StudentId,
    StudentDto? Student);
