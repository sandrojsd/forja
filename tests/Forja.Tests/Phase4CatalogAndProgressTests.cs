using System.Reflection;
using FluentAssertions;
using Forja.Api.Controllers;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Forja.Infrastructure.Persistence;
using Forja.Infrastructure.Seeding;
using Forja.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Forja.Tests;

public class Phase4CatalogAndProgressTests
{
    private static WorkoutService CreateWorkouts(ApplicationDbContext db, TenantContext tenantContext) =>
        new(db, tenantContext, new ExerciseService(db, tenantContext));

    private static WorkoutSetLog Log(Tenant tenant, Student student, Exercise exercise, decimal weight, int reps, int daysAgo) =>
        new()
        {
            TenantId = tenant.Id,
            StudentId = student.Id,
            ExerciseId = exercise.Id,
            WeightKg = weight,
            Reps = reps,
            PerformedAt = DateTime.UtcNow.AddDays(-daysAgo)
        };

    [Fact]
    public void Catalog_Includes_New_Dumbbell_Exercises()
    {
        var catalog = ExerciseCatalogSeeder.CreateGlobalCatalog();
        catalog.Should().HaveCount(33);
        catalog.Should().ContainSingle(e => e.Name == "Rosca direta com halteres" && e.MuscleGroup == "Bíceps");
        catalog.Should().ContainSingle(e => e.Name == "Supino reto com halteres" && e.MuscleGroup == "Peito");
        catalog.Select(e => SlugHelper.ToSlug(e.Name)).Should().OnlyHaveUniqueItems()
            .And.Contain(["rosca-direta-com-halteres", "supino-reto-com-halteres"])
            .And.NotContain(["rosca-de-punho", "elevacao-de-panturrilha-unilateral"]);
    }

    [Fact]
    public async Task Idempotent_Seed_Adds_Only_Missing_Exercises()
    {
        var (db, _, _) = TestHelpers.CreateDb();
        var initial = ExerciseCatalogSeeder.CreateGlobalCatalog()
            .Where(e => e.Name is not ("Rosca direta com halteres" or "Supino reto com halteres"))
            .ToList();
        db.Exercises.AddRange(initial);
        await db.SaveChangesAsync();
        var existingIds = initial.Select(e => e.Id).ToList();

        (await ExerciseCatalogSeeder.EnsureGlobalCatalogAsync(db)).Should().Be(2);
        (await ExerciseCatalogSeeder.EnsureGlobalCatalogAsync(db)).Should().Be(0);

        var after = await db.Exercises.IgnoreQueryFilters().Where(e => e.TenantId == null).ToListAsync();
        after.Should().HaveCount(initial.Count + 2);
        after.Select(e => e.Id).Should().Contain(existingIds);
        after.Select(e => e.Name).Should().OnlyHaveUniqueItems()
            .And.Contain(["Rosca direta com halteres", "Supino reto com halteres"]);
    }

    [Fact]
    public async Task Seed_On_Empty_Database_Creates_Full_Catalog_Once()
    {
        var (db, _, _) = TestHelpers.CreateDb();
        var total = ExerciseCatalogSeeder.CreateGlobalCatalog().Count;

        (await ExerciseCatalogSeeder.EnsureGlobalCatalogAsync(db)).Should().Be(total);
        (await ExerciseCatalogSeeder.EnsureGlobalCatalogAsync(db)).Should().Be(0);
        total.Should().Be(33);
    }

