namespace BeautyBookingSystem.Application.DTOs.AdminOperations;

public sealed record AdminAuditLogDto(
    int Id,
    string ActorName,
    string Action,
    string TargetType,
    string? TargetId,
    string Details,
    DateTime OccurredAt,
    bool Success,
    string? IpAddress);
