using AutoMapper;
using BeautyBookingSystem.Application.DTOs.StoreWallet;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Application.Services;
using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore.Storage;
using Moq;

namespace BeautyBookingSystem.Tests;

public sealed class WithdrawalServiceTests
{
    [Fact]
    public async Task CreateRequestAsync_DeductsBalanceAndPersistsMatchingWithdrawal()
    {
        const int storeId = 7;
        const int ownerId = 8;
        var store = new Store
        {
            Id = storeId,
            OwnerId = ownerId,
            WalletBalance = 300000m,
            BankName = "Test Bank",
            BankAccountNumber = "123456",
            BankAccountName = "Store Owner"
        };
        var owner = new User { Id = ownerId, Phone = "+84900000000" };
        WalletTransaction? createdTransaction = null;
        WithdrawalRequest? createdRequest = null;

        var storeRepository = new Mock<IGenericRepository<Store>>();
        storeRepository.Setup(repository => repository.GetQueryable())
            .Returns(new[] { store }.AsAsyncQueryable());
        storeRepository.Setup(repository => repository.GetByIdAsync(storeId))
            .ReturnsAsync(store);
        storeRepository.Setup(repository => repository.Update(store));

        var userRepository = new Mock<IGenericRepository<User>>();
        userRepository.Setup(repository => repository.GetByIdAsync(ownerId))
            .ReturnsAsync(owner);

        var withdrawalRepository = new Mock<IGenericRepository<WithdrawalRequest>>();
        withdrawalRepository.Setup(repository => repository.AddAsync(
                It.IsAny<WithdrawalRequest>()))
            .Callback<WithdrawalRequest>(request =>
            {
                request.Id = 99;
                createdRequest = request;
            })
            .Returns(Task.CompletedTask);

        var walletRepository = new Mock<IGenericRepository<WalletTransaction>>();
        walletRepository.Setup(repository => repository.AddAsync(
                It.IsAny<WalletTransaction>()))
            .Callback<WalletTransaction>(transaction => createdTransaction = transaction)
            .Returns(Task.CompletedTask);

        var dbTransaction = new Mock<IDbContextTransaction>();
        dbTransaction.Setup(transaction =>
                transaction.CommitAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(work => work.StoreRepository).Returns(storeRepository.Object);
        unitOfWork.SetupGet(work => work.UserRepository).Returns(userRepository.Object);
        unitOfWork.SetupGet(work => work.WithdrawalRequestRepository)
            .Returns(withdrawalRepository.Object);
        unitOfWork.SetupGet(work => work.WalletTransactionRepository)
            .Returns(walletRepository.Object);
        unitOfWork.Setup(work => work.BeginTransactionAsync(
                It.IsAny<System.Data.IsolationLevel>()))
            .ReturnsAsync(dbTransaction.Object);
        unitOfWork.Setup(work => work.AcquireResourceLockAsync(It.IsAny<string>()))
            .Returns(Task.CompletedTask);
        unitOfWork.Setup(work => work.SaveChangesAsync()).ReturnsAsync(1);

        var currentUser = new Mock<ICurrentUserService>();
        currentUser.Setup(service => service.GetCurrentStoreIdAsync())
            .ReturnsAsync(storeId);

        var validator = new Mock<IFirebasePhoneTokenValidator>();
        validator.Setup(service => service.GetVerifiedPhoneNumberAsync("valid-token"))
            .ReturnsAsync(owner.Phone);

        var serviceUnderTest = new WithdrawalService(
            unitOfWork.Object,
            Mock.Of<IMapper>(),
            currentUser.Object,
            validator.Object);

        var succeeded = await serviceUnderTest.CreateRequestAsync(new CreateWithdrawalDto
        {
            Amount = 100000m,
            FirebaseIdToken = "valid-token"
        });

        Assert.True(succeeded);
        Assert.Equal(200000m, store.WalletBalance);
        Assert.Equal(-100000m, createdTransaction?.Amount);
        Assert.Equal(WithdrawalStatus.Pending, createdRequest?.Status);
        Assert.Equal("Withdrawal request #99", createdTransaction?.Description);
        unitOfWork.Verify(work => work.AcquireResourceLockAsync($"store-wallet:{storeId}"), Times.Once);
        unitOfWork.Verify(work => work.SaveChangesAsync(), Times.Exactly(2));
    }
}
