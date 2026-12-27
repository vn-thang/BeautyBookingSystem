using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Application.Common.Exceptions;
using FirebaseAdmin.Auth;

namespace BeautyBookingSystem.Infrastructure.Services
{
    public sealed class FirebasePhoneTokenValidator : IFirebasePhoneTokenValidator
    {
        public async Task<string?> GetVerifiedPhoneNumberAsync(string idToken)
        {
            try
            {
                var decodedToken = await FirebaseAuth.DefaultInstance.VerifyIdTokenAsync(idToken);
                return decodedToken.Claims.TryGetValue("phone_number", out var phoneNumber)
                    ? phoneNumber?.ToString()
                    : null;
            }
            catch (FirebaseAuthException)
            {
                throw new BadRequestException("Mã xác thực OTP không hợp lệ hoặc đã hết hạn.");
            }
        }
    }
}
