using System.Text.RegularExpressions;
using Forja.Application.Abstractions;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Services;

public class AuthService
{
    private readonly IApplicationDbContext _db;
    private readonly IPasswordHasher _passwordHasher;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ITenantContext _tenantContext;

    public AuthService(
        IApplicationDbContext db,
        IPasswordHasher passwordHasher,
        IJwtTokenService jwtTokenService,
        ITenantContext tenantContext)
    {
        _db = db;
        _passwordHasher = passwordHasher;
        _jwtTokenService = jwtTokenService;
        _tenantContext = tenantContext;
    }

    public async Task<AuthResponse> RegisterTenantAsync(RegisterTenantRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        if (await _db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email, ct))
        {
            throw new InvalidOperationException("Já existe um usuário com este e-mail.");
        }

        var slug = string.IsNullOrWhiteSpace(request.Slug)
            ? Slugify(request.TenantName)
            : Slugify(request.Slug);

        if (await _db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Slug == slug, ct))
        {
            slug = $"{slug}-{Guid.NewGuid().ToString("N")[..6]}";
        }

        var tenantName = request.TenantName.Trim();
        var tenant = new Tenant
        {
            Name = tenantName,
            Slug = slug,
            BrandName = tenantName,
            AccentColor = ColorHelper.NormalizeHexColor(request.PrimaryColor),
            TimeZoneId = TenantTimeHelper.DefaultTimeZoneId,
            IsActive = true
        };

        var user = new User
        {
            TenantId = tenant.Id,
            FullName = request.FullName.Trim(),
            Email = email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            Role = UserRole.Personal,
            IsActive = true
        };

        _db.Tenants.Add(tenant);
        _db.Users.Add(user);
        await _db.SaveChangesAsync(ct);

        var token = _jwtTokenService.GenerateToken(user, tenant);
        return ToAuthResponse(token, user, tenant);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _db.Users
            .IgnoreQueryFilters()
            .Include(u => u.Tenant)
            .FirstOrDefaultAsync(u => u.Email == email && u.IsActive, ct);

        if (user is null || !_passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new UnauthorizedAccessException("E-mail ou senha inválidos.");
        }

        if (!user.Tenant.IsActive)
        {
            throw new UnauthorizedAccessException("Tenant inativo.");
        }

        var token = _jwtTokenService.GenerateToken(user, user.Tenant);
        return ToAuthResponse(token, user, user.Tenant);
    }

    public async Task<MeResponse> GetMeAsync(CancellationToken ct = default)
    {
        if (_tenantContext.UserId is null)
        {
            throw new UnauthorizedAccessException();
        }

        var user = await _db.Users
            .IgnoreQueryFilters()
            .Include(u => u.Tenant)
            .Include(u => u.Student)
            .FirstOrDefaultAsync(u => u.Id == _tenantContext.UserId, ct)
            ?? throw new UnauthorizedAccessException();

        StudentDto? studentDto = null;
        if (user.Student is not null)
        {
            studentDto = StudentMapper.ToDto(user.Student, hasPortalAccess: true);
        }

        return new MeResponse(
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            user.TenantId,
            user.Tenant.Name,
            user.Tenant.Slug,
            user.Tenant.EffectiveBrandName,
            user.Tenant.AccentColor,
            user.Tenant.AccentColor,
            user.Tenant.LogoUrl,
            user.Tenant.WhatsAppNumber,
            user.StudentId,
            studentDto);
    }

    private static AuthResponse ToAuthResponse(string token, User user, Tenant tenant) =>
        new(
            token,
            user.Id,
            user.FullName,
            user.Email,
            user.Role.ToString(),
            tenant.Id,
            tenant.Name,
            tenant.Slug,
            tenant.EffectiveBrandName,
            tenant.AccentColor,
            tenant.AccentColor,
            tenant.LogoUrl,
            tenant.WhatsAppNumber,
            user.StudentId);

    private static string Slugify(string value)
    {
        var normalized = value.Trim().ToLowerInvariant();
        normalized = Regex.Replace(normalized, @"[^a-z0-9\s-]", "");
        normalized = Regex.Replace(normalized, @"\s+", "-");
        normalized = Regex.Replace(normalized, @"-+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(normalized) ? "tenant" : normalized;
    }
}
