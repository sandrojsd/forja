namespace Forja.Application.DTOs;

public record TenantSettingsDto(
    string Name,
    string Slug,
    string BrandName,
    string AccentColor,
    string? LogoUrl,
    string? WhatsAppNumber,
    decimal? DefaultMonthlyFee,
    string TimeZoneId,
    IReadOnlyList<TimeZoneOptionDto> AvailableTimeZones);

public record TimeZoneOptionDto(string Id, string Label);

public record UpdateTenantSettingsRequest(
    string BrandName,
    string AccentColor,
    string? WhatsAppNumber,
    decimal? DefaultMonthlyFee,
    string TimeZoneId);

public record TenantBrandingDto(
    string BrandName,
    string AccentColor,
    string? LogoUrl,
    string? WhatsAppNumber);
