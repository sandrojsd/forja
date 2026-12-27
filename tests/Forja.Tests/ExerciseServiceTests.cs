using FluentAssertions;
using Forja.Application.DTOs;
using Forja.Application.Services;
using Forja.Domain.Enums;
using Forja.Infrastructure.Seeding;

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
        catalog.Should().HaveCountGreaterThanOrEqualTo(25);
        catalog.Select(e => e.MuscleGroup).Distinct().Should().HaveCountGreaterThanOrEqualTo(10);
        catalog.Should().Contain(e => e.BodySide == BodySide.Front);
        catalog.Should().Contain(e => e.BodySide == BodySide.Back);
        catalog.Should().OnlyContain(e => e.VideoStatus == VideoStatus.InReview);
    }
}
