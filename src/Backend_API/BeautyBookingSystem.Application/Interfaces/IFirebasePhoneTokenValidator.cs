namespace BeautyBookingSystem.Application.Interfaces
{
    public interface IFirebasePhoneTokenValidator
    {
        Task<string?> GetVerifiedPhoneNumberAsync(string idToken);
    }
}
