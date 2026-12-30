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

        await EnsureGlobalExerciseCatalogAsync(db, logger);

        // Explicit gate — never seed demo tenants/users in production unless SEED_DEMO_DATA=true.
        var shouldSeedDemo = config.GetValue("Seed:DemoData", false);
        if (!shouldSeedDemo)
        {
            logger.LogInformation("Seed de dados demo desabilitado (Seed:DemoData=false).");
            return;
        }

        const string tenantSlug = "laelia-trindade-personal";
        if (await db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Slug == tenantSlug))
        {
            logger.LogInformation("Seed já aplicado para tenant {Slug}.", tenantSlug);
            await EnsureDemoWorkoutAsync(db, tenantSlug, logger);
            return;
        }

        var personalEmail = config["Seed:PersonalEmail"] ?? "laelia@forja.app";
        var personalPassword = config["Seed:PersonalPassword"] ?? "Forja@123";
        var studentPassword = config["Seed:StudentPassword"] ?? "Aluno@123";

        var tenant = new Tenant
        {
            Name = "Laélia Trindade Personal",
            Slug = tenantSlug,
            BrandName = "Laélia Trindade Personal",
            AccentColor = "#E85D04",
            TimeZoneId = "America/Porto_Velho",
            WhatsAppNumber = "69999999999",
            DefaultMonthlyFee = 250m,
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

        var today = TenantTimeHelper.TodayInTimeZone(tenant.TimeZoneId);
        var students = new List<Student>
        {
            CreateStudent(tenant.Id, "Ana Souza", "ana.souza@email.com", "11987654321", RealisticBirthday(today, 0, 1995), "Emagrecimento", 250m, 5),
            CreateStudent(tenant.Id, "Bruno Lima", "bruno.lima@email.com", "11976543210", RealisticBirthday(today, 3, 1992), "Hipertrofia", 280m, 10),
            CreateStudent(tenant.Id, "Carla Mendes", "carla.mendes@email.com", "11965432109", RealisticBirthday(today, 10, 1988), "Condicionamento", 220m, 5),
            CreateStudent(tenant.Id, "Diego Alves", "diego.alves@email.com", "11954321098", RealisticBirthday(today, DayOffsetForDay(today, 22), 1990), "Força", 300m, 15),
            CreateStudent(tenant.Id, "Elena Costa", "elena.costa@email.com", "11943210987", RealisticBirthday(today.AddMonths(-1).AddDays(2), 0, 1987), "Reabilitação", 260m, 8),
            CreateStudent(tenant.Id, "Felipe Rocha", null, "11932109876", RealisticBirthday(today, -5, 2002), "Performance", 350m, 1, isActive: false)
        };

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

            if (student.FullName == "Ana Souza")
            {
                payment.PaidAt = DateTime.UtcNow.AddDays(-2);
                payment.PaymentMethod = PaymentMethod.Pix;
                payment.Status = PaymentStatus.Pago;
            }

            payments.Add(payment);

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

        await SeedSampleWorkoutAsync(db, tenant.Id, students[0].Id, logger);

        logger.LogInformation(
            "Seed concluído: tenant {Tenant} | personal {Email} | aluno demo {StudentEmail}",
            tenant.Name,
            personalEmail,
            students[0].Email);
    }

    private static async Task EnsureGlobalExerciseCatalogAsync(ApplicationDbContext db, ILogger logger)
    {
        var added = await ExerciseCatalogSeeder.EnsureGlobalCatalogAsync(db);
        if (added > 0)
        {
            logger.LogInformation("Catálogo global de exercícios atualizado: +{Count} itens.", added);
        }

        var remainingRetired = await db.Exercises.IgnoreQueryFilters()
            .Where(e => e.TenantId == null)
            .ToListAsync();
        var kept = remainingRetired.Count(e => RetiredCatalogExercises.IsRetiredGlobal(e.TenantId, e.Name));
        if (kept > 0)
        {
            logger.LogInformation(
                "Exercícios globais descontinuados mantidos por uso em treinos ou histórico: {Count}.",
                kept);
        }
    }

    private static async Task EnsureDemoWorkoutAsync(ApplicationDbContext db, string tenantSlug, ILogger logger)
    {
        var tenant = await db.Tenants.IgnoreQueryFilters().FirstAsync(t => t.Slug == tenantSlug);
        var ana = await db.Students.IgnoreQueryFilters()
            .FirstOrDefaultAsync(s => s.TenantId == tenant.Id && s.Email == "ana.souza@email.com");
        if (ana is null)
        {
            return;
        }

        var hasPlan = await db.WorkoutPlans.IgnoreQueryFilters()
            .AnyAsync(p => p.TenantId == tenant.Id && p.StudentId == ana.Id);
        if (hasPlan)
        {
            return;
        }

        await SeedSampleWorkoutAsync(db, tenant.Id, ana.Id, logger);
    }

    private static async Task SeedSampleWorkoutAsync(
        ApplicationDbContext db,
        Guid tenantId,
        Guid studentId,
        ILogger logger)
    {
        var catalog = await db.Exercises.IgnoreQueryFilters()
            .Where(e => e.TenantId == null)
            .ToListAsync();

        if (catalog.Count == 0)
        {
            logger.LogWarning("Catálogo de exercícios vazio; treino demo não criado.");
            return;
        }

        Exercise Pick(string name) =>
            catalog.FirstOrDefault(e => e.Name == name) ?? catalog[0];

        var plan = new WorkoutPlan
        {
            TenantId = tenantId,
            StudentId = studentId,
            Title = "Hipertrofia — Ana (ABC)",
            Description = "Treino ativo de demonstração com três divisões.",
            IsActive = true
        };

        var dayA = new WorkoutDay
        {
            TenantId = tenantId,
            WorkoutPlanId = plan.Id,
            Name = "Treino A — Peito e Tríceps",
            Order = 1,
            DayOfWeek = DayOfWeek.Monday
        };
        dayA.Exercises.Add(MakeWe(tenantId, dayA.Id, Pick("Supino reto com barra"), 1, 4, "8-10", "Barra com anilhas", 90));
        dayA.Exercises.Add(MakeWe(tenantId, dayA.Id, Pick("Supino inclinado com halteres"), 2, 3, "10-12", "Halteres moderados", 75));
        dayA.Exercises.Add(MakeWe(tenantId, dayA.Id, Pick("Crucifixo no banco"), 3, 3, "12-15", "Halter mais leve", 60));
        dayA.Exercises.Add(MakeWe(tenantId, dayA.Id, Pick("Tríceps pulley"), 4, 3, "12-15", "Corda na polia", 60));
        dayA.Exercises.Add(MakeWe(tenantId, dayA.Id, Pick("Mergulho no banco"), 5, 3, "10-12", "Peso corporal", 60));

        var dayB = new WorkoutDay
        {
            TenantId = tenantId,
            WorkoutPlanId = plan.Id,
            Name = "Treino B — Costas e Bíceps",
            Order = 2,
            DayOfWeek = DayOfWeek.Wednesday
        };
        dayB.Exercises.Add(MakeWe(tenantId, dayB.Id, Pick("Puxada frontal"), 1, 4, "8-10", "Carga moderada", 90));
        dayB.Exercises.Add(MakeWe(tenantId, dayB.Id, Pick("Remada curvada"), 2, 3, "8-10", "Barra ou halteres", 90));
        dayB.Exercises.Add(MakeWe(tenantId, dayB.Id, Pick("Remada cavalinho"), 3, 3, "10-12", "Máquina", 75));
        dayB.Exercises.Add(MakeWe(tenantId, dayB.Id, Pick("Rosca direta com barra"), 4, 3, "10-12", "Barra W", 60));
        dayB.Exercises.Add(MakeWe(tenantId, dayB.Id, Pick("Rosca martelo"), 5, 3, "12-15", "Halteres", 60));

        var dayC = new WorkoutDay
        {
            TenantId = tenantId,
            WorkoutPlanId = plan.Id,
            Name = "Treino C — Pernas e Ombros",
            Order = 3,
            DayOfWeek = DayOfWeek.Friday
        };
        dayC.Exercises.Add(MakeWe(tenantId, dayC.Id, Pick("Agachamento livre"), 1, 4, "8-10", "Barra", 120));
        dayC.Exercises.Add(MakeWe(tenantId, dayC.Id, Pick("Leg press 45°"), 2, 3, "10-12", "Máquina", 90));
        dayC.Exercises.Add(MakeWe(tenantId, dayC.Id, Pick("Mesa flexora"), 3, 3, "12-15", "Máquina", 60));
        dayC.Exercises.Add(MakeWe(tenantId, dayC.Id, Pick("Elevação de panturrilha em pé"), 4, 4, "12-15", "Máquina", 45));
        dayC.Exercises.Add(MakeWe(tenantId, dayC.Id, Pick("Desenvolvimento com halteres"), 5, 3, "10-12", "Halteres", 75));
        dayC.Exercises.Add(MakeWe(tenantId, dayC.Id, Pick("Elevação lateral"), 6, 3, "12-15", "Halter mais leve", 45));

        plan.Days.Add(dayA);
        plan.Days.Add(dayB);
        plan.Days.Add(dayC);

        db.WorkoutPlans.Add(plan);
        await db.SaveChangesAsync();
        logger.LogInformation("Treino demo ativo criado para o aluno {StudentId}.", studentId);
    }

    private static WorkoutExercise MakeWe(
        Guid tenantId,
        Guid dayId,
        Exercise exercise,
        int order,
        int sets,
        string reps,
        string loadHint,
        int rest) =>
        new()
        {
            TenantId = tenantId,
            WorkoutDayId = dayId,
            ExerciseId = exercise.Id,
            Order = order,
            Sets = sets,
            Reps = reps,
            LoadHint = loadHint,
            RestSeconds = rest
        };

    /// <summary>
    /// Mantém mês/dia (aniversário relativo a <paramref name="anchor"/> + offset),
    /// mas com ano de nascimento realista (1987–2002).
    /// </summary>
    public static DateOnly RealisticBirthday(DateOnly anchor, int dayOffset, int birthYear)
    {
        var year = Math.Clamp(birthYear, 1987, 2002);
        var target = anchor.AddDays(dayOffset);
        var day = Math.Min(target.Day, DateTime.DaysInMonth(year, target.Month));
        return new DateOnly(year, target.Month, day);
    }

    private static int DayOffsetForDay(DateOnly today, int desiredDay)
    {
        var day = Math.Min(desiredDay, DateTime.DaysInMonth(today.Year, today.Month));
        return day - today.Day;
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
