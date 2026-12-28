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
    string BrandName,
    string PrimaryColor,
    string AccentColor,
    string? LogoUrl,
    string? WhatsAppNumber,
    Guid? StudentId);

public record MeResponse(
    Guid UserId,
    string FullName,
    string Email,
    string Role,
    Guid TenantId,
    string TenantName,
    string TenantSlug,
    string BrandName,
    string PrimaryColor,
    string AccentColor,
    string? LogoUrl,
    string? WhatsAppNumber,
    Guid? StudentId,
    StudentDto? Student);
