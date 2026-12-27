using BeautyBookingSystem.Application.DTOs.Booking;
using BeautyBookingSystem.Application.DTOs.Payments;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Application.Services;
using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Domain.Enums;
using BeautyBookingSystem.Infrastructure.Data;
using BeautyBookingSystem.Infrastructure.Repositories;
using Hangfire;
using Hangfire.MemoryStorage;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Npgsql;
using Xunit.Sdk;

namespace BeautyBookingSystem.Tests;

public sealed class PostgreSqlConcurrencyFactAttribute : FactAttribute
{
    public PostgreSqlConcurrencyFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(
                Environment.GetEnvironmentVariable(PostgreSqlTestDatabase.ConnectionStringVariable)))
        {
            Skip = $"Set {PostgreSqlTestDatabase.ConnectionStringVariable} to run PostgreSQL integration tests.";
        }
    }
}

[CollectionDefinition("PostgreSQL concurrency", DisableParallelization = true)]
public sealed class PostgreSqlConcurrencyCollection;

[Collection("PostgreSQL concurrency")]
public sealed class PostgreSqlConcurrencyTests
{
    static PostgreSqlConcurrencyTests()
    {
        GlobalConfiguration.Configuration.UseMemoryStorage();
    }

    [PostgreSqlConcurrencyFact]
    public async Task ConcurrentBookingsForSameStaffAndSlot_CreateOnlyOneBooking()
    {
        await using var database = await PostgreSqlTestDatabase.CreateAsync();
        await using (var context = database.CreateContext())
        {
            await context.Database.EnsureCreatedAsync();
            await SeedBookingScenarioAsync(context);
        }

        var (storeId, serviceId, staffId, customerIds, appointmentDate, startTime) =
            await database.GetBookingScenarioAsync();

        var outcomes = await Task.WhenAll(customerIds.Select(async customerId =>
        {
            await using var context = database.CreateContext();
            var service = CreateBookingService(new UnitOfWork(context));

            try
            {
                await service.CreateBookingAsync(customerId, new CreateBookingRequest
                {
                    StoreId = storeId,
                    PaymentMethod = PaymentMethod.COD,
                    Services =
                    [
                        new CreateBookingDetailRequest
                        {
                            ServiceId = serviceId,
                            StaffId = staffId,
                            AppointmentDate = appointmentDate,
                            StartTime = startTime
                        }
                    ]
                });
                return (Succeeded: true, Error: (Exception?)null);
            }
            catch (Exception exception)
            {
                return (Succeeded: false, Error: exception);
            }
        }));

        Assert.Single(outcomes, outcome => outcome.Succeeded);
        var rejected = Assert.Single(outcomes, outcome => !outcome.Succeeded);
        Assert.True(IsExpectedBookingConflict(rejected.Error), rejected.Error?.ToString());

        await using var verificationContext = database.CreateContext();
        Assert.Equal(1, await verificationContext.Bookings.CountAsync());
        Assert.Equal(1, await verificationContext.BookingDetails.CountAsync());
    }

    [PostgreSqlConcurrencyFact]
    public async Task ConcurrentDuplicatePaymentCallbacks_CreditWalletOnce()
    {
        await using var database = await PostgreSqlTestDatabase.CreateAsync();
        await using (var context = database.CreateContext())
        {
            await context.Database.EnsureCreatedAsync();
        }

        var (storeId, paymentIds) = await database.SeedPaymentsAsync(paymentCount: 1);
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(
            _ => ProcessCallbackAsync(database, paymentIds[0])));

        Assert.All(results, result => Assert.True(result.Success, result.Message));

