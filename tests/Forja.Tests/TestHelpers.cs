using Forja.Application.Abstractions;
using Forja.Application.Services;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Forja.Infrastructure.Auth;
using Forja.Infrastructure.Persistence;
using Forja.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Forja.Tests;

public static class TestHelpers
{
    public static (ApplicationDbContext Db, TenantContext TenantContext, PasswordHasher Hasher) CreateDb(string? name = null)
    {
        var tenantContext = new TenantContext();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(name ?? Guid.NewGuid().ToString())
            .Options;
        var db = new ApplicationDbContext(options, tenantContext);
        return (db, tenantContext, new PasswordHasher());
    }

    public static Tenant CreateTenant(string name = "Tenant A", string slug = "tenant-a") =>
        new()
        {
            Name = name,
            Slug = slug,
            BrandName = name,
            AccentColor = "#E85D04",
            TimeZoneId = "America/Sao_Paulo",
            IsActive = true
        };

    public static User CreatePersonal(Tenant tenant, PasswordHasher hasher, string email = "personal@test.com") =>
        new()
        {
            TenantId = tenant.Id,
            FullName = "Personal Test",
            Email = email,
            PasswordHash = hasher.Hash("Senha@123"),
            Role = UserRole.Personal,
            IsActive = true
        };

    public static Student CreateStudent(
        Tenant tenant,
        string name = "Aluno Teste",
        DateOnly? birthDate = null,
        decimal fee = 200m,
        int dueDay = 5,
        bool isActive = true) =>
        new()
        {
            TenantId = tenant.Id,
            FullName = name,
            Email = $"{name.Replace(" ", ".").ToLowerInvariant()}@test.com",
            WhatsApp = "11999999999",
            BirthDate = birthDate ?? new DateOnly(1990, 5, 15),
            Goal = "Hipertrofia",
            PlanName = "Mensal",
            MonthlyFee = fee,
            PaymentDueDay = dueDay,
            IsActive = isActive
        };

    public static (StudentService Students, PaymentService Payments, DashboardService Dashboard, AuthService Auth)
        CreateServices(ApplicationDbContext db, TenantContext tenantContext, PasswordHasher hasher)
    {
        var jwt = new JwtTokenService(Options.Create(new JwtSettings
        {
            Secret = "TestSecretKey_Forja_AtLeast_32_Characters_Long",
            Issuer = "Forja",
            Audience = "Forja",
            ExpirationHours = 1
        }));

        IApplicationDbContext appDb = db;
        var students = new StudentService(appDb, tenantContext, hasher);
        var payments = new PaymentService(appDb, tenantContext);
        var dashboard = new DashboardService(appDb, tenantContext, payments);
        var auth = new AuthService(appDb, hasher, jwt, tenantContext);
        return (students, payments, dashboard, auth);
    }
}
