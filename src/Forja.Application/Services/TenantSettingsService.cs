using Forja.Application.Abstractions;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Services;

public class TenantSettingsService
{
    private const decimal MaxMonthlyFee = 99_999_999.99m;

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public TenantSettingsService(IApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<TenantSettingsDto> GetSettingsAsync(CancellationToken ct = default)
    {
        var tenant = await RequireTenantAsync(ct);
        return ToDto(tenant);
    }

    public async Task<TenantBrandingDto> GetBrandingAsync(CancellationToken ct = default)
    {
        var tenant = await RequireTenantAsync(ct);
        return new TenantBrandingDto(
            tenant.EffectiveBrandName,
            tenant.AccentColor,
            tenant.LogoUrl,
            tenant.WhatsAppNumber);
    }

    public async Task<TenantSettingsDto> UpdateSettingsAsync(
        UpdateTenantSettingsRequest request,
        CancellationToken ct = default)
    {
        var tenant = await RequireTenantAsync(ct);

        var brandName = request.BrandName?.Trim() ?? string.Empty;
        if (brandName.Length == 0)
        {
            throw new ArgumentException("Nome da marca é obrigatório.");
        }

        if (brandName.Length > 200)
        {
            throw new ArgumentException("Nome da marca deve ter no máximo 200 caracteres.");
        }

        if (!ColorHelper.IsValidHexColor(request.AccentColor))
        {
            throw new ArgumentException("Cor de destaque inválida. Use um hex como #E85D04.");
        }

        var timeZone = BrazilianTimeZones.Options.FirstOrDefault(o =>
            string.Equals(o.Id, request.TimeZoneId?.Trim(), StringComparison.OrdinalIgnoreCase))
            ?? throw new ArgumentException("Fuso horário não suportado.");

        if (request.DefaultMonthlyFee is < 0 or > MaxMonthlyFee)
        {
            throw new ArgumentException("Mensalidade padrão inválida.");
        }

        var whatsApp = string.IsNullOrWhiteSpace(request.WhatsAppNumber) ? null : request.WhatsAppNumber.Trim();
        if (whatsApp is not null)
        {
            var digits = whatsApp.Count(char.IsAsciiDigit);
            if (whatsApp.Length > 30 || digits is < 10 or > 15)
            {
                throw new ArgumentException("WhatsApp inválido. Informe DDD e número.");
            }
        }

        tenant.BrandName = brandName;
        tenant.AccentColor = ColorHelper.NormalizeHexColor(request.AccentColor);
        tenant.WhatsAppNumber = whatsApp;
        tenant.DefaultMonthlyFee = request.DefaultMonthlyFee;
        tenant.TimeZoneId = timeZone.Id;
        tenant.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
        return ToDto(tenant);
    }

    /// <summary>
    /// Valida a imagem por completo antes de tocar no disco e grava em
    /// <c>{mediaRoot}/tenants/{slug}/logo.{ext}</c>.
    /// </summary>
    public async Task<TenantSettingsDto> SaveLogoAsync(
        string mediaRoot,
        byte[] content,
        string? contentType,
        CancellationToken ct = default)
    {
        if (!ImageSignatureHelper.TryValidateLogo(content, contentType, out var extension, out var error))
        {
            throw new ArgumentException(error);
        }

        var tenant = await RequireTenantAsync(ct);
        var slug = SlugHelper.ToSlug(tenant.Slug);
        var directory = Path.Combine(mediaRoot, "tenants", slug);
        Directory.CreateDirectory(directory);

        var fileName = $"logo{extension}";
        var target = Path.Combine(directory, fileName);
        var temp = Path.Combine(directory, $".logo-{Guid.NewGuid():N}.tmp");
        try
        {
            await File.WriteAllBytesAsync(temp, content, ct);
            File.Move(temp, target, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }

        foreach (var other in new[] { ".png", ".jpg", ".webp" }.Where(e => e != extension))
        {
            File.Delete(Path.Combine(directory, $"logo{other}"));
        }

        tenant.LogoUrl = $"/media/tenants/{slug}/{fileName}";
        tenant.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToDto(tenant);
    }

    private async Task<Tenant> RequireTenantAsync(CancellationToken ct)
    {
        var tenantId = _tenantContext.TenantId
            ?? throw new InvalidOperationException("Tenant não resolvido.");

        return await _db.Tenants.IgnoreQueryFilters()
                   .FirstOrDefaultAsync(t => t.Id == tenantId, ct)
               ?? throw new KeyNotFoundException("Tenant não encontrado.");
    }

    private static TenantSettingsDto ToDto(Tenant tenant) =>
        new(
            tenant.Name,
            tenant.Slug,
            tenant.EffectiveBrandName,
            tenant.AccentColor,
            tenant.LogoUrl,
            tenant.WhatsAppNumber,
            tenant.DefaultMonthlyFee,
            tenant.TimeZoneId,
            BrazilianTimeZones.Options);
}