        await using var verificationContext = database.CreateContext();
        var store = await verificationContext.Stores.SingleAsync(item => item.Id == storeId);
        Assert.Equal(1_500m, store.WalletBalance);
        Assert.Equal(1, await verificationContext.WalletTransactions.CountAsync());
    }

    [PostgreSqlConcurrencyFact]
    public async Task ConcurrentPaymentsForSameStore_DoNotLoseWalletCredits()
    {
        await using var database = await PostgreSqlTestDatabase.CreateAsync();
        await using (var context = database.CreateContext())
        {
            await context.Database.EnsureCreatedAsync();
        }

        const int paymentCount = 8;
        var (storeId, paymentIds) = await database.SeedPaymentsAsync(paymentCount);
        Assert.Equal(paymentCount, paymentIds.Length);
        var results = await Task.WhenAll(paymentIds.Select(
            paymentId => ProcessCallbackAsync(database, paymentId)));

        Assert.All(results, result => Assert.True(result.Success, result.Message));

        await using var verificationContext = database.CreateContext();
        var store = await verificationContext.Stores.SingleAsync(item => item.Id == storeId);
        var completedPaymentCount = await verificationContext.Payments.CountAsync(
            payment => payment.Status == PaymentStatus.Success);
        var transactionCount = await verificationContext.WalletTransactions.CountAsync();
        Assert.Equal(paymentCount, transactionCount);
        Assert.Equal(paymentCount, completedPaymentCount);
        Assert.Equal(500m + 1_000m * paymentCount, store.WalletBalance);
    }

    private static BookingService CreateBookingService(IUnitOfWork unitOfWork)
    {
        var config = new Mock<ISystemConfigService>();
        config.Setup(service => service.GetValueAsync<bool>(It.IsAny<string>()))
            .ReturnsAsync(false);
        config.Setup(service => service.GetValueAsync<int>(It.IsAny<string>()))
            .ReturnsAsync(0);

        var notifications = new Mock<INotificationService>();
        notifications.Setup(service => service.CreateAndSendNotificationAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<NotificationType>()))
            .Returns(Task.CompletedTask);

        return new BookingService(
            unitOfWork,
            notifications.Object,
            config.Object,
            Mock.Of<ICustomerPaymentService>(),
            Mock.Of<IStoreWalletService>());
    }

    private static bool IsExpectedBookingConflict(Exception? exception)
    {
        if (exception is InvalidOperationException invalidOperation)
        {
            return invalidOperation.Message.Contains(
                       "đã có lịch đặt vào khung giờ",
                       StringComparison.OrdinalIgnoreCase) ||
                   invalidOperation.Message.Contains(
                       "khung giờ vừa bị người khác đặt mất",
                       StringComparison.OrdinalIgnoreCase);
        }

        return exception is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure } ||
               exception is DbUpdateException
               {
                   InnerException: PostgresException
                   {
                       SqlState: PostgresErrorCodes.SerializationFailure
                   }
               };
    }

    private static async Task<(bool Success, string Message)> ProcessCallbackAsync(
        PostgreSqlTestDatabase database,
        int paymentId)
    {
        await using var context = database.CreateContext();
        var vnPay = new Mock<ICustomerVnPayService>();
        vnPay.Setup(service => service.ValidateCallback(It.IsAny<IQueryCollection>()))
            .Returns((IQueryCollection query) =>
            {
                var id = int.Parse(query["paymentId"].ToString());
                return new VnPayCallbackResult
                {
                    IsValidSignature = true,
                    OrderId = $"PAY_{id}",
                    Amount = 1_000m,
                    ResponseCode = "00",
                    TransactionStatus = "00",
                    TransactionId = $"vnp-{id}",
                    PayDate = "20261214120000"
                };
            });

        var notifications = new Mock<INotificationService>();
        notifications.Setup(service => service.CreateAndSendNotificationAsync(
                It.IsAny<int>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<NotificationType>()))
            .Returns(Task.CompletedTask);

        var serviceUnderTest = new CustomerPaymentService(
            new UnitOfWork(context),
            vnPay.Object,
            notifications.Object,
            NullLogger<CustomerPaymentService>.Instance);

        var query = new Mock<IQueryCollection>();
        query.Setup(collection => collection["paymentId"])
            .Returns(paymentId.ToString());

        return await serviceUnderTest.ProcessVnpayCallbackAsync(query.Object);
    }

    private static async Task SeedBookingScenarioAsync(AppDbContext context)
    {
        var owner = new User { FullName = "Store owner", Email = "owner@test.invalid" };
        var customers = new[]
        {
            new User { FullName = "Customer one", Email = "customer1@test.invalid", IsPhoneVerified = true, Phone = "0900000001" },
            new User { FullName = "Customer two", Email = "customer2@test.invalid", IsPhoneVerified = true, Phone = "0900000002" }
        };
        var store = new Store
        {
            Owner = owner,
            Name = "Concurrency test store",
            Address = "Test address",
            Phone = "0900000000"
        };
        var category = new GlobalCategory { Name = "Test category", IsActive = true };
        var service = new Service
        {
            Store = store,
            Category = category,
            Name = "Test service",
            Price = 100_000m,
            DurationMinutes = 30,
            IsActive = true
        };
        var staff = new Staff
        {
            Store = store,
            FullName = "Test staff",
            IsActive = true
        };

        var appointmentDate = DateTime.SpecifyKind(
            DateTime.UtcNow.AddDays(3).Date,
            DateTimeKind.Utc);
        staff.Schedules.Add(new StaffSchedule
        {
            DayOfWeek = appointmentDate.DayOfWeek,
            StartTime = TimeSpan.Zero,
            EndTime = TimeSpan.FromHours(23).Add(TimeSpan.FromMinutes(59)),
            IsWorking = true
        });

        context.AddRange(owner, customers[0], customers[1], store, category, service, staff);
        await context.SaveChangesAsync();
    }
}

