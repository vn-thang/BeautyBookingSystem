using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Application.Interfaces.Repositories;
using BeautyBookingSystem.Application.Mappers;
using BeautyBookingSystem.Application.Services;
using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Infrastructure.Data;
using BeautyBookingSystem.Infrastructure.Repositories;
using BeautyBookingSystem.Infrastructure.Services;
using BeautyBookingSystem.API.Database;
using BeautyBookingSystem.API.Jobs;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using System.IO;
using Hangfire;
using Hangfire.Common;
using AutoMapper;
using System.Security.Claims;
using Hangfire.PostgreSql;

var builder = WebApplication.CreateBuilder(args);

var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "PostgreSQL";
Console.WriteLine($"Environment: {builder.Environment.EnvironmentName}");
Console.WriteLine($"DatabaseProvider: {databaseProvider}");

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection is not configured.");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("ConnectionStrings:DefaultConnection cannot be empty.");
}

if (!databaseProvider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase) &&
    !databaseProvider.Equals("SqlServer", StringComparison.OrdinalIgnoreCase))
{
    throw new InvalidOperationException($"Unsupported DatabaseProvider: {databaseProvider}.");
}

var jwtKey = builder.Configuration["Jwt:Key"];
var jwtIssuer = builder.Configuration["Jwt:Issuer"];
var jwtAudience = builder.Configuration["Jwt:Audience"];

if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 64)
{
    throw new InvalidOperationException("Jwt:Key must be configured with at least 64 UTF-8 bytes.");
}

if (string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience))
{
    throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");
}

var corsAllowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

if (builder.Environment.IsProduction() && corsAllowedOrigins.Length == 0)
{
    throw new InvalidOperationException("Cors:AllowedOrigins must contain the deployed web origins.");
}

if (builder.Environment.IsProduction() &&
    corsAllowedOrigins.Any(origin =>
        !Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
        uri.Scheme != Uri.UriSchemeHttps))
{
    throw new InvalidOperationException("Production CORS origins must be absolute HTTPS URLs.");
}

builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (databaseProvider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase))
    {
        options.UseNpgsql(
            connectionString,
            postgres => postgres.MigrationsAssembly("BeautyBookingSystem.PostgreSqlMigrations"));
    }
    else
    {
        options.UseSqlServer(
            connectionString,
            sqlOptions =>
            {
                sqlOptions.UseQuerySplittingBehavior(
                    QuerySplittingBehavior.SplitQuery);
            });
    }

    options.ConfigureWarnings(warnings =>
        warnings.Ignore(
            Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
});

builder.Services.AddDirectoryBrowser();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();
builder.Services.AddHttpContextAccessor();
builder.Services.AddAutoMapper(config => config.AddMaps(typeof(MappingProfile).Assembly));

builder.Services.AddHangfire(configuration =>
{
    configuration
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings();

    if (databaseProvider.Equals("PostgreSQL", StringComparison.OrdinalIgnoreCase))
    {
        configuration.UsePostgreSqlStorage(options =>
            options.UseNpgsqlConnection(connectionString));
    }
    else
    {
        configuration.UseSqlServerStorage(connectionString);
    }
});
builder.Services.AddHangfireServer();

builder.Services.AddScoped(typeof(IGenericRepository<>), typeof(GenericRepository<>));
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IStoreRepository, StoreRepository>();
builder.Services.AddScoped<IServiceRepository, ServiceRepository>();
builder.Services.AddScoped<IVoucherRepository, VoucherRepository>();
builder.Services.AddScoped<IBookingRepository, BookingRepository>();
builder.Services.AddScoped<IBookingDetailRepository, BookingDetailRepository>();
builder.Services.AddScoped<IPaymentRepository, PaymentRepository>();
builder.Services.AddScoped<IChatSessionRepository, ChatSessionRepository>();
builder.Services.AddScoped<ICustomerFavoriteRepository, CustomerFavoriteRepository>();
builder.Services.AddScoped<IReviewRepository, ReviewRepository>();
builder.Services.AddScoped<ISearchHistoryRepository, SearchHistoryRepository>();
builder.Services.AddScoped<ICustomerVnPayService, CustomerVnPayService>();
builder.Services.AddScoped<ICustomerPaymentService, CustomerPaymentService>();

builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
builder.Services.AddScoped<IFirebasePhoneTokenValidator, FirebasePhoneTokenValidator>();
builder.Services.AddScoped<IFirebasePushNotificationService, FirebasePushNotificationService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<ISystemConfigService, SystemConfigService>();
builder.Services.AddScoped<ISystemContentService, SystemContentService>();
builder.Services.AddScoped<IExcelService, ExcelService>();
builder.Services.AddScoped<ICloudinaryService, CloudinaryService>();

builder.Services.AddScoped<IHomeService, HomeService>();
builder.Services.AddScoped<IGlobalCategoryService, GlobalCategoryService>();
builder.Services.AddScoped<IServiceGroupService, ServiceGroupService>();
builder.Services.AddScoped<IServiceService, ServiceService>();
builder.Services.AddScoped<IVoucherService, VoucherService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ISearchService, SearchService>();
builder.Services.AddScoped<ICustomerFavoriteService, CustomerFavoriteService>();
builder.Services.AddScoped<ISearchHistoryService, SearchHistoryService>();
builder.Services.AddScoped<IReviewService, ReviewService>(); 
builder.Services.AddScoped<ICustomerUserService, CustomerUserService>();
builder.Services.AddScoped<IPublicStoreService, PublicStoreService>();
builder.Services.AddScoped<IBookingCleanupService, BookingCleanupService>();

