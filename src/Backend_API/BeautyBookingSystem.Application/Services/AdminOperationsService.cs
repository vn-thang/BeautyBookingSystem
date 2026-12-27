using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Application.DTOs.AdminOperations;
using BeautyBookingSystem.Application.DTOs.Common;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace BeautyBookingSystem.Application.Services;

public sealed class AdminOperationsService : IAdminOperationsService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;

    public AdminOperationsService(
        IUnitOfWork unitOfWork,
        INotificationService notificationService)
    {
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<PagedResponse<AdminPaymentReconciliationDto>> GetPaymentsAsync(
        int pageIndex,
        int pageSize,
        string? searchTerm,
        string? status,
        DateTime? fromDate,
        DateTime? toDate)
    {
        ValidatePaging(pageIndex, pageSize);
        ValidateDateRange(fromDate, toDate);

        var query = _unitOfWork.PaymentRepository.GetQueryable().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim().ToLower();
            query = query.Where(payment =>
                payment.Id.ToString().Contains(search) ||
                payment.BookingId.ToString().Contains(search) ||
                payment.Booking.Store.Name.ToLower().Contains(search) ||
                (payment.Booking.Customer != null &&
                 payment.Booking.Customer.FullName.ToLower().Contains(search)) ||
                (payment.TransactionId != null &&
                 payment.TransactionId.ToLower().Contains(search)) ||
                (payment.VnpTransactionNo != null &&
                 payment.VnpTransactionNo.ToLower().Contains(search)));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var paymentStatus = status.Trim().ToUpperInvariant() switch
            {
                "PENDING" => PaymentStatus.Pending,
                "PAID" or "SUCCESS" => PaymentStatus.Success,
                "FAILED" => PaymentStatus.Failed,
                "REFUNDED" => PaymentStatus.Refunded,
                _ => throw new BadRequestException("Trạng thái thanh toán không hợp lệ.")
            };
            query = query.Where(payment => payment.Status == paymentStatus);
        }

        if (fromDate.HasValue)
            query = query.Where(payment => payment.CreatedAt >= AsUtc(fromDate.Value));
        if (toDate.HasValue)
            query = query.Where(payment => payment.CreatedAt <= AsUtc(toDate.Value));

        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderByDescending(payment => payment.CreatedAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(payment => new
            {
                payment.Id,
                payment.BookingId,
                payment.Booking.StoreId,
                StoreName = payment.Booking.Store.Name,
                CustomerName = payment.Booking.Customer == null
                    ? null
                    : payment.Booking.Customer.FullName,
                payment.Amount,
                payment.PaymentMethod,
                payment.PaymentType,
                payment.Status,
                payment.CreatedAt,
                payment.PaidAt,
                payment.TransactionId,
                payment.VnpTransactionNo,
                payment.RefundedAt,
                payment.RefundResponseCode,
                payment.RefundResponseMessage,
                payment.RefundReason
            })
            .ToListAsync();

        var items = rows.Select(payment => new AdminPaymentReconciliationDto(
            payment.Id,
            payment.BookingId,
            payment.StoreId,
            payment.StoreName,
            payment.CustomerName,
            payment.Amount,
            payment.PaymentMethod.ToString(),
            payment.PaymentType.ToString(),
            payment.Status == PaymentStatus.Success ? "PAID" : payment.Status.ToString().ToUpperInvariant(),
            payment.CreatedAt,
            payment.PaidAt,
            payment.TransactionId,
            payment.VnpTransactionNo,
            payment.RefundedAt,
            payment.RefundResponseCode,
            payment.RefundResponseMessage,
            payment.RefundReason)).ToList();

        return PagedResponse<AdminPaymentReconciliationDto>.Create(
            items, totalCount, pageIndex, pageSize);
    }

    public async Task<PagedResponse<AdminMonthlyBillingDto>> GetMonthlyBillingAsync(
        int pageIndex,
        int pageSize,
        string? searchTerm,
        string? status)
    {
        ValidatePaging(pageIndex, pageSize);
        var now = DateTime.UtcNow;
        var query = _unitOfWork.StoreRepository.GetQueryable()
            .AsNoTracking()
            .Where(store => store.MonthlyAppFee > 0);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim().ToLower();
            query = query.Where(store =>
                store.Name.ToLower().Contains(search) ||
                store.Id.ToString().Contains(search) ||
                store.Owner.FullName.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            switch (status.Trim().ToUpperInvariant())
            {
                case "OVERDUE":
                    query = query.Where(store => store.NextBillingDate < now);
                    break;
                case "UPCOMING":
                    query = query.Where(store =>
                        store.NextBillingDate == null || store.NextBillingDate >= now);
                    break;
                default:
                    throw new BadRequestException("Trạng thái thu phí không hợp lệ.");
            }
        }

        var totalCount = await query.CountAsync();
        var rows = await query
            .OrderBy(store => store.NextBillingDate)
            .ThenBy(store => store.Id)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(store => new
            {
                store.Id,
                store.Name,
                store.IsOpen,
                store.WalletBalance,
                store.MonthlyAppFee,
                store.NextBillingDate,
                LastBilledAt = _unitOfWork.WalletTransactionRepository.GetQueryable()
                    .Where(transaction =>
                        transaction.StoreId == store.Id &&
                        transaction.Type == TransactionType.MonthlyFee &&
                        transaction.Status == TransactionStatus.Completed)
                    .OrderByDescending(transaction => transaction.CreatedAt)
                    .Select(transaction => (DateTime?)transaction.CreatedAt)
                    .FirstOrDefault(),
                LastBilledAmount = _unitOfWork.WalletTransactionRepository.GetQueryable()
                    .Where(transaction =>
                        transaction.StoreId == store.Id &&
                        transaction.Type == TransactionType.MonthlyFee &&
                        transaction.Status == TransactionStatus.Completed)
                    .OrderByDescending(transaction => transaction.CreatedAt)
                    .Select(transaction => (decimal?)Math.Abs(transaction.Amount))
                    .FirstOrDefault()
            })
            .ToListAsync();

        var items = rows.Select(store => new AdminMonthlyBillingDto(
            store.Id,
            store.Name,
            store.IsOpen,
            store.WalletBalance,
            store.MonthlyAppFee,
            store.NextBillingDate,
            store.LastBilledAt,
            store.LastBilledAmount,
            store.NextBillingDate < now ? "OVERDUE" : "UPCOMING")).ToList();

        return PagedResponse<AdminMonthlyBillingDto>.Create(
            items, totalCount, pageIndex, pageSize);
    }

    public async Task<PagedResponse<AdminNotificationDeliveryDto>> GetNotificationDeliveriesAsync(
        int pageIndex,
        int pageSize,
        string? searchTerm,
        string? status,
        DateTime? fromDate,
        DateTime? toDate)
    {
        ValidatePaging(pageIndex, pageSize);
        ValidateDateRange(fromDate, toDate);

        var query = _unitOfWork.NotificationRepository.GetQueryable().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim().ToLower();
            query = query.Where(notification =>
                notification.Id.ToString().Contains(search) ||
                notification.Title.ToLower().Contains(search) ||
                notification.Message.ToLower().Contains(search) ||
                notification.User.FullName.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!Enum.TryParse<NotificationPushStatus>(
                    status.Trim(),
                    ignoreCase: true,
                    out var pushStatus))
            {
                throw new BadRequestException("Trạng thái gửi thông báo không hợp lệ.");
            }
            query = query.Where(notification => notification.PushStatus == pushStatus);
        }

        if (fromDate.HasValue)
            query = query.Where(notification => notification.CreatedAt >= AsUtc(fromDate.Value));
        if (toDate.HasValue)
            query = query.Where(notification => notification.CreatedAt <= AsUtc(toDate.Value));

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(notification => notification.CreatedAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(notification => new AdminNotificationDeliveryDto(
                notification.Id,
                notification.UserId,
                notification.User.FullName,
                notification.Title,
                notification.Message,
                notification.Type.ToString(),
                notification.PushStatus.ToString().ToUpper(),
                notification.PushAttemptCount,
                notification.PushLastError,
                notification.CreatedAt,
                notification.PushLastAttemptAt,
                notification.PushSentAt))
            .ToListAsync();

        return PagedResponse<AdminNotificationDeliveryDto>.Create(
            items, totalCount, pageIndex, pageSize);
    }

    public Task<bool> RetryNotificationDeliveryAsync(int notificationId)
        => _notificationService.RetryPushNotificationAsync(notificationId);

    public async Task<PagedResponse<AdminAuditLogDto>> GetAuditLogsAsync(
        int pageIndex,
        int pageSize,
        string? searchTerm,
        string? action,
        DateTime? fromDate,
        DateTime? toDate)
    {
        ValidatePaging(pageIndex, pageSize);
        ValidateDateRange(fromDate, toDate);

        var query = _unitOfWork.AdminAuditLogRepository.GetQueryable().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var search = searchTerm.Trim().ToLower();
            query = query.Where(log =>
                log.ActorName.ToLower().Contains(search) ||
                log.TargetType.ToLower().Contains(search) ||
                (log.TargetId != null && log.TargetId.ToLower().Contains(search)) ||
                log.Details.ToLower().Contains(search));
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            var actionFilter = action.Trim().ToLower();
            query = query.Where(log => log.Action.ToLower().Contains(actionFilter));
        }

        if (fromDate.HasValue)
            query = query.Where(log => log.OccurredAt >= AsUtc(fromDate.Value));
        if (toDate.HasValue)
            query = query.Where(log => log.OccurredAt <= AsUtc(toDate.Value));

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(log => log.OccurredAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(log => new AdminAuditLogDto(
                log.Id,
                log.ActorName,
                log.Action,
                log.TargetType,
                log.TargetId,
                log.Details,
                log.OccurredAt,
                log.Success,
                log.IpAddress))
            .ToListAsync();

        return PagedResponse<AdminAuditLogDto>.Create(
            items, totalCount, pageIndex, pageSize);
    }

    private static void ValidatePaging(int pageIndex, int pageSize)
    {
        if (pageIndex < 1 || pageSize is < 1 or > 100)
            throw new BadRequestException("PageIndex phải từ 1 trở lên và PageSize phải từ 1 đến 100.");
    }

    private static void ValidateDateRange(DateTime? fromDate, DateTime? toDate)
    {
        if (fromDate.HasValue && toDate.HasValue && fromDate > toDate)
            throw new BadRequestException("Khoảng ngày không hợp lệ.");
    }

    private static DateTime AsUtc(DateTime value)
        => value.Kind == DateTimeKind.Utc
            ? value
            : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