internal sealed class PostgreSqlTestDatabase : IAsyncDisposable
{
    internal const string ConnectionStringVariable = "BEAUTY_BOOKING_TEST_POSTGRES";

    private readonly string _connectionString;
    private readonly string _schema;

    private PostgreSqlTestDatabase(string connectionString, string schema)
    {
        _connectionString = connectionString;
        _schema = schema;
    }

    public static async Task<PostgreSqlTestDatabase> CreateAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(ConnectionStringVariable)
            ?? throw new InvalidOperationException(
                $"{ConnectionStringVariable} must be set to run PostgreSQL integration tests.");
        var schema = $"test_{Guid.NewGuid():N}";
        var adminConnectionString = new NpgsqlConnectionStringBuilder(connectionString)
        {
            SearchPath = "public"
        }.ConnectionString;

        await using var connection = new NpgsqlConnection(adminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"CREATE SCHEMA \"{schema}\"";
        await command.ExecuteNonQueryAsync();

        var database = new PostgreSqlTestDatabase(connectionString, schema);
        await using var context = database.CreateContext();
        await context.Database.EnsureCreatedAsync();
        return database;
    }

    public AppDbContext CreateContext()
    {
        var schemaConnectionString = new NpgsqlConnectionStringBuilder(_connectionString)
        {
            SearchPath = _schema
        }.ConnectionString;
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(schemaConnectionString)
            .Options;

        return new AppDbContext(options);
    }

    public async Task<(int StoreId, int ServiceId, int StaffId, int[] CustomerIds, DateTime AppointmentDate, TimeSpan StartTime)>
        GetBookingScenarioAsync()
    {
        await using var context = CreateContext();
        var store = await context.Stores.SingleAsync();
        var service = await context.Services.SingleAsync();
        var staff = await context.Staffs.SingleAsync();
        var customers = await context.Users
            .Where(user => user.Email.StartsWith("customer"))
            .OrderBy(user => user.Id)
            .Select(user => user.Id)
            .ToArrayAsync();
        var appointmentDate = DateTime.SpecifyKind(
            DateTime.UtcNow.AddDays(3).Date,
            DateTimeKind.Utc);

        return (store.Id, service.Id, staff.Id, customers, appointmentDate, TimeSpan.FromHours(12));
    }

    public async Task<(int StoreId, int[] PaymentIds)> SeedPaymentsAsync(int paymentCount)
    {
        await using var context = CreateContext();
        var owner = new User { FullName = "Store owner", Email = "payments-owner@test.invalid" };
        var store = new Store
        {
            Owner = owner,
            Name = "Payment concurrency test store",
            Address = "Test address",
            Phone = "0900000000",
            WalletBalance = 500m
        };
        context.AddRange(owner, store);

        for (var index = 0; index < paymentCount; index++)
        {
            var customer = new User
            {
                FullName = $"Customer {index}",
                Email = $"payment-customer-{index}@test.invalid"
            };
            var booking = new Booking
            {
                Customer = customer,
                Store = store,
                Status = BookingStatus.Pending
            };
            booking.Payments.Add(new Payment
            {
                PaymentMethod = PaymentMethod.VNPAY,
                PaymentType = PaymentType.Full,
                Amount = 1_000m,
                Status = PaymentStatus.Pending
            });
            context.AddRange(customer, booking);
        }

        await context.SaveChangesAsync();
        return (store.Id, await context.Payments
            .OrderBy(payment => payment.Id)
            .Select(payment => payment.Id)
            .ToArrayAsync());
    }

    public async ValueTask DisposeAsync()
    {
        var adminConnectionString = new NpgsqlConnectionStringBuilder(_connectionString)
        {
            SearchPath = "public"
        }.ConnectionString;

        await using var connection = new NpgsqlConnection(adminConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE";
        await command.ExecuteNonQueryAsync();
    }
}