builder.Services.AddScoped<IChatKnowledgeProvider, ChatKnowledgeProvider>();
builder.Services.AddScoped<IChatAiClient, GeminiChatClient>();
builder.Services.AddScoped<IChatAssistantService, ChatAssistantService>();

builder.Services.AddScoped<IStoreUserService, StoreUserService>();
builder.Services.AddScoped<IMyStoreService, MyStoreService>();
builder.Services.AddScoped<IStoreStaffService, StoreStaffService>();
builder.Services.AddScoped<IStoreServiceGroupService, StoreServiceGroupService>();
builder.Services.AddScoped<IStoreServiceService, StoreServiceService>();
builder.Services.AddScoped<IStoreBookingService, StoreBookingService>();
builder.Services.AddScoped<IStorePaymentService, StorePaymentService>();
builder.Services.AddScoped<IStoreReviewService, StoreReviewService>();
builder.Services.AddScoped<IStoreVoucherService, StoreVoucherService>();
builder.Services.AddScoped<IStoreDashboardService, StoreDashboardService>();
builder.Services.AddScoped<IStoreCustomerService, StoreCustomerService>();
builder.Services.AddScoped<IStoreWalletService, StoreWalletService>();
builder.Services.AddScoped<IStoreVnPayService, StoreVnPayService>();
builder.Services.AddScoped<IWithdrawalService, WithdrawalService>();
builder.Services.AddScoped<IStoreStatisticsService, StoreStatisticsService>();
builder.Services.AddScoped<IStoreBillingService, StoreBillingService>();
builder.Services.AddScoped<IStoreBannerService, StoreBannerService>();

builder.Services.AddScoped<IAdminCategoryService, AdminCategoryService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IAdminStoreService, AdminStoreService>();
builder.Services.AddScoped<IAdminReviewService, AdminReviewService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();
builder.Services.AddScoped<IAdminBookingService, AdminBookingService>();
builder.Services.AddScoped<IAdminWalletService, AdminWalletService>();
builder.Services.AddScoped<IAdminOperationsService, AdminOperationsService>();
builder.Services.AddScoped<IAdminAuditService, AdminAuditService>();

builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.SaveToken = true;
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey!)),
        ValidateIssuer = true,
        ValidIssuer = jwtIssuer,
        ValidateAudience = true,
        ValidAudience = jwtAudience,
        ValidateLifetime = true,
        RoleClaimType = ClaimTypes.Role,
        NameClaimType = ClaimTypes.Name,
        ClockSkew = TimeSpan.Zero
    };
});

var firebaseJson = builder.Configuration["Firebase:ServiceAccountJson"];
var firebaseKeyPath = builder.Configuration["Firebase:ServiceAccountPath"];
var firebaseCredential = !string.IsNullOrWhiteSpace(firebaseJson)
    ? GoogleCredential.FromJson(firebaseJson)
    : !string.IsNullOrWhiteSpace(firebaseKeyPath) && File.Exists(firebaseKeyPath)
        ? GoogleCredential.FromFile(firebaseKeyPath)
        : null;

if (firebaseCredential != null)
{
    if (FirebaseApp.DefaultInstance == null) 
    {
        FirebaseApp.Create(new AppOptions()
        {
            Credential = firebaseCredential
        });
        Console.WriteLine("Firebase Admin SDK initialized successfully.");
    }
}
else
{
    if (builder.Environment.IsProduction())
    {
        throw new InvalidOperationException("Firebase service-account configuration is required in production.");
    }

    Console.WriteLine("Firebase Admin SDK is not configured.");
}

builder.Services.AddCors(options =>
{
    options.AddPolicy("GlobalCorsPolicy", policy =>
    {
        policy.WithOrigins(corsAllowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var port = Environment.GetEnvironmentVariable("PORT") ?? "5294";
builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await PostgreSqlDatabaseInitializer.ApplyMigrationsAsync(db, databaseProvider);
}

app.UseMiddleware<BeautyBookingSystem.API.Middleware.ExceptionMiddleware>();

app.UseSwagger();
app.UseSwaggerUI();

app.UseCors("GlobalCorsPolicy"); 

app.UseStaticFiles();

app.UseAuthentication(); 
app.UseAuthorization();
app.UseMiddleware<BeautyBookingSystem.API.Middleware.AdminAuditMiddleware>();
app.MapControllers();

var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh");
var recurringJobManager = app.Services.GetRequiredService<IRecurringJobManager>();
recurringJobManager.AddOrUpdate(
    "auto-cancel-unpaid-bookings",
    Job.FromExpression<RecurringJobRunner>(
        job => job.CancelExpiredPendingBookingsAsync()),
    "*/5 * * * *",
    new RecurringJobOptions());
recurringJobManager.AddOrUpdate(
    "auto-monthly-fee-deduction",
    Job.FromExpression<RecurringJobRunner>(
        job => job.ProcessMonthlyAppFeeAsync()),
    "5 0 * * *",
    new RecurringJobOptions { TimeZone = vietnamTimeZone });
recurringJobManager.AddOrUpdate(
    "notification-push-retry",
    Job.FromExpression<RecurringJobRunner>(
        job => job.ProcessPendingPushNotificationsAsync()),
    "*/2 * * * *",
    new RecurringJobOptions());

app.Run();