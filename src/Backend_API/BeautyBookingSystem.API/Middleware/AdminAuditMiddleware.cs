using BeautyBookingSystem.Application.Interfaces;

namespace BeautyBookingSystem.API.Middleware;

public sealed class AdminAuditMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AdminAuditMiddleware> _logger;

    public AdminAuditMiddleware(
        RequestDelegate next,
        ILogger<AdminAuditMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        Exception? requestException = null;
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            requestException = exception;
            throw;
        }
        finally
        {
            if (IsAdminWrite(context))
            {
                var endpoint = context.GetEndpoint();
                var action = $"{context.Request.Method} {context.Request.Path}";
                var targetId = new[] { "id", "storeId", "paymentId", "notificationId" }
                    .Select(routeKey => context.Request.RouteValues[routeKey]?.ToString())
                    .FirstOrDefault(value => !string.IsNullOrWhiteSpace(value));
                var statusCode = requestException == null
                    ? context.Response.StatusCode
                    : StatusCodes.Status500InternalServerError;

                try
                {
                    var auditService = context.RequestServices
                        .GetRequiredService<IAdminAuditService>();
                    await auditService.RecordAsync(
                        action,
                        "Admin API",
                        targetId,
                        $"HTTP status {statusCode}.",
                        requestException == null &&
                        statusCode >= StatusCodes.Status200OK &&
                        statusCode < StatusCodes.Status400BadRequest,
                        context.Connection.RemoteIpAddress?.ToString());
                }
                catch (Exception auditException)
                {
                    _logger.LogError(auditException,
                        "Could not persist admin audit event for {Method} {Path}.",
                        context.Request.Method,
                        context.Request.Path);
                }
            }
        }
    }

    private static bool IsAdminWrite(HttpContext context)
    {
        var path = context.Request.Path.Value;
        return path != null &&
               path.StartsWith("/api/admin/", StringComparison.OrdinalIgnoreCase) &&
               (HttpMethods.IsPost(context.Request.Method) ||
                HttpMethods.IsPut(context.Request.Method) ||
                HttpMethods.IsPatch(context.Request.Method) ||
                HttpMethods.IsDelete(context.Request.Method));
    }
}
