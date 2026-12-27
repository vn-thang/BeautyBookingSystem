using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Application.DTOs.Booking;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Application.Services;
using BeautyBookingSystem.Domain.Entities;
using Moq;

namespace BeautyBookingSystem.Tests;

public sealed class BookingServiceTests
{
    [Fact]
    public async Task CreateBookingAsync_RejectsCustomerWithoutVerifiedPhoneBeforeTransaction()
    {
        var customer = new User
        {
            Id = 5,
            IsPhoneVerified = false,
            Phone = null
        };
        var userRepository = new Mock<IGenericRepository<User>>();
        userRepository.Setup(repository => repository.GetByIdAsync(customer.Id))
            .ReturnsAsync(customer);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(work => work.UserRepository).Returns(userRepository.Object);

        var service = new BookingService(
            unitOfWork.Object,
            Mock.Of<INotificationService>(),
            Mock.Of<ISystemConfigService>(),
            Mock.Of<ICustomerPaymentService>(),
            Mock.Of<IStoreWalletService>());

        var exception = await Assert.ThrowsAsync<BadRequestException>(() =>
            service.CreateBookingAsync(customer.Id, new CreateBookingRequest()));

        Assert.Contains("REQUIRE_PHONE_VERIFICATION", exception.Message);
        unitOfWork.Verify(work => work.BeginTransactionAsync(
            It.IsAny<System.Data.IsolationLevel>()), Times.Never);
    }
}
