using Forja.Domain.Enums;

namespace Forja.Application.DTOs;

public record ExerciseDto(
    Guid Id,
    Guid? TenantId,
    bool IsGlobal,
    string Name,
    string MuscleGroup,
    string? SubMuscle,
    BodySide BodySide,
    string? Instructions,
    string? Tips,
    string? DefaultLoadHint,
    string? VideoUrl,
    VideoStatus VideoStatus,
    string? ThumbnailUrl,
    DateTime CreatedAt);

public record UpsertExerciseRequest(
    string Name,
    string MuscleGroup,
    string? SubMuscle,
    BodySide BodySide,
    string? Instructions,
    string? Tips,
    string? DefaultLoadHint,
    string? VideoUrl,
    VideoStatus? VideoStatus,
    string? ThumbnailUrl);

public record UpdateExerciseVideoRequest(
    string? VideoUrl,
    VideoStatus VideoStatus,
    string? ThumbnailUrl);