    [Fact]
    public async Task Seed_Removes_Retired_Exercises_When_Unreferenced()
    {
        var (db, _, _) = TestHelpers.CreateDb();
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        var wrist = new Exercise
        {
            TenantId = null,
            Name = "Rosca de punho",
            MuscleGroup = "Antebraços",
            BodySide = BodySide.Front
        };
        var calf = new Exercise
        {
            TenantId = null,
            Name = "Elevação de panturrilha unilateral",
            MuscleGroup = "Panturrilhas",
            BodySide = BodySide.Back
        };
        db.Exercises.AddRange(wrist, calf);
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        db.TenantExerciseOverrides.Add(new TenantExerciseOverride
        {
            TenantId = tenant.Id,
            ExerciseId = wrist.Id,
            VideoUrl = "/media/tenants/tenant-a/exercises/rosca-de-punho.mp4",
            VideoStatus = VideoStatus.Approved
        });
        await db.SaveChangesAsync();

        (await ExerciseCatalogSeeder.EnsureGlobalCatalogAsync(db)).Should().Be(0);

        var names = await db.Exercises.IgnoreQueryFilters()
            .Where(e => e.TenantId == null)
            .Select(e => e.Name)
            .ToListAsync();
        names.Should().HaveCount(33);
        names.Should().NotContain(["Rosca de punho", "Elevação de panturrilha unilateral"]);
        (await db.TenantExerciseOverrides.IgnoreQueryFilters().CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Seed_Keeps_Retired_Exercise_When_Referenced_By_Workout_Or_History()
    {
        var (db, _, _) = TestHelpers.CreateDb();
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        var wrist = new Exercise
        {
            TenantId = null,
            Name = "Rosca de punho",
            MuscleGroup = "Antebraços",
            BodySide = BodySide.Front
        };
        var calf = new Exercise
        {
            TenantId = null,
            Name = "Elevação de panturrilha unilateral",
            MuscleGroup = "Panturrilhas",
            BodySide = BodySide.Back
        };
        db.Exercises.AddRange(wrist, calf);

        var tenant = TestHelpers.CreateTenant();
        var student = TestHelpers.CreateStudent(tenant);
        var plan = new WorkoutPlan
        {
            TenantId = tenant.Id,
            StudentId = student.Id,
            Title = "Plano existente",
            IsActive = true
        };
        var day = new WorkoutDay
        {
            TenantId = tenant.Id,
            WorkoutPlanId = plan.Id,
            Name = "A",
            Order = 1
        };
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        db.WorkoutPlans.Add(plan);
        db.WorkoutDays.Add(day);
        db.WorkoutExercises.Add(new WorkoutExercise
        {
            TenantId = tenant.Id,
            WorkoutDayId = day.Id,
            ExerciseId = wrist.Id,
            Order = 1,
            Sets = 3,
            Reps = "12"
        });
        db.WorkoutSetLogs.Add(new WorkoutSetLog
        {
            TenantId = tenant.Id,
            StudentId = student.Id,
            ExerciseId = calf.Id,
            Reps = 12,
            WeightKg = 20m
        });
        await db.SaveChangesAsync();

        (await ExerciseCatalogSeeder.EnsureGlobalCatalogAsync(db)).Should().Be(0);

        var remaining = await db.Exercises.IgnoreQueryFilters()
            .Where(e => e.TenantId == null)
            .Select(e => e.Name)
            .ToListAsync();
        remaining.Should().Contain(["Rosca de punho", "Elevação de panturrilha unilateral"]);
        remaining.Should().HaveCount(35);
    }

    [Fact]
    public void Epley_Formula_Matches_Spec()
    {
        StrengthHelper.EstimateOneRepMax(100m, 10).Should().Be(133.33m);
        StrengthHelper.EstimateOneRepMax(60m, 30).Should().Be(120m);
        StrengthHelper.EstimateOneRepMax(0m, 10).Should().Be(0m);
    }

    [Fact]
    public async Task Student_Exercise_Progress_Endpoint_Returns_Only_Own_Sessions_And_Prs()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var student = TestHelpers.CreateStudent(tenant, "Ana");
        var other = TestHelpers.CreateStudent(tenant, "Bruno");
        var user = new User { TenantId = tenant.Id, StudentId = student.Id, Email = "ana@test.com", Role = UserRole.Student };
        var exercise = ExerciseCatalogSeeder.CreateGlobalCatalog().First(e => e.Name == "Rosca direta com halteres");
        db.Tenants.Add(tenant);
        db.Students.AddRange(student, other);
        db.Users.Add(user);
        db.Exercises.Add(exercise);
        db.WorkoutSetLogs.AddRange(
            Log(tenant, student, exercise, 22m, 10, daysAgo: 0),
            Log(tenant, student, exercise, 20m, 12, daysAgo: 3),
            Log(tenant, student, exercise, 25m, 5, daysAgo: 3),
            Log(tenant, other, exercise, 100m, 10, daysAgo: 0));
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, user.Id, "Student");
        var controller = new StudentPortalController(CreateWorkouts(db, tenantContext), tenantContext, db);

        var result = await controller.GetExerciseProgress(exercise.Id, CancellationToken.None);
        var progress = result.Result.Should().BeOfType<OkObjectResult>().Subject.Value
            .Should().BeOfType<ExerciseProgressDetailDto>().Subject;

        progress.Sessions.Should().HaveCount(2);
        progress.Sessions.Should().BeInAscendingOrder(s => s.Date);
        progress.Sessions[0].BestWeightKg.Should().Be(25m);
        progress.Sessions[0].TotalSets.Should().Be(2);
        progress.Sessions[0].TotalVolumeKg.Should().Be(20m * 12 + 25m * 5);
        progress.Sessions[0].Estimated1RmKg.Should().Be(29.17m);
        progress.Sessions[1].Estimated1RmKg.Should().Be(29.33m);
        progress.BestWeightKg.Should().Be(25m);
        progress.BestEstimated1RmKg.Should().Be(29.33m);
    }

