using AutoMapper;
using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Application.DTOs.Notification;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BeautyBookingSystem.Application.Services
{
    public class NotificationService : INotificationService
    {
        private const int MaxAutomaticPushAttempts = 5;
        private const int DeliveryBatchSize = 100;
        private static readonly TimeSpan ProcessingLease = TimeSpan.FromMinutes(10);

        private readonly IUnitOfWork _unitOfWork;
        private readonly ICurrentUserService _currentUserService;
        private readonly IMapper _mapper;
        private readonly IFirebasePushNotificationService _firebaseService;

        public NotificationService(
            IUnitOfWork unitOfWork,
            ICurrentUserService currentUserService,
            IMapper mapper,
            IFirebasePushNotificationService firebaseService)
        {
            _unitOfWork = unitOfWork;
            _currentUserService = currentUserService;
            _mapper = mapper;
            _firebaseService = firebaseService;
        }

        public async Task<bool> UpdateFcmTokenAsync(string fcmToken)
        {
            int userId = _currentUserService.GetUserId(); 
            var user = await _unitOfWork.UserRepository.GetByIdAsync(userId);
            if (user == null) return false;

            user.FcmToken = fcmToken;
            _unitOfWork.UserRepository.Update(user);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<List<NotificationDto>> GetNotificationsAsync(int pageIndex = 1, int pageSize = 20)
        {
            int userId = _currentUserService.GetUserId();
            var notifications = await _unitOfWork.NotificationRepository.GetQueryable()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt) 
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return _mapper.Map<List<NotificationDto>>(notifications);
        }

        public async Task<int> GetUnreadCountAsync()
        {
            int userId = _currentUserService.GetUserId();
            return await _unitOfWork.NotificationRepository.GetQueryable()
                .CountAsync(n => n.UserId == userId && !n.IsRead);
        }

        public async Task<bool> MarkAsReadAsync(int id)
        {
            int userId = _currentUserService.GetUserId();
            var notification = await _unitOfWork.NotificationRepository.GetQueryable()
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

            if (notification == null) return false;

            notification.IsRead = true;
            _unitOfWork.NotificationRepository.Update(notification);
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task<bool> MarkAllAsReadAsync()
        {
            int userId = _currentUserService.GetUserId();
            var unreads = await _unitOfWork.NotificationRepository.GetQueryable()
                .Where(n => n.UserId == userId && !n.IsRead)
                .ToListAsync();

            foreach (var n in unreads)
            {
                n.IsRead = true;
                _unitOfWork.NotificationRepository.Update(n);
            }
            await _unitOfWork.SaveChangesAsync();
            return true;
        }

        public async Task CreateAndSendNotificationAsync(int userId, string title, string message, NotificationType type)
        {
            var user = await _unitOfWork.UserRepository.GetByIdAsync(userId);
            if (user == null)
                throw new NotFoundException("Không tìm thấy người nhận thông báo.");

            var notification = new Notification 
            {
                UserId = userId,
                Title = title,
                Message = message,
                Type = type,
                IsRead = false,
                PushStatus = string.IsNullOrWhiteSpace(user.FcmToken)
                    ? NotificationPushStatus.NotApplicable
                    : NotificationPushStatus.Pending
            };

            await _unitOfWork.NotificationRepository.AddAsync(notification);
            await _unitOfWork.SaveChangesAsync();
        }

        public async Task<int> ProcessPendingPushNotificationsAsync()
        {
            var now = DateTime.UtcNow;
            var candidates = await _unitOfWork.NotificationRepository.GetQueryable()
                .AsNoTracking()
                .Where(notification =>
                    notification.PushStatus == NotificationPushStatus.Pending ||
                    (notification.PushStatus == NotificationPushStatus.Failed &&
                     notification.PushAttemptCount < MaxAutomaticPushAttempts) ||
                    (notification.PushStatus == NotificationPushStatus.Processing &&
                     notification.PushLastAttemptAt <= now - ProcessingLease))
                .OrderBy(notification => notification.CreatedAt)
                .Select(notification => new
                {
                    notification.Id,
                    notification.PushStatus,
                    notification.PushAttemptCount,
                    notification.PushLastAttemptAt
                })
                .Take(DeliveryBatchSize)
                .ToListAsync();

            var attempted = 0;
            foreach (var candidate in candidates)
            {
                if (candidate.PushStatus == NotificationPushStatus.Failed &&
                    candidate.PushLastAttemptAt.HasValue)
                {
                    var retryDelay = TimeSpan.FromMinutes(
                        Math.Min(60, Math.Pow(2, Math.Max(0, candidate.PushAttemptCount - 1))));
                    if (candidate.PushLastAttemptAt.Value + retryDelay > now)
                        continue;
                }

                if (await TryDeliverPushNotificationAsync(candidate.Id))
                    attempted++;
            }

            return attempted;
        }

        public async Task<bool> RetryPushNotificationAsync(int notificationId)
        {
            using var transaction = await _unitOfWork.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);
            await _unitOfWork.AcquireResourceLockAsync($"notification-push:{notificationId}");

            var notification = await _unitOfWork.NotificationRepository.GetByIdAsync(notificationId);
            if (notification == null)
                throw new NotFoundException("Không tìm thấy thông báo.");
            if (notification.PushStatus != NotificationPushStatus.Failed)
                throw new InvalidOperationException(
                    "Chỉ có thể gửi lại thông báo đang ở trạng thái thất bại.");

            notification.PushStatus = NotificationPushStatus.Pending;
            notification.PushAttemptCount = 0;
            notification.PushLastError = null;
            notification.PushLastAttemptAt = null;
            notification.PushSentAt = null;
            _unitOfWork.NotificationRepository.Update(notification);
            await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();

            await TryDeliverPushNotificationAsync(notificationId);
            return true;
        }

        private async Task<bool> TryDeliverPushNotificationAsync(int notificationId)
        {
            Notification notification;
            string fcmToken;

            using (var transaction = await _unitOfWork.BeginTransactionAsync(
                       System.Data.IsolationLevel.ReadCommitted))
            {
                await _unitOfWork.AcquireResourceLockAsync(
                    $"notification-push:{notificationId}");

                notification = await _unitOfWork.NotificationRepository.GetByIdAsync(notificationId)
                    ?? throw new NotFoundException("Không tìm thấy thông báo.");

                var now = DateTime.UtcNow;
                if (notification.PushStatus == NotificationPushStatus.Sent ||
                    notification.PushStatus == NotificationPushStatus.NotApplicable ||
                    notification.PushAttemptCount >= MaxAutomaticPushAttempts ||
                    (notification.PushStatus == NotificationPushStatus.Processing &&
                     notification.PushLastAttemptAt > now - ProcessingLease))
                {
                    await transaction.CommitAsync();
                    return false;
                }

                var user = await _unitOfWork.UserRepository.GetByIdAsync(notification.UserId);
                if (string.IsNullOrWhiteSpace(user?.FcmToken))
                {
                    notification.PushStatus = NotificationPushStatus.NotApplicable;
                    notification.PushLastError = "Recipient has no registered device token.";
                    _unitOfWork.NotificationRepository.Update(notification);
                    await _unitOfWork.SaveChangesAsync();
                    await transaction.CommitAsync();
                    return false;
                }

                fcmToken = user.FcmToken;
                notification.PushStatus = NotificationPushStatus.Processing;
                notification.PushAttemptCount++;
                notification.PushLastAttemptAt = now;
                notification.PushLastError = null;
                _unitOfWork.NotificationRepository.Update(notification);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
            }

            var result = await _firebaseService.SendPushNotificationAsync(
                fcmToken,
                notification.Title,
                notification.Message);

            var latestNotification = await _unitOfWork.NotificationRepository
                .GetByIdFreshAsync(notificationId);
            if (latestNotification == null)
                throw new NotFoundException("Thông báo đã bị xóa trong lúc gửi.");

            latestNotification.PushStatus = result.Success
                ? NotificationPushStatus.Sent
                : NotificationPushStatus.Failed;
            latestNotification.PushSentAt = result.Success ? DateTime.UtcNow : null;
            latestNotification.PushLastError = result.Error;
            _unitOfWork.NotificationRepository.Update(latestNotification);
            await _unitOfWork.SaveChangesAsync();

            return result.Success;
        }

        public async Task SendBookingReminderAsync(int bookingId)
        {
            var booking = await _unitOfWork.BookingRepository.GetQueryable()
                .Include(b => b.BookingDetails)
                .Include(b => b.Store)
                .FirstOrDefaultAsync(b => b.Id == bookingId);

            if (booking == null || booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.Completed)
            {
                return;
            }

            var firstDetail = booking.BookingDetails.OrderBy(d => d.StartTime).FirstOrDefault();
            if (firstDetail == null) return;

            string title = "⏰ Nhắc nhở lịch làm đẹp";
            string message = $"Bạn có lịch hẹn #{booking.Id} tại cửa hàng {booking.Store.Name} vào lúc {firstDetail.StartTime:hh\\:mm} hôm nay. Vui lòng đến đúng giờ nhé!";
            if (booking.CustomerId.HasValue)
    {
            await CreateAndSendNotificationAsync(booking.CustomerId.Value, title, message, NotificationType.BookingUpdate); 
        }
        }
    }
}
