using BeautyBookingSystem.Application.DTOs.Notification;
using BeautyBookingSystem.Application.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FirebaseAdmin.Messaging;

namespace BeautyBookingSystem.Infrastructure.Services
{
    public class FirebasePushNotificationService : IFirebasePushNotificationService
    {
        private readonly ILogger<FirebasePushNotificationService> _logger;

        public FirebasePushNotificationService(ILogger<FirebasePushNotificationService> logger)
        {
            _logger = logger;
        }

        public async Task<PushNotificationResult> SendPushNotificationAsync(
            string fcmToken,
            string title,
            string body)
        {
            if (string.IsNullOrWhiteSpace(fcmToken))
            {
                _logger.LogWarning("Không thể gửi thông báo vì FcmToken bị rỗng.");
                return new PushNotificationResult(false, null, "Missing FCM token.");
            }

            try
            {
                var message = new Message()
                {
                    Token = fcmToken,
                    Notification = new Notification()
                    {
                        Title = title,
                        Body = body
                    }
                };
                string response = await FirebaseMessaging.DefaultInstance.SendAsync(message);

                _logger.LogInformation("Firebase push notification sent. Provider message id: {MessageId}", response);
                return new PushNotificationResult(true, response, null);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Firebase push notification delivery failed.");
                var error = ex is FirebaseMessagingException firebaseException
                    ? $"Firebase error: {firebaseException.ErrorCode}."
                    : "Firebase push delivery failed.";
                return new PushNotificationResult(false, null, error);
            }
        }
    }
}
