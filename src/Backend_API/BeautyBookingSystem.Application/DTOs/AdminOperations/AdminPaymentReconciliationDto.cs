namespace BeautyBookingSystem.Application.DTOs.AdminOperations;

public sealed record AdminPaymentReconciliationDto(
    int Id,
    int BookingId,
    int StoreId,
    string StoreName,
    string? CustomerName,
    decimal Amount,
    string PaymentMethod,
    string PaymentType,
    string Status,
    DateTime CreatedAt,
    DateTime? PaidAt,
    string? TransactionId,
    string? VnpTransactionNo,
    DateTime? RefundedAt,
    string? RefundResponseCode,
    string? RefundResponseMessage,
    string? RefundReason);
