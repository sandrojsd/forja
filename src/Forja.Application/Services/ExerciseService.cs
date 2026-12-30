using Forja.Application.Abstractions;
using Forja.Application.Common;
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
        VideoStatus? videoStatus = null,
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

        items = items
            .Where(e => !RetiredCatalogExercises.IsRetiredGlobal(e.TenantId, e.Name))
            .ToList();

        var overrides = await LoadOverridesAsync(items.Select(e => e.Id), ct);
        var dtos = items.Select(e => ToDto(e, overrides.GetValueOrDefault(e.Id))).ToList();

        if (videoStatus.HasValue)
        {
            dtos = dtos.Where(e => e.VideoStatus == videoStatus.Value).ToList();
        }

        return dtos;
    }

    public async Task<ExerciseDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var exercise = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (exercise is null)
        {
            return null;
        }

        var ov = await GetOverrideAsync(exercise.Id, ct);
        return ToDto(exercise, ov);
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
        return ToDto(exercise, null);
    }

    public async Task<ExerciseDto?> UpdateAsync(Guid id, UpsertExerciseRequest request, CancellationToken ct = default)
    {
        Validate(request);
        var tenantId = RequireTenantId();
        var exercise = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == id && e.TenantId == tenantId, ct);
        if (exercise is null)
        {
            // Global catalog rows must not be mutated in-place by a tenant.
            var global = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == id && e.TenantId == null, ct);
            if (global is not null)
            {
                throw new InvalidOperationException(
                    "Exercícios globais não podem ser editados in-place. Use a sobrescrita de vídeo do tenant.");
            }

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
        return ToDto(exercise, null);
    }

    public async Task<ExerciseDto?> UpdateVideoAsync(Guid id, UpdateExerciseVideoRequest request, CancellationToken ct = default)
    {
        var exercise = await GetVisibleAsync(id, ct);
        if (exercise is null)
        {
            return null;
        }

        if (exercise.TenantId is null)
        {
            var ov = await UpsertOverrideAsync(exercise.Id, request, ct);
            return ToDto(exercise, ov);
        }

        exercise.VideoUrl = TrimOrNull(request.VideoUrl);
        exercise.VideoStatus = request.VideoStatus;
        exercise.ThumbnailUrl = TrimOrNull(request.ThumbnailUrl);
        exercise.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ToDto(exercise, null);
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

    public async Task<Exercise?> GetVisibleAsync(Guid id, CancellationToken ct)
    {
        var tenantId = RequireTenantId();
        var exercise = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == id, ct);
        if (exercise is null)
        {
            return null;
        }

        if (exercise.TenantId is not null && exercise.TenantId != tenantId)
        {
            return null;
        }

        return exercise;
    }

    public async Task<IReadOnlyDictionary<Guid, TenantExerciseOverride>> LoadOverridesAsync(
        IEnumerable<Guid> exerciseIds,
        CancellationToken ct = default)
    {
        var ids = exerciseIds.Distinct().ToList();
        if (ids.Count == 0 || !_tenantContext.TenantId.HasValue)
        {
            return new Dictionary<Guid, TenantExerciseOverride>();
        }

        return await _db.TenantExerciseOverrides
            .Where(o => ids.Contains(o.ExerciseId))
            .ToDictionaryAsync(o => o.ExerciseId, ct);
    }

    private async Task<TenantExerciseOverride?> GetOverrideAsync(Guid exerciseId, CancellationToken ct)
    {
        if (!_tenantContext.TenantId.HasValue)
        {
            return null;
        }

        return await _db.TenantExerciseOverrides.FirstOrDefaultAsync(o => o.ExerciseId == exerciseId, ct);
    }

    private async Task<TenantExerciseOverride> UpsertOverrideAsync(
        Guid exerciseId,
        UpdateExerciseVideoRequest request,
        CancellationToken ct)
    {
        var tenantId = RequireTenantId();
        var ov = await _db.TenantExerciseOverrides.FirstOrDefaultAsync(o => o.ExerciseId == exerciseId, ct);
        if (ov is null)
        {
            ov = new TenantExerciseOverride
            {
                TenantId = tenantId,
                ExerciseId = exerciseId
            };
            _db.TenantExerciseOverrides.Add(ov);
        }

        ov.VideoUrl = TrimOrNull(request.VideoUrl);
        ov.VideoStatus = request.VideoStatus;
        ov.ThumbnailUrl = TrimOrNull(request.ThumbnailUrl);
        ov.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync(ct);
        return ov;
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

    public static ExerciseDto ToDto(Exercise e, TenantExerciseOverride? ov)
    {
        var videoUrl = ov?.VideoUrl ?? e.VideoUrl;
        var videoStatus = ov?.VideoStatus ?? e.VideoStatus;
        var thumbnailUrl = ov?.ThumbnailUrl ?? e.ThumbnailUrl;
        var tips = string.IsNullOrWhiteSpace(ov?.Notes) ? e.Tips : ov!.Notes;

        return new(
            e.Id,
            e.TenantId,
            e.TenantId is null,
            e.Name,
            e.MuscleGroup,
            e.SubMuscle,
            e.BodySide,
            e.Instructions,
            tips,
            e.DefaultLoadHint,
            videoUrl,
            videoStatus,
            thumbnailUrl,
            e.CreatedAt);
    }
}
