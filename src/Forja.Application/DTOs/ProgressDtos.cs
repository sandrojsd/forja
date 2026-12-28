namespace Forja.Application.DTOs;

public record ExerciseSessionProgressDto(
    DateOnly Date,
    decimal BestWeightKg,
    decimal TotalVolumeKg,
    int TotalSets,
    decimal Estimated1RmKg);

public record ExerciseProgressDetailDto(
    Guid ExerciseId,
    string ExerciseName,
    string MuscleGroup,
    decimal? BestWeightKg,
    decimal? BestEstimated1RmKg,
    IReadOnlyList<ExerciseSessionProgressDto> Sessions);

public record TopProgressedExerciseDto(
    Guid ExerciseId,
    string ExerciseName,
    string MuscleGroup,
    decimal LatestWeightKg,
    decimal BestWeightKg,
    int TotalSets,
    IReadOnlyList<ExerciseSessionProgressDto> RecentSessions);

public record StudentProgressSummaryDto(
    Guid StudentId,
    string StudentName,
    int SessionsLast7Days,
    int SessionsLast30Days,
    DateTime? LastWorkoutAt,
    int TotalSets,
    IReadOnlyList<TopProgressedExerciseDto> TopProgressedExercises);
