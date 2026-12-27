using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using BeautyBookingSystem.Application.DTOs.Notification;

namespace BeautyBookingSystem.Application.Interfaces
{
    public interface IFirebasePushNotificationService
    {
        Task<PushNotificationResult> SendPushNotificationAsync(
            string fcmToken,
            string title,
            string body);
    }
}
