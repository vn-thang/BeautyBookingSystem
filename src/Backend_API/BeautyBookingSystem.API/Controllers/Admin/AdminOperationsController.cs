using BeautyBookingSystem.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BeautyBookingSystem.API.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminOperationsController : ControllerBase
{
    private readonly IAdminOperationsService _adminOperationsService;

    public AdminOperationsController(IAdminOperationsService adminOperationsService)
    {
        _adminOperationsService = adminOperationsService;
    }

    [HttpGet("payments")]
    public async Task<IActionResult> GetPayments(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var result = await _adminOperationsService.GetPaymentsAsync(
            pageIndex, pageSize, searchTerm, status, fromDate, toDate);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("billing/monthly")]
    public async Task<IActionResult> GetMonthlyBilling(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? status = null)
    {
        var result = await _adminOperationsService.GetMonthlyBillingAsync(
            pageIndex, pageSize, searchTerm, status);
        return Ok(new { success = true, data = result });
    }

    [HttpGet("notifications/delivery")]
    public async Task<IActionResult> GetNotificationDeliveries(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? status = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var result = await _adminOperationsService.GetNotificationDeliveriesAsync(
            pageIndex, pageSize, searchTerm, status, fromDate, toDate);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("notifications/delivery/{id:int}/retry")]
    public async Task<IActionResult> RetryNotificationDelivery(int id)
    {
        var result = await _adminOperationsService.RetryNotificationDeliveryAsync(id);
        return Ok(new
        {
            success = result,
            message = result ? "Đã yêu cầu gửi lại thông báo." : "Không thể gửi lại thông báo."
        });
    }

    [HttpGet("audit-logs")]
    public async Task<IActionResult> GetAuditLogs(
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? searchTerm = null,
        [FromQuery] string? action = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var result = await _adminOperationsService.GetAuditLogsAsync(
            pageIndex, pageSize, searchTerm, action, fromDate, toDate);
        return Ok(new { success = true, data = result });
    }
}
