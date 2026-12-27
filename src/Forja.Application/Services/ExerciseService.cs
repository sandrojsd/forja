using Forja.Application.Abstractions;
using Forja.Application.DTOs;
using Forja.Domain.Common;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Services;

public class ExerciseService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;

    public ExerciseService(IApplicationDbContext db, ITenantContext tenantContext)
    {
        _db = db;
        _tenantContext = tenantContext;
    }

    public async Task<IReadOnlyList<ExerciseDto>> ListAsync(
        string? muscleGroup = null,
        BodySide? bodySide = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var query = _db.Exercises.AsQueryable();

        if (!string.IsNullOrWhiteSpace(muscleGroup))
        {
            query = query.Where(e => e.MuscleGroup == muscleGroup);
        }

        if (bodySide.HasValue)
        {
            query = query.Where(e => e.BodySide == bodySide.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLowerInvariant();
            query = query.Where(e =>
                e.Name.ToLower().Contains(term)
                || (e.SubMuscle != null && e.SubMuscle.ToLower().Contains(term)));
        }

        var items = await query
            .OrderBy(e => e.MuscleGroup)
            .ThenBy(e => e.Name)
            .ToListAsync(ct);

        return items.Select(ToDto).ToList();
    }

    public async Task<ExerciseDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var exercise = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
        return exercise is null ? null : ToDto(exercise);
    }

    public async Task<ExerciseDto> CreateAsync(UpsertExerciseRequest request, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        Validate(request);

        var exercise = new Exercise
        {
            TenantId = tenantId,
            Name = request.Name.Trim(),
            MuscleGroup = request.MuscleGroup.Trim(),
            SubMuscle = TrimOrNull(request.SubMuscle),
            BodySide = request.BodySide,
            Instructions = TrimOrNull(request.Instructions),
            Tips = TrimOrNull(request.Tips),
            DefaultLoadHint = TrimOrNull(request.DefaultLoadHint),
            VideoUrl = TrimOrNull(request.VideoUrl),
            VideoStatus = request.VideoStatus ?? VideoStatus.Pending,
            ThumbnailUrl = TrimOrNull(request.ThumbnailUrl)
        };

        _db.Exercises.Add(exercise);
        await _db.SaveChangesAsync(ct);
        return ToDto(exercise);
    }

    public async Task<ExerciseDto?> UpdateAsync(Guid id, UpsertExerciseRequest request, CancellationToken ct = default)
    {
        Validate(request);
        var exercise = await GetOwnedAsync(id, ct);
        if (exercise is null)
        {
            return null;
        }

        exercise.Name = request.Name.Trim();
        exercise.MuscleGroup = request.MuscleGroup.Trim();
        exercise.SubMuscle = TrimOrNull(request.SubMuscle);
        exercise.BodySide = request.BodySide;
        exercise.Instructions = TrimOrNull(request.Instructions);
        exercise.Tips = TrimOrNull(request.Tips);
        exercise.DefaultLoadHint = TrimOrNull(request.DefaultLoadHint);
        exercise.VideoUrl = TrimOrNull(request.VideoUrl);
        exercise.ThumbnailUrl = TrimOrNull(request.ThumbnailUrl);
        if (request.VideoStatus.HasValue)
        {
            exercise.VideoStatus = request.VideoStatus.Value;
        }

        exercise.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToDto(exercise);
    }

    public async Task<ExerciseDto?> UpdateVideoAsync(Guid id, UpdateExerciseVideoRequest request, CancellationToken ct = default)
    {
        var exercise = await GetOwnedAsync(id, ct);
        if (exercise is null)
        {
            return null;
        }

        exercise.VideoUrl = TrimOrNull(request.VideoUrl);
        exercise.VideoStatus = request.VideoStatus;
        exercise.ThumbnailUrl = TrimOrNull(request.ThumbnailUrl);
        exercise.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToDto(exercise);
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var exercise = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, ct);
        if (exercise is null)
        {
            return false;
        }

        _db.Exercises.Remove(exercise);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    private async Task<Exercise?> GetOwnedAsync(Guid id, CancellationToken ct)
    {
        var tenantId = RequireTenantId();
        var exercise = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (exercise is null)
        {
            return null;
        }

        // Personal can edit custom tenant exercises; global catalog video metadata can also be updated.
        if (exercise.TenantId is not null && exercise.TenantId != tenantId)
        {
            return null;
        }

        return exercise;
    }

    private static void Validate(UpsertExerciseRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new ArgumentException("Nome do exercício é obrigatório.");
        }

        if (!MuscleGroups.All.Contains(request.MuscleGroup))
        {
            throw new ArgumentException("Grupo muscular inválido.");
        }
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Guid RequireTenantId() =>
        _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant não resolvido.");

    public static ExerciseDto ToDto(Exercise e) =>
        new(
            e.Id,
            e.TenantId,
            e.TenantId is null,
            e.Name,
            e.MuscleGroup,
            e.SubMuscle,
            e.BodySide,
            e.Instructions,
            e.Tips,
            e.DefaultLoadHint,
            e.VideoUrl,
            e.VideoStatus,
            e.ThumbnailUrl,
            e.CreatedAt);
}
