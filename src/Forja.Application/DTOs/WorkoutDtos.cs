using Forja.Domain.Enums;

namespace Forja.Application.DTOs;

public record WorkoutExerciseDto(
    Guid Id,
    Guid ExerciseId,
    string ExerciseName,
    string MuscleGroup,
    string? SubMuscle,
    BodySide BodySide,
    string? Instructions,
    string? Tips,
    string? VideoUrl,
    VideoStatus VideoStatus,
    string? ThumbnailUrl,
    int Order,
    int Sets,
    string Reps,
    string? LoadHint,
    int? RestSeconds,
    string? Notes);

public record WorkoutDayDto(
    Guid Id,
    string Name,
    int Order,
    DayOfWeek? DayOfWeek,
    IReadOnlyList<WorkoutExerciseDto> Exercises);

public record WorkoutPlanDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string Title,
    string? Description,
    bool IsActive,
    DateTime CreatedAt,
    IReadOnlyList<WorkoutDayDto> Days);

public record WorkoutPlanSummaryDto(
    Guid Id,
    Guid StudentId,
    string StudentName,
    string Title,
    string? Description,
    bool IsActive,
    DateTime CreatedAt,
    int DayCount,
    int ExerciseCount);

public record UpsertWorkoutExerciseRequest(
    Guid ExerciseId,
    int Order,
    int Sets,
    string Reps,
    string? LoadHint,
    int? RestSeconds,
    string? Notes);

public record UpsertWorkoutDayRequest(
    string Name,
    int Order,
    DayOfWeek? DayOfWeek,
    IReadOnlyList<UpsertWorkoutExerciseRequest> Exercises);

public record UpsertWorkoutPlanRequest(
    Guid StudentId,
    string Title,
    string? Description,
    bool IsActive,
    IReadOnlyList<UpsertWorkoutDayRequest> Days);

public record LogSetRequest(
    Guid ExerciseId,
    Guid? WorkoutExerciseId,
    int Reps,
    decimal WeightKg,
    SetDifficulty Difficulty);

public record WorkoutSetLogDto(
    Guid Id,
    Guid ExerciseId,
    string ExerciseName,
    string MuscleGroup,
    Guid? WorkoutExerciseId,
    int Reps,
    decimal WeightKg,
    SetDifficulty Difficulty,
    DateTime PerformedAt);

public record ExerciseProgressDto(
    Guid ExerciseId,
    string ExerciseName,
    string MuscleGroup,
    int TotalSets,
    decimal? LastWeightKg,
    decimal? MaxWeightKg,
    DateTime? LastPerformedAt);

public record WorkoutHistoryResponse(
    IReadOnlyList<WorkoutSetLogDto> Logs,
    IReadOnlyList<ExerciseProgressDto> Progress);
