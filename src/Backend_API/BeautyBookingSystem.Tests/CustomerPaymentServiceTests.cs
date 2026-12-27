using BeautyBookingSystem.Application.DTOs.Payments;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Application.Interfaces.Repositories;
using BeautyBookingSystem.Application.Services;
using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace BeautyBookingSystem.Tests;

public sealed class CustomerPaymentServiceTests
{
    [Fact]
    public async Task ProcessVnpayCallbackAsync_RepeatedSuccessCreditsWalletOnlyOnce()
    {
        var payment = new Payment
        {
            Id = 12,
            BookingId = 34,
            PaymentMethod = PaymentMethod.VNPAY,
            PaymentType = PaymentType.Full,
            Amount = 15000m,
            Status = PaymentStatus.Pending
        };
        var booking = new Booking
        {
            Id = 34,
            StoreId = 56,
            CustomerId = 78,
            FinalPrice = payment.Amount,
            Status = BookingStatus.Pending,
            Payments = new List<Payment> { payment }
        };
        var store = new Store { Id = 56, OwnerId = 90, WalletBalance = 500m };

        var paymentRepository = new Mock<IPaymentRepository>();
        paymentRepository.Setup(repository => repository.GetQueryable())
            .Returns(new[] { payment }.AsAsyncQueryable());
        paymentRepository.Setup(repository => repository.GetByIdAsync(payment.Id))
            .ReturnsAsync(payment);

        var bookingRepository = new Mock<IBookingRepository>();
        bookingRepository.Setup(repository => repository.GetByIdWithDetailsAsync(booking.Id))
            .ReturnsAsync(booking);

        var storeRepository = new Mock<IGenericRepository<Store>>();
        storeRepository.Setup(repository => repository.GetByIdFreshAsync(store.Id))
            .ReturnsAsync(store);

        var walletTransactions = new List<WalletTransaction>();
        var walletTransactionRepository = new Mock<IGenericRepository<WalletTransaction>>();
        walletTransactionRepository
            .Setup(repository => repository.AddAsync(It.IsAny<WalletTransaction>()))
            .Callback<WalletTransaction>(walletTransactions.Add)
            .Returns(Task.CompletedTask);

        var dbTransaction = new Mock<IDbContextTransaction>();
        dbTransaction.Setup(transaction =>
                transaction.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(work => work.PaymentRepository).Returns(paymentRepository.Object);
        unitOfWork.SetupGet(work => work.BookingRepository).Returns(bookingRepository.Object);
        unitOfWork.SetupGet(work => work.StoreRepository).Returns(storeRepository.Object);
        unitOfWork.SetupGet(work => work.WalletTransactionRepository)
            .Returns(walletTransactionRepository.Object);
        unitOfWork.Setup(work => work.BeginTransactionAsync(
                It.IsAny<System.Data.IsolationLevel>()))
            .ReturnsAsync(dbTransaction.Object);
        unitOfWork.Setup(work => work.AcquireResourceLockAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        unitOfWork.Setup(work => work.SaveChangesAsync()).ReturnsAsync(1);

        var vnPayService = new Mock<ICustomerVnPayService>();
        vnPayService.Setup(service => service.ValidateCallback(It.IsAny<IQueryCollection>()))
            .Returns(new VnPayCallbackResult
            {
                IsValidSignature = true,
                OrderId = $"PAY_{payment.Id}",
                Amount = payment.Amount,
                ResponseCode = "00",
                TransactionStatus = "00",
                TransactionId = "vnp-transaction",
                PayDate = "20261214120000"
            });

        var notifications = new Mock<INotificationService>();
        notifications.Setup(service => service.CreateAndSendNotificationAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<NotificationType>()))
            .Returns(Task.CompletedTask);

        var serviceUnderTest = new CustomerPaymentService(
            unitOfWork.Object,
            vnPayService.Object,
            notifications.Object,
            NullLogger<CustomerPaymentService>.Instance);

        var emptyQuery = Mock.Of<IQueryCollection>();
        var firstResult = await serviceUnderTest.ProcessVnpayCallbackAsync(emptyQuery);
        var duplicateResult = await serviceUnderTest.ProcessVnpayCallbackAsync(emptyQuery);

        Assert.True(firstResult.Success);
        Assert.True(duplicateResult.Success);
        Assert.Equal(15500m, store.WalletBalance);
        Assert.Single(walletTransactions);
        unitOfWork.Verify(work => work.SaveChangesAsync(), Times.Once);
    }
}
