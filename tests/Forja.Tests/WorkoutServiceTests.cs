using FluentAssertions;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Enums;
using Forja.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Forja.Tests;

public class WorkoutServiceTests
{
    private static WorkoutService CreateWorkouts(
        Forja.Infrastructure.Persistence.ApplicationDbContext db,
        Forja.Infrastructure.Tenancy.TenantContext tenantContext) =>
        new(db, tenantContext, new ExerciseService(db, tenantContext));

    [Fact]
    public async Task Assign_Active_Plan_And_Log_Set()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        tenant.TimeZoneId = "America/Porto_Velho";
        var student = TestHelpers.CreateStudent(tenant, "Ana Souza");
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var workouts = CreateWorkouts(db, tenantContext);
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
    public async Task Editing_Existing_Plan_Adds_Removes_And_Reorders_Items()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var student = TestHelpers.CreateStudent(tenant);
        db.Tenants.Add(tenant);
        db.Students.Add(student);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var workouts = CreateWorkouts(db, tenantContext);
        var squat = await db.Exercises.FirstAsync(e => e.Name == "Agachamento livre");
        var bench = await db.Exercises.FirstAsync(e => e.Name == "Supino reto com barra");
        var row = await db.Exercises.FirstAsync(e => e.Name == "Remada curvada");

        var created = await workouts.CreatePlanAsync(new UpsertWorkoutPlanRequest(
            student.Id,
            "ABC v1",
            null,
            true,
            [
                new UpsertWorkoutDayRequest("Dia A", 1, DayOfWeek.Monday,
                [
                    new UpsertWorkoutExerciseRequest(squat.Id, 1, 3, "10", null, 90, null),
                    new UpsertWorkoutExerciseRequest(bench.Id, 2, 3, "12", null, 60, null)
                ]),
                new UpsertWorkoutDayRequest("Dia B", 2, DayOfWeek.Wednesday,
                [
                    new UpsertWorkoutExerciseRequest(row.Id, 1, 4, "8", null, 90, null)
                ])
            ]));

        created.Days.Should().HaveCount(2);
        created.Days[0].Exercises.Should().HaveCount(2);

        var updated = await workouts.UpdatePlanAsync(created.Id, new UpsertWorkoutPlanRequest(
            student.Id,
            "ABC v2",
            "Reordenado",
            true,
            [
                new UpsertWorkoutDayRequest("Dia A — Peito", 1, DayOfWeek.Monday,
                [
                    new UpsertWorkoutExerciseRequest(bench.Id, 1, 4, "8-10", "Barra", 90, "Removido agachamento")
                ]),
                new UpsertWorkoutDayRequest("Dia B — Costas", 2, DayOfWeek.Wednesday,
                [
                    new UpsertWorkoutExerciseRequest(row.Id, 1, 3, "10", null, 75, null),
                    new UpsertWorkoutExerciseRequest(squat.Id, 2, 3, "12", null, 90, null)
                ]),
                new UpsertWorkoutDayRequest("Dia C — Extra", 3, DayOfWeek.Friday,
                [
                    new UpsertWorkoutExerciseRequest(bench.Id, 1, 3, "15", null, 45, null)
                ])
            ]));

        updated.Should().NotBeNull();
        updated!.Title.Should().Be("ABC v2");
        updated.Days.Should().HaveCount(3);
        updated.Days[0].Exercises.Should().ContainSingle(e => e.ExerciseId == bench.Id && e.Order == 1);
        updated.Days[0].Exercises.Should().NotContain(e => e.ExerciseId == squat.Id);
        updated.Days[1].Exercises.Select(e => e.ExerciseId).Should().Equal(row.Id, squat.Id);
        updated.Days[2].Name.Should().Be("Dia C — Extra");

        var dayCount = await db.WorkoutDays.CountAsync(d => d.WorkoutPlanId == created.Id);
        dayCount.Should().Be(3);
        var exerciseCount = await db.WorkoutExercises.CountAsync(e => e.WorkoutDay.WorkoutPlanId == created.Id);
        exerciseCount.Should().Be(4);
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
        var workoutsA = CreateWorkouts(db, tenantContext);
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
        var workoutsB = CreateWorkouts(db, tenantContext);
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
    public async Task Cross_Tenant_Plan_Create_For_Foreign_Student_Is_Rejected()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("Tenant A", "tenant-a");
        var tenantB = TestHelpers.CreateTenant("Tenant B", "tenant-b");
        var studentB = TestHelpers.CreateStudent(tenantB, "Aluno B");
        var exercise = ExerciseCatalogSeeder.CreateGlobalCatalog().First();
        db.Tenants.AddRange(tenantA, tenantB);
        db.Students.Add(studentB);
        db.Exercises.Add(exercise);
        await db.SaveChangesAsync();

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), "Personal");
        var workouts = CreateWorkouts(db, tenantContext);

        var act = () => workouts.CreatePlanAsync(new UpsertWorkoutPlanRequest(
            studentB.Id,
            "Hack",
            null,
            true,
            [
                new UpsertWorkoutDayRequest("Dia", 1, null,
                [
                    new UpsertWorkoutExerciseRequest(exercise.Id, 1, 3, "10", null, null, null)
                ])
            ]));

        await act.Should().ThrowAsync<ArgumentException>().WithMessage("*Aluno não encontrado*");
    }

    [Fact]
    public async Task Cross_Student_Set_Log_On_Another_Workout_Is_Forbidden()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        var studentA = TestHelpers.CreateStudent(tenant, "Aluno A");
        var studentB = TestHelpers.CreateStudent(tenant, "Aluno B");
        db.Tenants.Add(tenant);
        db.Students.AddRange(studentA, studentB);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var workouts = CreateWorkouts(db, tenantContext);
        var exercise = await db.Exercises.FirstAsync();

        var planA = await workouts.CreatePlanAsync(new UpsertWorkoutPlanRequest(
            studentA.Id,
            "Plano A",
            null,
            true,
            [
                new UpsertWorkoutDayRequest("Dia", 1, null,
                [
                    new UpsertWorkoutExerciseRequest(exercise.Id, 1, 3, "10", null, null, null)
                ])
            ]));

        var workoutExerciseId = planA.Days[0].Exercises[0].Id;

        var act = () => workouts.LogSetAsync(
            studentB.Id,
            new LogSetRequest(exercise.Id, workoutExerciseId, 10, 20m, SetDifficulty.Moderado));

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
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
        var workoutsA = CreateWorkouts(db, tenantContext);
        await workoutsA.LogSetAsync(studentA.Id, new LogSetRequest(exercise.Id, null, 10, 15m, SetDifficulty.Facil));

        tenantContext.Set(tenantB.Id, Guid.NewGuid(), "Student");
        var workoutsB = CreateWorkouts(db, tenantContext);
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
        var workouts = CreateWorkouts(db, tenantContext);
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
