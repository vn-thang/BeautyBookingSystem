namespace BeautyBookingSystem.Application.DTOs.Notification;

public sealed record PushNotificationResult(
    bool Success,
    string? ProviderMessageId,
    string? Error);