    [Fact]
    public async Task Student_Exercise_Progress_Hides_Other_Tenant_Exercise()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("A", "tenant-a");
        var tenantB = TestHelpers.CreateTenant("B", "tenant-b");
        var studentA = TestHelpers.CreateStudent(tenantA, "Aluno A");
        var foreign = new Exercise { TenantId = tenantB.Id, Name = "Privado", MuscleGroup = "Peito" };
        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.Add(studentA);
        db.Exercises.Add(foreign);
        await db.SaveChangesAsync();

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), "Student");
        (await CreateWorkouts(db, tenantContext).GetExerciseProgressAsync(studentA.Id, foreign.Id)).Should().BeNull();
    }

    [Fact]
    public async Task Personal_Progress_Endpoint_Returns_Adherence_And_Rejects_Cross_Tenant()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("A", "tenant-a");
        var tenantB = TestHelpers.CreateTenant("B", "tenant-b");
        var studentA = TestHelpers.CreateStudent(tenantA, "Aluno A");
        var studentB = TestHelpers.CreateStudent(tenantB, "Aluno B");
        var catalog = ExerciseCatalogSeeder.CreateGlobalCatalog();
        var squat = catalog.First(e => e.Name == "Agachamento livre");
        var row = catalog.First(e => e.Name == "Remada curvada");
        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.AddRange(studentA, studentB);
        db.Exercises.AddRange(squat, row);
        db.WorkoutSetLogs.AddRange(
            Log(tenantA, studentA, squat, 60m, 10, daysAgo: 40),
            Log(tenantA, studentA, squat, 80m, 10, daysAgo: 15),
            Log(tenantA, studentA, squat, 75m, 10, daysAgo: 1),
            Log(tenantA, studentA, row, 100m, 10, daysAgo: 1),
            Log(tenantB, studentB, squat, 200m, 10, daysAgo: 1));
        await db.SaveChangesAsync();

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), "Personal");
        var controller = new StudentsController(
            new StudentService(db, tenantContext, hasher),
            CreateWorkouts(db, tenantContext));

        var ok = await controller.GetProgress(studentA.Id, CancellationToken.None);
        var summary = ok.Result.Should().BeOfType<OkObjectResult>().Subject.Value
            .Should().BeOfType<StudentProgressSummaryDto>().Subject;

        summary.StudentName.Should().Be("Aluno A");
        summary.SessionsLast7Days.Should().Be(1);
        summary.SessionsLast30Days.Should().Be(2);
        summary.TotalSets.Should().Be(4);
        summary.LastWorkoutAt.Should().NotBeNull();
        var top = summary.TopProgressedExercises[0];
        top.ExerciseId.Should().Be(squat.Id);
        top.LatestWeightKg.Should().Be(75m);
        top.BestWeightKg.Should().Be(80m);
        top.RecentSessions.Select(s => s.BestWeightKg).Should().Equal(60m, 80m, 75m);

        var cross = await controller.GetProgress(studentB.Id, CancellationToken.None);
        cross.Result.Should().BeOfType<NotFoundObjectResult>();
    }
}

