using Forja.Application.Abstractions;
using Forja.Application.Common;
using Forja.Application.DTOs;
using Forja.Domain.Entities;
using Forja.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Forja.Application.Services;

public class WorkoutService
{
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenantContext;
    private readonly ExerciseService _exercises;

    public WorkoutService(IApplicationDbContext db, ITenantContext tenantContext, ExerciseService exercises)
    {
        _db = db;
        _tenantContext = tenantContext;
        _exercises = exercises;
    }

    public async Task<IReadOnlyList<WorkoutPlanSummaryDto>> ListPlansAsync(
        Guid? studentId = null,
        CancellationToken ct = default)
    {
        if (studentId.HasValue)
        {
            await EnsureStudentAsync(studentId.Value, ct);
        }

        var query = _db.WorkoutPlans
            .Include(p => p.Student)
            .Include(p => p.Days)
            .ThenInclude(d => d.Exercises)
            .AsQueryable();

        if (studentId.HasValue)
        {
            query = query.Where(p => p.StudentId == studentId.Value);
        }

        var plans = await query
            .OrderByDescending(p => p.IsActive)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync(ct);

        return plans.Select(p => new WorkoutPlanSummaryDto(
            p.Id,
            p.StudentId,
            p.Student.FullName,
            p.Title,
            p.Description,
            p.IsActive,
            p.CreatedAt,
            p.Days.Count,
            p.Days.Sum(d => d.Exercises.Count))).ToList();
    }

