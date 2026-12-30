using FluentAssertions;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Forja.Infrastructure.Seeding;
using Microsoft.EntityFrameworkCore;

namespace Forja.Tests;

public class ExerciseServiceTests
{
    [Fact]
    public async Task Global_And_Tenant_Exercises_Visible_Together()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var service = new ExerciseService(db, tenantContext);

        var custom = await service.CreateAsync(new UpsertExerciseRequest(
            "Elevação custom Laélia",
            "Ombros",
            "Deltoide lateral",
            BodySide.Front,
            "Instrução custom",
            "Dica",
            "Halter leve",
            null,
            VideoStatus.Pending,
            null));

        custom.IsGlobal.Should().BeFalse();
        custom.TenantId.Should().Be(tenant.Id);

        var list = await service.ListAsync(muscleGroup: "Ombros");
        list.Should().Contain(e => e.IsGlobal);
        list.Should().Contain(e => e.Id == custom.Id);
    }

    [Fact]
    public async Task Catalog_Covers_Major_Muscle_Groups()
    {
        var catalog = ExerciseCatalogSeeder.CreateGlobalCatalog();
        catalog.Should().HaveCount(33);
        catalog.Select(e => e.MuscleGroup).Distinct().Should().HaveCountGreaterThanOrEqualTo(10);
        catalog.Should().Contain(e => e.BodySide == BodySide.Front);
        catalog.Should().Contain(e => e.BodySide == BodySide.Back);
        catalog.Should().Contain(e => e.MuscleGroup == "Panturrilhas");
        catalog.Should().Contain(e => e.MuscleGroup == "Antebraços");
        catalog.Should().NotContain(e => e.Name == "Rosca de punho");
        catalog.Should().NotContain(e => e.Name == "Elevação de panturrilha unilateral");
        catalog.Should().OnlyContain(e => e.VideoStatus == VideoStatus.InReview);
    }

    [Fact]
    public async Task Retired_Global_Exercises_Are_Hidden_From_Catalog_List()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        db.Exercises.Add(new Exercise
        {
            TenantId = null,
            Name = "Rosca de punho",
            MuscleGroup = "Antebraços",
            SubMuscle = "Flexores",
            BodySide = BodySide.Front
        });
        db.Exercises.Add(new Exercise
        {
            TenantId = tenant.Id,
            Name = "Rosca de punho",
            MuscleGroup = "Antebraços",
            SubMuscle = "Flexores",
            BodySide = BodySide.Front
        });
        await db.SaveChangesAsync();

        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var list = await new ExerciseService(db, tenantContext).ListAsync();

        list.Should().NotContain(e => e.IsGlobal && e.Name == "Rosca de punho");
        list.Should().ContainSingle(e => !e.IsGlobal && e.Name == "Rosca de punho");
        list.Where(e => e.IsGlobal).Should().HaveCount(33);
    }

    [Fact]
    public async Task Global_Video_Updates_Are_Tenant_Scoped_Overrides()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenantA = TestHelpers.CreateTenant("Studio A", "studio-a");
        var tenantB = TestHelpers.CreateTenant("Studio B", "studio-b");
        db.Tenants.AddRange(tenantA, tenantB);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        await db.SaveChangesAsync();

        var global = await db.Exercises.FirstAsync(e => e.Name == "Agachamento livre");

        tenantContext.Set(tenantA.Id, Guid.NewGuid(), "Personal");
        var serviceA = new ExerciseService(db, tenantContext);
        await serviceA.UpdateVideoAsync(
            global.Id,
            new UpdateExerciseVideoRequest("/media/tenants/studio-a/exercises/agachamento-livre.mp4", VideoStatus.Approved, null));

        var forA = await serviceA.GetAsync(global.Id);
        forA!.VideoUrl.Should().Be("/media/tenants/studio-a/exercises/agachamento-livre.mp4");
        forA.VideoStatus.Should().Be(VideoStatus.Approved);

        // Raw global row must stay untouched.
        var raw = await db.Exercises.IgnoreQueryFilters().FirstAsync(e => e.Id == global.Id);
        raw.VideoUrl.Should().BeNull();
        raw.VideoStatus.Should().Be(VideoStatus.InReview);

        tenantContext.Set(tenantB.Id, Guid.NewGuid(), "Personal");
        var serviceB = new ExerciseService(db, tenantContext);
        var forB = await serviceB.GetAsync(global.Id);
        forB!.VideoUrl.Should().BeNull();
        forB.VideoStatus.Should().Be(VideoStatus.InReview);

        var overrides = await db.TenantExerciseOverrides.IgnoreQueryFilters().ToListAsync();
        overrides.Should().ContainSingle(o => o.TenantId == tenantA.Id && o.ExerciseId == global.Id);
        overrides.Should().NotContain(o => o.TenantId == tenantB.Id);
    }

    [Fact]
    public async Task Updating_Global_Exercise_Fields_In_Place_Is_Rejected()
    {
        var (db, tenantContext, _) = TestHelpers.CreateDb();
        var tenant = TestHelpers.CreateTenant();
        db.Tenants.Add(tenant);
        db.Exercises.AddRange(ExerciseCatalogSeeder.CreateGlobalCatalog());
        await db.SaveChangesAsync();

        var global = await db.Exercises.FirstAsync(e => e.TenantId == null);
        tenantContext.Set(tenant.Id, Guid.NewGuid(), "Personal");
        var service = new ExerciseService(db, tenantContext);

        var act = () => service.UpdateAsync(global.Id, new UpsertExerciseRequest(
            "Nome hackeado",
            global.MuscleGroup,
            global.SubMuscle,
            global.BodySide,
            "x",
            "y",
            "z",
            "/media/leaked.mp4",
            VideoStatus.Approved,
            null));

        await act.Should().ThrowAsync<InvalidOperationException>();
        var raw = await db.Exercises.FirstAsync(e => e.Id == global.Id);
        raw.Name.Should().NotBe("Nome hackeado");
        raw.VideoUrl.Should().BeNull();
    }
}