public class Phase4TenantSettingsTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0];
    private static readonly byte[] Webp = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8];

    [Fact]
    public async Task Update_Settings_Validates_Accent_And_Timezone()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var other = TestHelpers.CreateTenant("Outro", "outro");
        db.Tenants.AddRange(tenant, other);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");

        var service = new TenantSettingsService(db, tenantContext);

        var updated = await service.UpdateSettingsAsync(new UpdateTenantSettingsRequest(
            "Studio Forja", "#e11d48", "11999999999", 280m, "America/Porto_Velho"));

        updated.BrandName.Should().Be("Studio Forja");
        updated.AccentColor.Should().Be("#E11D48");
        updated.WhatsAppNumber.Should().Be("11999999999");
        updated.DefaultMonthlyFee.Should().Be(280m);
        updated.TimeZoneId.Should().Be("America/Porto_Velho");
        updated.AvailableTimeZones.Select(z => z.Id).Should().Contain(
            ["America/Porto_Velho", "America/Sao_Paulo", "America/Manaus", "America/Fortaleza"]);
        other.AccentColor.Should().Be("#E85D04");

        var badColor = () => service.UpdateSettingsAsync(new UpdateTenantSettingsRequest(
            "X", "not-a-color", null, null, "America/Sao_Paulo"));
        await badColor.Should().ThrowAsync<ArgumentException>().WithMessage("*destaque*");

        var badTz = () => service.UpdateSettingsAsync(new UpdateTenantSettingsRequest(
            "X", "#E85D04", null, null, "Mars/Olympus"));
        await badTz.Should().ThrowAsync<ArgumentException>().WithMessage("*Fuso*");

        var badFee = () => service.UpdateSettingsAsync(new UpdateTenantSettingsRequest(
            "X", "#E85D04", null, -1m, "America/Sao_Paulo"));
        await badFee.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task Me_Exposes_Tenant_Branding()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        tenant.BrandName = "";
        tenant.WhatsAppNumber = "11988887777";
        tenant.LogoUrl = "/media/tenants/tenant-a/logo.png";
        var personal = TestHelpers.CreatePersonal(tenant, hasher);
        db.Tenants.Add(tenant);
        db.Users.Add(personal);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, personal.Id, "Personal");

        var me = await TestHelpers.CreateServices(db, tenantContext, hasher).Auth.GetMeAsync();
        me.BrandName.Should().Be(tenant.Name);
        me.AccentColor.Should().Be("#E85D04");
        me.LogoUrl.Should().Be("/media/tenants/tenant-a/logo.png");
        me.WhatsAppNumber.Should().Be("11988887777");
    }

    [Fact]
    public void Logo_Validation_Requires_Matching_Mime_And_Magic_Bytes()
    {
        ImageSignatureHelper.TryValidateLogo(Png, "image/png", out var png, out _).Should().BeTrue();
        png.Should().Be(".png");
        ImageSignatureHelper.TryValidateLogo(Jpeg, "image/jpeg", out var jpg, out _).Should().BeTrue();
        jpg.Should().Be(".jpg");
        ImageSignatureHelper.TryValidateLogo(Webp, "image/webp", out var webp, out _).Should().BeTrue();
        webp.Should().Be(".webp");

        ImageSignatureHelper.TryValidateLogo("<svg/>"u8, "image/png", out _, out _).Should().BeFalse();
        ImageSignatureHelper.TryValidateLogo(Png, "image/jpeg", out _, out _).Should().BeFalse();
        ImageSignatureHelper.TryValidateLogo(Png, "image/svg+xml", out _, out _).Should().BeFalse();
        ImageSignatureHelper.TryValidateLogo(Png, null, out _, out _).Should().BeFalse();

        var oversized = new byte[ImageSignatureHelper.MaxLogoBytes + 1];
        Png.CopyTo(oversized, 0);
        ImageSignatureHelper.TryValidateLogo(oversized, "image/png", out _, out var error).Should().BeFalse();
        error.Should().Contain("2 MB");
    }

    [Fact]
    public async Task Logo_Is_Validated_Before_Writing_To_Disk()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync();
        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var service = new TenantSettingsService(db, tenantContext);
        var root = Path.Combine(Path.GetTempPath(), $"forja-logo-{Guid.NewGuid():N}");

        try
        {
            var invalid = () => service.SaveLogoAsync(root, "not an image"u8.ToArray(), "image/png");
            await invalid.Should().ThrowAsync<ArgumentException>();
            Directory.Exists(root).Should().BeFalse();
            tenant.LogoUrl.Should().BeNull();

            (await service.SaveLogoAsync(root, Png, "image/png")).LogoUrl
                .Should().Be("/media/tenants/tenant-a/logo.png");
            (await service.SaveLogoAsync(root, Webp, "image/webp")).LogoUrl
                .Should().Be("/media/tenants/tenant-a/logo.webp");

            Directory.GetFiles(Path.Combine(root, "tenants", "tenant-a"))
                .Select(Path.GetFileName).Should().Equal("logo.webp");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }

    [Theory]
    [InlineData(nameof(TenantController.GetSettings))]
    [InlineData(nameof(TenantController.UpdateSettings))]
    [InlineData(nameof(TenantController.UploadLogo))]
    public void Settings_Endpoints_Require_Personal_Role(string action)
    {
        typeof(TenantController).GetMethod(action)!
            .GetCustomAttributes<AuthorizeAttribute>()
            .Should().ContainSingle(a => a.Roles == "Personal");
    }

    [Fact]
    public void Hex_Color_Helper_Normalizes()
    {
        ColorHelper.IsValidHexColor("#E85D04").Should().BeTrue();
        ColorHelper.IsValidHexColor("#fff").Should().BeTrue();
        ColorHelper.IsValidHexColor("red").Should().BeFalse();
        ColorHelper.NormalizeHexColor("#abc").Should().Be("#AABBCC");
        ColorHelper.NormalizeHexColor("bad").Should().Be(ColorHelper.DefaultAccent);
    }
}
