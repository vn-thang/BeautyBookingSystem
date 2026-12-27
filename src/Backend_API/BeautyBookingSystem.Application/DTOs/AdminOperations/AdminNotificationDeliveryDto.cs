namespace BeautyBookingSystem.Application.DTOs.AdminOperations;

public sealed record AdminNotificationDeliveryDto(
    int Id,
    int UserId,
    string UserName,
    string Title,
    string Message,
    string Type,
    string PushStatus,
    int AttemptCount,
    string? LastError,
    DateTime CreatedAt,
    DateTime? LastAttemptAt,
    DateTime? SentAt);
