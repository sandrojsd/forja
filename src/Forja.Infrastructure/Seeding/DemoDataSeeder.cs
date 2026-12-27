using Forja.Application.Abstractions;
using Forja.Application.Common;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Forja.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Forja.Infrastructure.Seeding;

public static class DemoDataSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IHostEnvironment env, IConfiguration config)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DemoDataSeeder");

        await db.Database.MigrateAsync();

        var shouldSeed = env.IsDevelopment() || config.GetValue("Seed:Enabled", false);
        if (!shouldSeed)
        {
            return;
        }

        const string tenantSlug = "laelia-trindade-personal";
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Slug == tenantSlug))
        {
            logger.LogInformation("Seed já aplicado para tenant {Slug}.", tenantSlug);
            return;
        }

        var personalEmail = config["Seed:PersonalEmail"] ?? "laelia@forja.app";
        var personalPassword = config["Seed:PersonalPassword"] ?? "Forja@123";
        var studentPassword = config["Seed:StudentPassword"] ?? "Aluno@123";

        var tenant = new Tenant
        {
            Name = "Laélia Trindade Personal",
            Slug = tenantSlug,
            PrimaryColor = "#E85D04",
            IsActive = true
        };

        var personal = new User
        {
            TenantId = tenant.Id,
            FullName = "Laélia Trindade",
            Email = personalEmail.ToLowerInvariant(),
            PasswordHash = hasher.Hash(personalPassword),
            Role = UserRole.Personal,
            IsActive = true
        };

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var students = new List<Student>
        {
            CreateStudent(tenant.Id, "Ana Souza", "ana.souza@email.com", "11987654321", today, "Emagrecimento", 250m, 5),
            CreateStudent(tenant.Id, "Bruno Lima", "bruno.lima@email.com", "11976543210", today.AddDays(3), "Hipertrofia", 280m, 10),
            CreateStudent(tenant.Id, "Carla Mendes", "carla.mendes@email.com", "11965432109", today.AddDays(10), "Condicionamento", 220m, 5),
            CreateStudent(tenant.Id, "Diego Alves", "diego.alves@email.com", "11954321098", new DateOnly(today.Year, today.Month, Math.Min(20, DateTime.DaysInMonth(today.Year, today.Month))), "Força", 300m, 15),
            CreateStudent(tenant.Id, "Elena Costa", "elena.costa@email.com", "11943210987", today.AddMonths(-1).AddDays(2), "Reabilitação", 260m, 8),
            CreateStudent(tenant.Id, "Felipe Rocha", null, "11932109876", today.AddDays(-5), "Performance", 350m, 1, isActive: false)
        };

        // Ensure birthdays fall correctly around today for demo widgets
        students[0].BirthDate = today;
        students[1].BirthDate = today.AddDays(3);
        students[2].BirthDate = today.AddDays(10);
        var dayInMonth = Math.Min(22, DateTime.DaysInMonth(today.Year, today.Month));
        students[3].BirthDate = new DateOnly(1990, today.Month, dayInMonth);

        var studentUser = new User
        {
            TenantId = tenant.Id,
            StudentId = students[0].Id,
            FullName = students[0].FullName,
            Email = students[0].Email!,
            PasswordHash = hasher.Hash(studentPassword),
            Role = UserRole.Student,
            IsActive = true
        };

        var year = today.Year;
        var month = today.Month;
        var payments = new List<Payment>();

        foreach (var student in students.Where(s => s.IsActive))
        {
            var dueDay = Math.Min(student.PaymentDueDay, DateTime.DaysInMonth(year, month));
            var dueDate = new DateOnly(year, month, dueDay);
            var status = PaymentStatusCalculator.Resolve(PaymentStatus.Pendente, dueDate, today, null);

            var payment = new Payment
            {
                TenantId = tenant.Id,
                StudentId = student.Id,
                CompetenceYear = year,
                CompetenceMonth = month,
                Amount = student.MonthlyFee,
                DueDate = dueDate,
                Status = status
            };

            // Mark first student as paid for demo KPIs
            if (student.FullName == "Ana Souza")
            {
                payment.PaidAt = DateTime.UtcNow.AddDays(-2);
                payment.PaymentMethod = PaymentMethod.Pix;
                payment.Status = PaymentStatus.Pago;
            }

            payments.Add(payment);

            // Previous month overdue sample for Diego
            if (student.FullName == "Diego Alves")
            {
                var prev = today.AddMonths(-1);
                var prevDue = new DateOnly(prev.Year, prev.Month, Math.Min(student.PaymentDueDay, DateTime.DaysInMonth(prev.Year, prev.Month)));
                payments.Add(new Payment
                {
                    TenantId = tenant.Id,
                    StudentId = student.Id,
                    CompetenceYear = prev.Year,
                    CompetenceMonth = prev.Month,
                    Amount = student.MonthlyFee,
                    DueDate = prevDue,
                    Status = PaymentStatus.Atrasado
                });
            }
        }

        db.Tenants.Add(tenant);
        db.Users.Add(personal);
        db.Students.AddRange(students);
        db.Users.Add(studentUser);
        db.Payments.AddRange(payments);
        await db.SaveChangesAsync();

        logger.LogInformation(
            "Seed concluído: tenant {Tenant} | personal {Email} | aluno demo {StudentEmail}",
            tenant.Name,
            personalEmail,
            students[0].Email);
    }

    private static Student CreateStudent(
        Guid tenantId,
        string name,
        string? email,
        string phone,
        DateOnly birthDate,
        string goal,
        decimal fee,
        int dueDay,
        bool isActive = true) =>
        new()
        {
            TenantId = tenantId,
            FullName = name,
            Email = email,
            WhatsApp = phone,
            BirthDate = birthDate,
            Goal = goal,
            HealthNotes = "Sem restrições informadas.",
            PlanName = "Mensal",
            MonthlyFee = fee,
            PaymentDueDay = dueDay,
            IsActive = isActive
        };
}
