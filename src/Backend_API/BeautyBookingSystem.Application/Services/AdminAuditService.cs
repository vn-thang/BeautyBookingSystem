using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Entities;
using Microsoft.AspNetCore.Http;
using System.Security.Claims;

namespace BeautyBookingSystem.Application.Services;

public sealed class AdminAuditService : IAdminAuditService
{
    private const int MaxTextLength = 1000;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICurrentUserService _currentUserService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AdminAuditService(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUserService,
        IHttpContextAccessor httpContextAccessor)
    {
        _unitOfWork = unitOfWork;
        _currentUserService = currentUserService;
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task RecordAsync(
        string action,
        string targetType,
        string? targetId,
        string details,
        bool success,
        string? ipAddress)
    {
        var context = _httpContextAccessor.HttpContext;
        var actorId = _currentUserService.GetUserId();
        var actorName = context?.User.Identity?.Name
            ?? context?.User.FindFirst(ClaimTypes.Email)?.Value
            ?? $"User {actorId}";

        await _unitOfWork.AdminAuditLogRepository.AddAsync(new AdminAuditLog
        {
            ActorUserId = actorId,
            ActorName = Limit(actorName, 200),
            Action = Limit(action, 200),
            TargetType = Limit(targetType, 100),
            TargetId = LimitNullable(targetId, 100),
            Details = Limit(details, MaxTextLength),
            Success = success,
            IpAddress = LimitNullable(ipAddress, 64),
            OccurredAt = DateTime.UtcNow
        });

        await _unitOfWork.SaveChangesAsync();
    }

    private static string Limit(string value, int maxLength)
        => value.Length <= maxLength ? value : value[..maxLength];

    private static string? LimitNullable(string? value, int maxLength)
        => value == null ? null : Limit(value, maxLength);
}
