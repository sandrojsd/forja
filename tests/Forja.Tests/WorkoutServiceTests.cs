using FluentAssertions;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Forja.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Forja.Tests;

public class WorkoutServiceTests
{
    [Fact]
    public async Task Assign_Active_Plan_And_Log_Set()
    {
        var (db, tenantContext, hasher) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        tenant.TimeZoneId = "America/Porto_Velho";
        var student = TestHelpers.CreateStudent(tenant, "Ana Souza");
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var workouts = new WorkoutService(db, tenantContext);
        var exercise = await db.Exercises.FirstAsync(e => e.Name == "Supino reto com barra");

        var created = await workouts.CreatePlanAsync(new UpsertWorkoutPlanRequest(
            student.Id,
            "Treino A",
            "Peito e tríceps",
            true,
            [
                new UpsertWorkoutDayRequest(
                    "Treino A — Peito e Tríceps",
                    1,
                    DayOfWeek.Monday,
                    [
                        new UpsertWorkoutExerciseRequest(exercise.Id, 1, 3, "12-15", "Halteres", 60, null)
                    ])
            ]));

        created.IsActive.Should().BeTrue();
        created.Days.Should().HaveCount(1);
        created.Days[0].Exercises.Should().HaveCount(1);

        var active = await workouts.GetActivePlanForStudentAsync(student.Id);
        active.Should().NotBeNull();
        active!.Title.Should().Be("Treino A");

        var we = active.Days[0].Exercises[0];
        var log = await workouts.LogSetAsync(student.Id, new LogSetRequest(
            we.ExerciseId,
            we.Id,
            12,
            20m,
            SetDifficulty.Moderado));

        log.Reps.Should().Be(12);
        log.WeightKg.Should().Be(20m);

        var history = await workouts.GetHistoryAsync(student.Id);
        history.Logs.Should().HaveCount(1);
        history.Progress.Should().ContainSingle(p => p.ExerciseId == exercise.Id && p.MaxWeightKg == 20m);
    }

    [Fact]
    public async Task Workout_Plans_Are_Isolated_By_Tenant()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("Tenant A", "tenant-a");
        var tenantB = TestHelpers.CreateTenant("Tenant B", "tenant-b");
        var studentA = TestHelpers.CreateStudent(tenantA, "Aluno A");
        var studentB = TestHelpers.CreateStudent(tenantB, "Aluno B");
        var exercise = ExerciseCatalogSeeder.CreateGlobalCatalog().First();

        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.AddRange(studentA, studentB);
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), "Personal");
        var workoutsA = new WorkoutService(db, tenantContext);
        await workoutsA.CreatePlanAsync(new UpsertWorkoutPlanRequest(
            studentA.Id,
            "Plano A",
            null,
            true,
            [
                new UpsertWorkoutDayRequest("Dia 1", 1, null,
                [
                    new UpsertWorkoutExerciseRequest(exercise.Id, 1, 3, "10", null, null, null)
                ])
            ]));

        tenantContext.Set(tenantB.Id, Guid.NewGuid(), "Personal");
        var workoutsB = new WorkoutService(db, tenantContext);
        await workoutsB.CreatePlanAsync(new UpsertWorkoutPlanRequest(
            studentB.Id,
            "Plano B",
            null,
            true,
            [
                new UpsertWorkoutDayRequest("Dia 1", 1, null,
                [
                    new UpsertWorkoutExerciseRequest(exercise.Id, 1, 3, "10", null, null, null)
                ])
            ]));

        var listB = await workoutsB.ListPlansAsync();
        listB.Should().HaveCount(1);
        listB[0].Title.Should().Be("Plano B");

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), "Personal");
        var listA = await workoutsA.ListPlansAsync();
        listA.Should().HaveCount(1);
        listA[0].Title.Should().Be("Plano A");
    }

    [Fact]
    public async Task Set_Logs_Are_Isolated_By_Tenant()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("Tenant A", "tenant-a");
        var tenantB = TestHelpers.CreateTenant("Tenant B", "tenant-b");
        var studentA = TestHelpers.CreateStudent(tenantA, "Aluno A");
        var studentB = TestHelpers.CreateStudent(tenantB, "Aluno B");
        var exercise = ExerciseCatalogSeeder.CreateGlobalCatalog().First();

        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.AddRange(studentA, studentB);
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), "Student");
        var workoutsA = new WorkoutService(db, tenantContext);
        await workoutsA.LogSetAsync(studentA.Id, new LogSetRequest(exercise.Id, null, 10, 15m, SetDifficulty.Facil));

        tenantContext.Set(tenantB.Id, Guid.NewGuid(), "Student");
        var workoutsB = new WorkoutService(db, tenantContext);
        await workoutsB.LogSetAsync(studentB.Id, new LogSetRequest(exercise.Id, null, 8, 40m, SetDifficulty.Dificil));

        var historyB = await workoutsB.GetHistoryAsync(studentB.Id);
        historyB.Logs.Should().HaveCount(1);
        historyB.Logs[0].WeightKg.Should().Be(40m);

        var leaked = await db.WorkoutSetLogs.CountAsync();
        leaked.Should().Be(1); // filter hides tenant A

        var all = await db.WorkoutSetLogs.IgnoreQueryFilters().CountAsync();
        all.Should().Be(2);
    }

    [Fact]
    public async Task Creating_Active_Plan_Deactivates_Previous()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var student = TestHelpers.CreateStudent(tenant);
        var exercise = ExerciseCatalogSeeder.CreateGlobalCatalog().First();
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var workouts = new WorkoutService(db, tenantContext);
        var day = new UpsertWorkoutDayRequest("Dia", 1, null,
        [
            new UpsertWorkoutExerciseRequest(exercise.Id, 1, 3, "10", null, null, null)
        ]);

        var first = await workouts.CreatePlanAsync(new UpsertWorkoutPlanRequest(student.Id, "V1", null, true, [day]));
        var second = await workouts.CreatePlanAsync(new UpsertWorkoutPlanRequest(student.Id, "V2", null, true, [day]));

        var reloadedFirst = await workouts.GetPlanAsync(first.Id);
        reloadedFirst!.IsActive.Should().BeFalse();
        second.IsActive.Should().BeTrue();
    }
}
