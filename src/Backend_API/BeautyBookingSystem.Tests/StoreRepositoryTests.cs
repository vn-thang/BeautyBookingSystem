using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Domain.Enums;
using BeautyBookingSystem.Infrastructure.Data;
using BeautyBookingSystem.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BeautyBookingSystem.Tests;

public sealed class StoreRepositoryTests
{
    [Fact]
    public async Task GetAllActiveAsync_ReturnsOnlyApprovedOpenStores()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using var context = new AppDbContext(options);
        context.Stores.AddRange(
            new Store { Name = "Open", ApprovalStatus = ApprovalStatus.Approved, IsOpen = true },
            new Store { Name = "Closed", ApprovalStatus = ApprovalStatus.Approved, IsOpen = false },
            new Store { Name = "Pending", ApprovalStatus = ApprovalStatus.Pending, IsOpen = true });
        await context.SaveChangesAsync();

        var repository = new StoreRepository(context);
        var stores = await repository.GetAllActiveAsync();

        Assert.Single(stores);
        Assert.Equal("Open", stores[0].Name);
    }
}
