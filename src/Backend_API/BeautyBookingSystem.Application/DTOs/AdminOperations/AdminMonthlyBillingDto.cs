namespace BeautyBookingSystem.Application.DTOs.AdminOperations;

public sealed record AdminMonthlyBillingDto(
    int StoreId,
    string StoreName,
    bool IsOpen,
    decimal WalletBalance,
    decimal MonthlyAppFee,
    DateTime? NextBillingDate,
    DateTime? LastBilledAt,
    decimal? LastBilledAmount,
    string Status);
