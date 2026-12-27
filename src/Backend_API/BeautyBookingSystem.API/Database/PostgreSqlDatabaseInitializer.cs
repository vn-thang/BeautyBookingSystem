using BeautyBookingSystem.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace BeautyBookingSystem.API.Database;

public static class PostgreSqlDatabaseInitializer
{
    private const string PostgreSqlProvider = "PostgreSQL";

    public static async Task ApplyMigrationsAsync(
        AppDbContext db,
        string databaseProvider,
        CancellationToken cancellationToken = default)
    {
        if (!databaseProvider.Equals(PostgreSqlProvider, StringComparison.OrdinalIgnoreCase))
        {
            await db.Database.MigrateAsync(cancellationToken);
            return;
        }

        var migrations = db.Database.GetMigrations();
        var historyTableExists = await db.Database
            .SqlQueryRaw<bool>(
                """SELECT to_regclass('"__EFMigrationsHistory"') IS NOT NULL AS "Value" """)
            .SingleAsync(cancellationToken);
        var appliedMigrations = historyTableExists
            ? await db.Database.GetAppliedMigrationsAsync(cancellationToken)
            : Array.Empty<string>();

        var initialMigration = migrations.FirstOrDefault();
        if (initialMigration is not null && !appliedMigrations.Contains(initialMigration))
        {
            var existingApplicationSchema = await db.Database
                .SqlQueryRaw<bool>(
                    """
                    SELECT EXISTS (
                        SELECT 1
                        FROM information_schema.tables
                        WHERE table_schema = current_schema()
                          AND table_type = 'BASE TABLE'
                          AND table_name IN (
                              'GlobalCategories',
                              'SystemConfigs',
                              'SystemContents',
                              'Users',
                              'ChatSessions',
                              'Notifications',
                              'SearchHistories',
                              'Stores',
                              'ChatMessages',
                              'ServiceGroups',
                              'Staffs',
                              'StoreBanners',
                              'StoreOperatingHours',
                              'WithdrawalRequests',
                              'Services',
                              'StaffLeaves',
                              'StaffSchedules',
                              'CustomerFavorites',
                              'Vouchers',
                              'Bookings',
                              'UserVouchers',
                              'BookingDetails',
                              'Payments',
                              'Reviews',
                              'WalletTransactions'
                          )
                    ) AS "Value"
                    """)
                .SingleAsync(cancellationToken);

            if (existingApplicationSchema)
            {
                throw new InvalidOperationException(
                    "PostgreSQL tables already exist but EF migration history is empty. " +
                    "Back up and verify the existing schema, then apply the PostgreSQL baseline script " +
                    "before restarting the application.");
            }
        }

        await db.Database.MigrateAsync(cancellationToken);
    }
}
