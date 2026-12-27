namespace BeautyBookingSystem.Application.Interfaces;

public interface IAdminAuditService
{
    Task RecordAsync(
        string action,
        string targetType,
        string? targetId,
        string details,
        bool success,
        string? ipAddress);
}
