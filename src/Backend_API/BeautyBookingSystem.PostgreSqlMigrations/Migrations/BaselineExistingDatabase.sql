BEGIN;

DO $$
DECLARE
    missing_tables text;
BEGIN
    SELECT string_agg(required.table_name, ', ')
    INTO missing_tables
    FROM unnest(ARRAY[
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
    ]) AS required(table_name)
    WHERE to_regclass(format('%I.%I', current_schema(), required.table_name)) IS NULL;

    IF missing_tables IS NOT NULL THEN
        RAISE EXCEPTION 'Cannot baseline PostgreSQL schema; missing tables: %', missing_tables;
    END IF;
END $$;

CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261214012943_InitialPostgreSql', '9.0.4')
ON CONFLICT ("MigrationId") DO NOTHING;

INSERT INTO "SystemConfigs" ("Key", "Value", "Description", "Type", "Group", "CreatedAt")
VALUES
    ('DefaultCommissionRate', '10', 'Tỷ lệ hoa hồng mặc định (%)', 'number', 'Finance', CURRENT_TIMESTAMP),
    ('DefaultMonthlyAppFee', '50000', 'Phí duy trì mặc định hàng tháng (VNĐ)', 'number', 'Finance', CURRENT_TIMESTAMP),
    ('PENALTY_COMMISSION_PERCENT', '15', 'Tỷ lệ phí Admin thu trên tiền cọc khi khách bùng lịch (%)', 'number', 'Finance', CURRENT_TIMESTAMP),
    ('FreeTrialDays', '30', 'Số ngày dùng thử miễn phí cho Cửa hàng mới duyệt', 'number', 'General', CURRENT_TIMESTAMP),
    ('MAINTENANCE_MODE', 'false', 'Bật/tắt chế độ bảo trì toàn hệ thống', 'boolean', 'General', CURRENT_TIMESTAMP),
    ('HOTLINE', '1900 1234', 'Số điện thoại tổng đài hỗ trợ', 'string', 'General', CURRENT_TIMESTAMP),
    ('SUPPORT_EMAIL', 'support@beautybooking.com', 'Email hỗ trợ khách hàng', 'string', 'General', CURRENT_TIMESTAMP),
    ('BOOKING_MIN_HOURS', '1', 'Khách hàng phải đặt trước tối thiểu bao nhiêu giờ', 'number', 'Booking', CURRENT_TIMESTAMP),
    ('CANCEL_BEFORE_HOURS', '2', 'Số giờ tối thiểu để hủy lịch mà không bị phạt (mất cọc)', 'number', 'Booking', CURRENT_TIMESTAMP),
    ('GRACE_PERIOD_MINUTES', '15', 'Thời gian giữ chỗ (phút) cho phép khách hàng đến trễ', 'number', 'Booking', CURRENT_TIMESTAMP),
    ('MAX_CANCEL_PER_DAY', '5', 'Số lần tối đa khách hàng được phép hủy lịch trong 1 ngày', 'number', 'Behavior', CURRENT_TIMESTAMP),
    ('NOSHOW_LIMIT', '5', 'Số lần No-show tối đa trước khi bị khóa', 'number', 'Behavior', CURRENT_TIMESTAMP),
    ('BLOCK_USER_IF_NOSHOW', 'true', 'Tự động khóa tài khoản khách hàng nếu vượt giới hạn No-show', 'boolean', 'Behavior', CURRENT_TIMESTAMP),
    ('RESCHEDULE_BEFORE_HOURS', '2', 'Số giờ tối thiểu để khách hàng được phép dời lịch', 'number', 'Booking', CURRENT_TIMESTAMP)
ON CONFLICT ("Key") DO NOTHING;

SELECT setval(
    pg_get_serial_sequence(format('%I.%I', current_schema(), 'SystemConfigs'), 'Id'),
    COALESCE(MAX("Id"), 1),
    COUNT(*) > 0
)
FROM "SystemConfigs";

COMMIT;
