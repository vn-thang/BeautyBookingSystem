using BeautyBookingSystem.Application.Interfaces;
using Hangfire;

namespace BeautyBookingSystem.API.Jobs;

public sealed class RecurringJobRunner
{
    private readonly IBookingCleanupService _bookingCleanupService;
    private readonly IStoreWalletService _storeWalletService;
    private readonly INotificationService _notificationService;

    public RecurringJobRunner(
        IBookingCleanupService bookingCleanupService,
        IStoreWalletService storeWalletService,
        INotificationService notificationService)
    {
        _bookingCleanupService = bookingCleanupService;
        _storeWalletService = storeWalletService;
        _notificationService = notificationService;
    }

    [DisableConcurrentExecution(timeoutInSeconds: 300)]
    public Task CancelExpiredPendingBookingsAsync()
        => _bookingCleanupService.CancelExpiredPendingBookingsAsync();

    [DisableConcurrentExecution(timeoutInSeconds: 3600)]
    public Task<int> ProcessMonthlyAppFeeAsync()
        => _storeWalletService.ProcessMonthlyAppFeeAsync();

    [DisableConcurrentExecution(timeoutInSeconds: 300)]
    public Task<int> ProcessPendingPushNotificationsAsync()
        => _notificationService.ProcessPendingPushNotificationsAsync();
}
