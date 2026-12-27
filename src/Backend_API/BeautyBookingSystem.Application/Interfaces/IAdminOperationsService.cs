using BeautyBookingSystem.Application.DTOs.AdminOperations;
using BeautyBookingSystem.Application.DTOs.Common;

namespace BeautyBookingSystem.Application.Interfaces;

public interface IAdminOperationsService
{
    Task<PagedResponse<AdminPaymentReconciliationDto>> GetPaymentsAsync(
        int pageIndex, int pageSize, string? searchTerm, string? status,
        DateTime? fromDate, DateTime? toDate);

    Task<PagedResponse<AdminMonthlyBillingDto>> GetMonthlyBillingAsync(
        int pageIndex, int pageSize, string? searchTerm, string? status);

    Task<PagedResponse<AdminNotificationDeliveryDto>> GetNotificationDeliveriesAsync(
        int pageIndex, int pageSize, string? searchTerm, string? status,
        DateTime? fromDate, DateTime? toDate);

    Task<bool> RetryNotificationDeliveryAsync(int notificationId);

    Task<PagedResponse<AdminAuditLogDto>> GetAuditLogsAsync(
        int pageIndex, int pageSize, string? searchTerm, string? action,
        DateTime? fromDate, DateTime? toDate);
}
