using AutoMapper;
using AutoMapper.QueryableExtensions;
using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Application.DTOs.AdminBooking;
using BeautyBookingSystem.Application.DTOs.Common;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyBookingSystem.Application.Services
{
    public class AdminBookingService : IAdminBookingService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly INotificationService _notificationService;
        private readonly ICustomerPaymentService _customerPaymentService;
        private readonly ILogger<AdminBookingService> _logger;
        private readonly IAdminAuditService _adminAuditService;

        public AdminBookingService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            INotificationService notificationService,
            ICustomerPaymentService customerPaymentService,
            ILogger<AdminBookingService> logger,
            IAdminAuditService adminAuditService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _notificationService = notificationService;
            _customerPaymentService = customerPaymentService;
            _logger = logger;
            _adminAuditService = adminAuditService;
        }

        public async Task<PagedResponse<AdminBookingListDto>> GetBookingsAsync(AdminBookingFilterRequest request)
        {
           var query = _unitOfWork.BookingRepository.GetQueryable();
        if (!string.IsNullOrWhiteSpace(request.SearchTerm))
        {
            var search = request.SearchTerm.Trim().ToLower();
            query = query.Where(b => 
                b.Id.ToString().Contains(search) || 
                (b.Customer != null && b.Customer!.FullName.ToLower().Contains(search)) ||
                (b.Customer != null && b.Customer!.Phone != null && b.Customer!.Phone!.Contains(search))
            );
        }

            if (request.StoreId.HasValue)
            {
                query = query.Where(b => b.StoreId == request.StoreId.Value);
            }

            if (request.Status.HasValue)
            {
                query = query.Where(b => b.Status == request.Status.Value);
            }
            if (request.PaymentStatus.HasValue)
            {
                query = query.Where(b => b.Payments.Any(p => p.Status == request.PaymentStatus.Value));
            }
            if (request.FromDate.HasValue)
            {
                var fromDate = DateTime.SpecifyKind(
                    request.FromDate.Value,
                    DateTimeKind.Utc);
                query = query.Where(b => b.CreatedAt >= fromDate);
            }
            if (request.ToDate.HasValue)
            {
                var toDate = DateTime.SpecifyKind(
                    request.ToDate.Value.Date.AddDays(1).AddTicks(-1),
                    DateTimeKind.Utc);
                query = query.Where(b => b.CreatedAt <= toDate);
            }

            int totalCount = await query.CountAsync();

            var bookings = await query
                .OrderByDescending(b => b.CreatedAt)
                .Skip((request.PageIndex - 1) * request.PageSize)
                .Take(request.PageSize)
                .ProjectTo<AdminBookingListDto>(_mapper.ConfigurationProvider)
                .ToListAsync();

           return PagedResponse<AdminBookingListDto>.Create(
                bookings, 
                totalCount, 
                request.PageIndex, 
                request.PageSize
            );
        }

        public async Task<AdminBookingDetailDto?> GetBookingByIdAsync(int id)
        {
            var booking = await _unitOfWork.BookingRepository.GetQueryable()
                .Where(b => b.Id == id)
                .ProjectTo<AdminBookingDetailDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync();

            if (booking == null) throw new NotFoundException("Không tìm thấy đơn đặt lịch.");

            return booking;
        }

        public async Task<bool> CancelBookingAsync(int id, AdminCancelBookingRequest request)
        {
            var initialBooking = await _unitOfWork.BookingRepository.GetQueryable()
                .AsNoTracking()
                .Where(booking => booking.Id == id)
                .Select(booking => new { booking.StoreId })
                .FirstOrDefaultAsync();
            if (initialBooking == null)
                throw new NotFoundException("Không tìm thấy đơn đặt lịch.");

            using var transaction = await _unitOfWork.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);
            await _unitOfWork.AcquireResourceLockAsync($"booking-payments:{id}");
            await _unitOfWork.AcquireResourceLockAsync($"booking-state:{id}");

            var booking = await _unitOfWork.BookingRepository.GetQueryable()
                .Include(candidate => candidate.Customer)
                .Include(candidate => candidate.Store)
                .Include(candidate => candidate.Payments)
                .FirstOrDefaultAsync(candidate => candidate.Id == id);
            if (booking == null)
                throw new NotFoundException("Không tìm thấy đơn đặt lịch.");
            if (booking.Status == BookingStatus.Cancelled ||
                booking.Status == BookingStatus.Completed ||
                booking.Status == BookingStatus.NoShow)
            {
                throw new BadRequestException(
                    "Không thể hủy đơn đã hoàn thành, đã bị hủy hoặc đã đánh dấu khách không đến.");
            }

            var successfulPayments = booking.Payments
                .Where(payment => payment.Status == PaymentStatus.Success)
                .ToList();
            if (successfulPayments.Any(payment =>
                    payment.PaymentMethod != PaymentMethod.VNPAY))
            {
                throw new BadRequestException(
                    "Đơn có giao dịch thành công không hỗ trợ hoàn tiền tự động. Hãy đối soát giao dịch trước khi hủy.");
            }

            foreach (var payment in successfulPayments)
            {
                await _customerPaymentService.RefundPaymentAsync(
                    payment.Id,
                    booking.StoreId,
                    $"Admin:{request.Reason}");
            }

            booking.Status = BookingStatus.Cancelled;
            booking.CancelledBy = CancelledByType.Admin;
            booking.CancelReason = $"[Hủy bởi Quản trị viên]: {request.Reason}";

            var details = await _unitOfWork.BookingDetailRepository.GetQueryable()
                .Where(detail => detail.BookingId == id)
                .ToListAsync();
            foreach (var detail in details)
            {
                detail.Status = BookingDetailStatus.Cancelled;
                _unitOfWork.BookingDetailRepository.Update(detail);
            }

            _unitOfWork.BookingRepository.Update(booking);
            var result = await _unitOfWork.SaveChangesAsync() > 0;
            await transaction.CommitAsync();
            try
            {
                await _adminAuditService.RecordAsync(
                    "CancelBooking",
                    "Booking",
                    id.ToString(),
                    $"Cancelled booking and refunded {successfulPayments.Count} successful payment(s). Reason={request.Reason}",
                    result,
                    null);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Could not persist admin audit event CancelBooking for booking {BookingId}.",
                    id);
            }

            if (result)
            {
                try
                {
                    if (booking.CustomerId.HasValue)
                    {
                        await _notificationService.CreateAndSendNotificationAsync(
                            booking.CustomerId.Value,
                            "Đơn đặt lịch của bạn đã bị hủy",
                            $"Lịch hẹn tại {booking.Store.Name} đã bị hủy bởi quản trị viên. Lý do: {request.Reason}",
                            NotificationType.SystemAlert);
                    }

                    await _notificationService.CreateAndSendNotificationAsync(
                        booking.Store.OwnerId,
                        "Hệ thống vừa hủy một đơn đặt lịch",
                        $"Quản trị viên đã hủy lịch hẹn #{booking.Id}. Lý do: {request.Reason}",
                        NotificationType.SystemAlert);
                }
                catch (Exception exception)
                {
                    _logger.LogError(exception,
                        "Admin cancellation for booking {BookingId} committed but notification creation failed.",
                        booking.Id);
                }
            }

            return result;
        }
    }
}