    public async Task<WorkoutPlanDto?> GetPlanAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await LoadPlanAsync(id, ct);
        return plan is null ? null : await ToDtoAsync(plan, ct);
    }

    public async Task<WorkoutPlanDto?> GetActivePlanForStudentAsync(Guid studentId, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);

        var plan = await _db.WorkoutPlans
            .Include(p => p.Student)
            .Include(p => p.Days.OrderBy(d => d.Order))
            .ThenInclude(d => d.Exercises.OrderBy(e => e.Order))
            .ThenInclude(e => e.Exercise)
            .Where(p => p.StudentId == studentId && p.IsActive)
            .OrderByDescending(p => p.CreatedAt)
            .FirstOrDefaultAsync(ct);

        return plan is null ? null : await ToDtoAsync(plan, ct);
    }

    public async Task<WorkoutPlanDto> CreatePlanAsync(UpsertWorkoutPlanRequest request, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        await EnsureStudentAsync(request.StudentId, ct);
        await ValidatePlanAsync(request, ct);

        if (request.IsActive)
        {
            await DeactivateOtherPlansAsync(request.StudentId, exceptId: null, ct);
        }

        var plan = new WorkoutPlan
        {
            TenantId = tenantId,
            StudentId = request.StudentId,
            Title = request.Title.Trim(),
            Description = TrimOrNull(request.Description),
            IsActive = request.IsActive
        };

        ApplyDays(plan, request.Days, tenantId);
        _db.WorkoutPlans.Add(plan);
        await _db.SaveChangesAsync(ct);

        var loaded = await LoadPlanAsync(plan.Id, ct) ?? plan;
        return await ToDtoAsync(loaded, ct);
    }

    public async Task<WorkoutPlanDto?> UpdatePlanAsync(Guid id, UpsertWorkoutPlanRequest request, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        await EnsureStudentAsync(request.StudentId, ct);
        await ValidatePlanAsync(request, ct);

        var plan = await _db.WorkoutPlans
            .Include(p => p.Days)
            .ThenInclude(d => d.Exercises)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (plan is null)
        {
            return null;
        }

        if (request.IsActive)
        {
            await DeactivateOtherPlansAsync(request.StudentId, exceptId: plan.Id, ct);
        }

        // Replace children in two commits:
        // 1) Remove tracked children WITHOUT Clear() (Clear severs required FKs on Npgsql)
        // 2) Reset tracker, reload plan, apply new graph
        foreach (var day in plan.Days.ToList())
        {
            _db.WorkoutExercises.RemoveRange(day.Exercises.ToList());
            _db.WorkoutDays.Remove(day);
        }

        await _db.SaveChangesAsync(ct);

        var trackedContext = _db as DbContext;
        trackedContext?.ChangeTracker.Clear();

        plan = await _db.WorkoutPlans.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (plan is null)
        {
            return null;
        }

        plan.StudentId = request.StudentId;
        plan.Title = request.Title.Trim();
        plan.Description = TrimOrNull(request.Description);
        plan.IsActive = request.IsActive;
        plan.UpdatedAt = DateTime.UtcNow;

        ApplyDays(plan, request.Days, tenantId);

        // Navigating onto an already-tracked plan marks client-generated Guid children
        // as Modified; force Added so PostgreSQL/InMemory insert the replacements.
        if (trackedContext is not null)
        {
            foreach (var day in plan.Days)
            {
                trackedContext.Entry(day).State = EntityState.Added;
                foreach (var exercise in day.Exercises)
                {
                    trackedContext.Entry(exercise).State = EntityState.Added;
                }
            }
        }

        await _db.SaveChangesAsync(ct);

        var loaded = await LoadPlanAsync(plan.Id, ct);
        return loaded is null ? null : await ToDtoAsync(loaded, ct);
    }

    public async Task<bool> DeletePlanAsync(Guid id, CancellationToken ct = default)
    {
        var plan = await _db.WorkoutPlans
            .Include(p => p.Days)
            .ThenInclude(d => d.Exercises)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

        if (plan is null)
        {
            return false;
        }

        foreach (var day in plan.Days)
        {
            _db.WorkoutExercises.RemoveRange(day.Exercises);
        }

        _db.WorkoutDays.RemoveRange(plan.Days);
        _db.WorkoutPlans.Remove(plan);
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<WorkoutSetLogDto> LogSetAsync(Guid studentId, LogSetRequest request, CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        await EnsureStudentAsync(studentId, ct);

        var exercise = await _db.Exercises.FirstOrDefaultAsync(e => e.Id == request.ExerciseId, ct)
            ?? throw new ArgumentException("Exercício não encontrado.");

        if (request.Reps <= 0)
        {
            throw new ArgumentException("Repetições devem ser maiores que zero.");
        }

        if (request.WeightKg < 0)
        {
            throw new ArgumentException("Carga inválida.");
        }

        if (request.WorkoutExerciseId.HasValue)
        {
            var workoutExercise = await _db.WorkoutExercises
                .Include(e => e.WorkoutDay)
                .ThenInclude(d => d.WorkoutPlan)
                .FirstOrDefaultAsync(e => e.Id == request.WorkoutExerciseId.Value, ct);

            if (workoutExercise is null)
            {
                throw new ArgumentException("Exercício do treino não encontrado.");
            }

            if (workoutExercise.WorkoutDay.WorkoutPlan.StudentId != studentId)
            {
                throw new UnauthorizedAccessException("Não é permitido registrar série no treino de outro aluno.");
            }

            if (workoutExercise.ExerciseId != request.ExerciseId)
            {
                throw new ArgumentException("Exercício do treino não corresponde ao exercício informado.");
            }
        }

        var log = new WorkoutSetLog
        {
            TenantId = tenantId,
            StudentId = studentId,
            ExerciseId = request.ExerciseId,
            WorkoutExerciseId = request.WorkoutExerciseId,
            Reps = request.Reps,
            WeightKg = request.WeightKg,
            Difficulty = request.Difficulty,
            PerformedAt = DateTime.UtcNow
        };

        _db.WorkoutSetLogs.Add(log);
        await _db.SaveChangesAsync(ct);

        var ov = (await _exercises.LoadOverridesAsync([exercise.Id], ct)).GetValueOrDefault(exercise.Id);
        var dto = ExerciseService.ToDto(exercise, ov);

        return new WorkoutSetLogDto(
            log.Id,
            log.ExerciseId,
            dto.Name,
            dto.MuscleGroup,
            log.WorkoutExerciseId,
            log.Reps,
            log.WeightKg,
            log.Difficulty,
            log.PerformedAt);
    }

    public async Task<WorkoutHistoryResponse> GetHistoryAsync(Guid studentId, CancellationToken ct = default)
    {
        await EnsureStudentAsync(studentId, ct);

        var logs = await _db.WorkoutSetLogs
            .Include(l => l.Exercise)
            .Where(l => l.StudentId == studentId)
            .OrderByDescending(l => l.PerformedAt)
            .Take(200)
            .ToListAsync(ct);

        var overrides = await _exercises.LoadOverridesAsync(logs.Select(l => l.ExerciseId), ct);

        var logDtos = logs.Select(l =>
        {
            var dto = ExerciseService.ToDto(l.Exercise, overrides.GetValueOrDefault(l.ExerciseId));
            return new WorkoutSetLogDto(
                l.Id,
                l.ExerciseId,
                dto.Name,
                dto.MuscleGroup,
                l.WorkoutExerciseId,
                l.Reps,
                l.WeightKg,
                l.Difficulty,
                l.PerformedAt);
        }).ToList();

        var progress = logs
            .GroupBy(l => l.ExerciseId)
            .Select(g =>
            {
                var ordered = g.OrderByDescending(x => x.PerformedAt).ToList();
                var first = ordered.First();
                var dto = ExerciseService.ToDto(first.Exercise, overrides.GetValueOrDefault(g.Key));
                return new ExerciseProgressDto(
                    g.Key,
                    dto.Name,
                    dto.MuscleGroup,
                    g.Count(),
                    first.WeightKg,
                    g.Max(x => x.WeightKg),
                    first.PerformedAt);
            })
            .OrderBy(p => p.ExerciseName)
            .ToList();

        return new WorkoutHistoryResponse(logDtos, progress);
    }

    public async Task<ExerciseProgressDetailDto?> GetExerciseProgressAsync(
        Guid studentId,
        Guid exerciseId,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        await RequireTenantStudentAsync(tenantId, studentId, ct);

        var exercise = await _db.Exercises.FirstOrDefaultAsync(
            e => e.Id == exerciseId && (e.TenantId == null || e.TenantId == tenantId), ct);
        if (exercise is null)
        {
            return null;
        }

        var timeZoneId = await GetTenantTimeZoneAsync(tenantId, ct);

        var logs = await _db.WorkoutSetLogs
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId && l.StudentId == studentId && l.ExerciseId == exerciseId)
            .ToListAsync(ct);

        var sessions = BuildSessions(logs, timeZoneId);

        var ov = (await _exercises.LoadOverridesAsync([exercise.Id], ct)).GetValueOrDefault(exercise.Id);
        var dto = ExerciseService.ToDto(exercise, ov);

        decimal? bestWeightKg = sessions.Count == 0 ? null : sessions.Max(s => s.BestWeightKg);
        decimal? best1RmKg = sessions.Count == 0 ? null : sessions.Max(s => s.Estimated1RmKg);

        return new ExerciseProgressDetailDto(
            exercise.Id,
            dto.Name,
            dto.MuscleGroup,
            bestWeightKg,
            best1RmKg,
            sessions);
    }

    public async Task<StudentProgressSummaryDto> GetStudentProgressSummaryAsync(
        Guid studentId,
        CancellationToken ct = default)
    {
        var tenantId = RequireTenantId();
        var student = await RequireTenantStudentAsync(tenantId, studentId, ct);
        var timeZoneId = await GetTenantTimeZoneAsync(tenantId, ct);
        var today = TenantTimeHelper.TodayInTimeZone(timeZoneId);

        var logs = await _db.WorkoutSetLogs
            .AsNoTracking()
            .Include(l => l.Exercise)
            .Where(l => l.TenantId == tenantId && l.StudentId == studentId)
            .ToListAsync(ct);

        var sessionDates = logs
            .Select(l => DateOnly.FromDateTime(TenantTimeHelper.UtcNowToLocal(timeZoneId, l.PerformedAt)))
            .Distinct()
            .ToList();

        var sessionsLast7 = sessionDates.Count(d => d >= today.AddDays(-6) && d <= today);
        var sessionsLast30 = sessionDates.Count(d => d >= today.AddDays(-29) && d <= today);
        var lastWorkoutAt = logs.Count == 0 ? (DateTime?)null : logs.Max(l => l.PerformedAt);

        var overrides = await _exercises.LoadOverridesAsync(logs.Select(l => l.ExerciseId).Distinct(), ct);

        // Maior ganho de carga entre a primeira sessão e o recorde.
        var top = logs
            .GroupBy(l => l.ExerciseId)
            .Select(g =>
            {
                var sessions = BuildSessions(g, timeZoneId);
                var latest = sessions[^1];
                var best = sessions.Max(s => s.BestWeightKg);
                var dto = ExerciseService.ToDto(g.First().Exercise, overrides.GetValueOrDefault(g.Key));
                return new
                {
                    Dto = new TopProgressedExerciseDto(
                        g.Key,
                        dto.Name,
                        dto.MuscleGroup,
                        latest.BestWeightKg,
                        best,
                        g.Count(),
                        sessions.TakeLast(8).ToList()),
                    Gain = best - sessions[0].BestWeightKg,
                    LastDate = latest.Date
                };
            })
            .OrderByDescending(x => x.Gain)
            .ThenByDescending(x => x.LastDate)
            .ThenByDescending(x => x.Dto.TotalSets)
            .Take(8)
            .Select(x => x.Dto)
            .ToList();

        return new StudentProgressSummaryDto(
            student.Id,
            student.FullName,
            sessionsLast7,
            sessionsLast30,
            lastWorkoutAt,
            logs.Count,
            top);
    }

    private static List<ExerciseSessionProgressDto> BuildSessions(IEnumerable<WorkoutSetLog> logs, string timeZoneId) =>
        logs
            .GroupBy(l => DateOnly.FromDateTime(TenantTimeHelper.UtcNowToLocal(timeZoneId, l.PerformedAt)))
            .OrderBy(g => g.Key)
            .Select(g => new ExerciseSessionProgressDto(
                g.Key,
                g.Max(x => x.WeightKg),
                g.Sum(x => x.WeightKg * x.Reps),
                g.Count(),
                g.Max(x => StrengthHelper.EstimateOneRepMax(x.WeightKg, x.Reps))))
            .ToList();

    private async Task<Student> RequireTenantStudentAsync(Guid tenantId, Guid studentId, CancellationToken ct) =>
        await _db.Students.AsNoTracking().FirstOrDefaultAsync(s => s.Id == studentId && s.TenantId == tenantId, ct)
        ?? throw new ArgumentException("Aluno não encontrado.");

    private async Task<string> GetTenantTimeZoneAsync(Guid tenantId, CancellationToken ct) =>
        await _db.Tenants.IgnoreQueryFilters()
            .Where(t => t.Id == tenantId)
            .Select(t => t.TimeZoneId)
            .FirstOrDefaultAsync(ct)
        ?? TenantTimeHelper.DefaultTimeZoneId;

    private async Task<WorkoutPlan?> LoadPlanAsync(Guid id, CancellationToken ct) =>
        await _db.WorkoutPlans
            .Include(p => p.Student)
            .Include(p => p.Days.OrderBy(d => d.Order))
            .ThenInclude(d => d.Exercises.OrderBy(e => e.Order))
            .ThenInclude(e => e.Exercise)
            .FirstOrDefaultAsync(p => p.Id == id, ct);

    private static void ApplyDays(WorkoutPlan plan, IReadOnlyList<UpsertWorkoutDayRequest> days, Guid tenantId)
    {
        foreach (var dayReq in days.OrderBy(d => d.Order))
        {
            var day = new WorkoutDay
            {
                TenantId = tenantId,
                WorkoutPlanId = plan.Id,
                Name = dayReq.Name.Trim(),
                Order = dayReq.Order,
                DayOfWeek = dayReq.DayOfWeek
            };

            foreach (var exReq in dayReq.Exercises.OrderBy(e => e.Order))
            {
                day.Exercises.Add(new WorkoutExercise
                {
                    TenantId = tenantId,
                    WorkoutDayId = day.Id,
                    ExerciseId = exReq.ExerciseId,
                    Order = exReq.Order,
                    Sets = exReq.Sets,
                    Reps = exReq.Reps.Trim(),
                    LoadHint = TrimOrNull(exReq.LoadHint),
                    RestSeconds = exReq.RestSeconds,
                    Notes = TrimOrNull(exReq.Notes)
                });
            }

            plan.Days.Add(day);
        }
    }

    private async Task DeactivateOtherPlansAsync(Guid studentId, Guid? exceptId, CancellationToken ct)
    {
        var others = await _db.WorkoutPlans
            .Where(p => p.StudentId == studentId && p.IsActive && (!exceptId.HasValue || p.Id != exceptId.Value))
            .ToListAsync(ct);

        foreach (var other in others)
        {
            other.IsActive = false;
            other.UpdatedAt = DateTime.UtcNow;
        }
    }

    private async Task EnsureStudentAsync(Guid studentId, CancellationToken ct)
    {
        var exists = await _db.Students.AnyAsync(s => s.Id == studentId, ct);
        if (!exists)
        {
            throw new ArgumentException("Aluno não encontrado.");
        }
    }

    private async Task ValidatePlanAsync(UpsertWorkoutPlanRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new ArgumentException("Título do treino é obrigatório.");
        }

        if (request.Days.Count == 0)
        {
            throw new ArgumentException("Inclua ao menos um dia de treino.");
        }

        var exerciseIds = request.Days.SelectMany(d => d.Exercises).Select(e => e.ExerciseId).Distinct().ToList();
        var visibleCount = await _db.Exercises.CountAsync(e => exerciseIds.Contains(e.Id), ct);
        if (visibleCount != exerciseIds.Count)
        {
            throw new ArgumentException("Um ou mais exercícios não pertencem ao seu catálogo.");
        }

        foreach (var day in request.Days)
        {
            if (string.IsNullOrWhiteSpace(day.Name))
            {
                throw new ArgumentException("Nome do dia de treino é obrigatório.");
            }

            if (day.Exercises.Count == 0)
            {
                throw new ArgumentException($"O dia '{day.Name}' precisa de ao menos um exercício.");
            }

            foreach (var exercise in day.Exercises)
            {
                if (exercise.Sets <= 0)
                {
                    throw new ArgumentException("Séries devem ser maiores que zero.");
                }

                if (string.IsNullOrWhiteSpace(exercise.Reps))
                {
                    throw new ArgumentException("Repetições são obrigatórias.");
                }
            }
        }
    }

    private async Task<WorkoutPlanDto> ToDtoAsync(WorkoutPlan plan, CancellationToken ct)
    {
        var exerciseIds = plan.Days.SelectMany(d => d.Exercises).Select(e => e.ExerciseId);
        var overrides = await _exercises.LoadOverridesAsync(exerciseIds, ct);

        return new WorkoutPlanDto(
            plan.Id,
            plan.StudentId,
            plan.Student.FullName,
            plan.Title,
            plan.Description,
            plan.IsActive,
            plan.CreatedAt,
            plan.Days
                .OrderBy(d => d.Order)
                .Select(d => new WorkoutDayDto(
                    d.Id,
                    d.Name,
                    d.Order,
                    d.DayOfWeek,
                    d.Exercises
                        .OrderBy(e => e.Order)
                        .Select(e =>
                        {
                            var dto = ExerciseService.ToDto(e.Exercise, overrides.GetValueOrDefault(e.ExerciseId));
                            return new WorkoutExerciseDto(
                                e.Id,
                                e.ExerciseId,
                                dto.Name,
                                dto.MuscleGroup,
                                dto.SubMuscle,
                                dto.BodySide,
                                dto.Instructions,
                                dto.Tips,
                                dto.VideoUrl,
                                dto.VideoStatus,
                                dto.ThumbnailUrl,
                                e.Order,
                                e.Sets,
                                e.Reps,
                                e.LoadHint,
                                e.RestSeconds,
                                e.Notes);
                        })
                        .ToList()))
                .ToList());
    }

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Guid RequireTenantId() =>
        _tenantContext.TenantId ?? throw new InvalidOperationException("Tenant não resolvido.");
}
