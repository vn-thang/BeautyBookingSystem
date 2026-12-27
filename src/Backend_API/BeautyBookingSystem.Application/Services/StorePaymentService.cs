using AutoMapper;
using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Application.DTOs.StorePayment;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace BeautyBookingSystem.Application.Services
{
    public class StorePaymentService : IStorePaymentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly INotificationService _notificationService;
        private readonly ICustomerPaymentService _customerPaymentService;

        public StorePaymentService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ICurrentUserService currentUserService,
            INotificationService notificationService,
            ICustomerPaymentService customerPaymentService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _notificationService = notificationService;
            _customerPaymentService = customerPaymentService;
        }

        public async Task<List<StorePaymentListDto>> GetPaymentsAsync(PaymentFilterRequest request)
        {
            int storeId = await _currentUserService.GetCurrentStoreIdAsync();
            var query = _unitOfWork.PaymentRepository.GetQueryable()
                .Include(p => p.Booking)
                    .ThenInclude(b => b.Customer) 
                .Where(p => p.Booking.StoreId == storeId);

            if (request.FromDate.HasValue)
            {
                var fromDate = DateTime.SpecifyKind(
                    request.FromDate.Value,
                    DateTimeKind.Utc);
                query = query.Where(p => p.PaidAt >= fromDate || p.Booking.CreatedAt >= fromDate);
            }

            if (request.ToDate.HasValue)
            {
                var toDate = DateTime.SpecifyKind(
                    request.ToDate.Value,
                    DateTimeKind.Utc);
                query = query.Where(p => p.PaidAt <= toDate || p.Booking.CreatedAt <= toDate);
            }

            if (!string.IsNullOrEmpty(request.PaymentMethod) && Enum.TryParse<PaymentMethod>(request.PaymentMethod, true, out var methodEnum))
                query = query.Where(p => p.PaymentMethod == methodEnum);

            if (!string.IsNullOrEmpty(request.Status) && Enum.TryParse<PaymentStatus>(request.Status, true, out var statusEnum))
                query = query.Where(p => p.Status == statusEnum);

            var payments = await query.OrderByDescending(p => p.Id).ToListAsync();
            return _mapper.Map<List<StorePaymentListDto>>(payments);
        }

        public async Task<bool> ConfirmPaymentAsync(int paymentId, ConfirmPaymentRequest request)
        {
            int storeId = await _currentUserService.GetCurrentStoreIdAsync();

            var payment = await _unitOfWork.PaymentRepository.GetQueryable()
                .Include(p => p.Booking)
                .FirstOrDefaultAsync(p => p.Id == paymentId && p.Booking.StoreId == storeId);

            if (payment == null)
                throw new NotFoundException("Không tìm thấy giao dịch này.");

            if (payment.Booking.Status == BookingStatus.Pending)
            {
                throw new BadRequestException("Không thể thanh toán cho đơn đặt lịch chưa được duyệt!");
            }

            if (payment.Status == PaymentStatus.Success)
            {
                return true;
            }

            payment.Status = PaymentStatus.Success;
            payment.PaidAt = DateTime.UtcNow;

            if (!string.IsNullOrEmpty(request.TransactionId))
                payment.TransactionId = request.TransactionId;

            _unitOfWork.PaymentRepository.Update(payment);
            var result = await _unitOfWork.SaveChangesAsync() > 0;

            if (result && payment.Booking.CustomerId.HasValue)
            {
                _ = _notificationService.CreateAndSendNotificationAsync(
                    payment.Booking.CustomerId.Value,
                    "Xác nhận thanh toán",
                    $"Giao dịch cho đơn hàng #{payment.BookingId} đã được xác nhận thành công. Cảm ơn bạn đã sử dụng dịch vụ!",
                    NotificationType.SystemAlert
                );
            }

            return result;
        }
        public async Task<bool> RefundPaymentAsync(int paymentId)
        {
            int storeId = await _currentUserService.GetCurrentStoreIdAsync();

            var initialPayment = await _unitOfWork.PaymentRepository.GetQueryable()
                .AsNoTracking()
                .Include(payment => payment.Booking)
                .FirstOrDefaultAsync(payment =>
                    payment.Id == paymentId &&
                    payment.Booking.StoreId == storeId);

            if (initialPayment == null)
                throw new NotFoundException("Không tìm thấy giao dịch này.");

            if (initialPayment.PaymentMethod == PaymentMethod.VNPAY)
            {
                return await _customerPaymentService.RefundPaymentAsync(
                    paymentId,
                    storeId,
                    "StoreOwner");
            }

            if (initialPayment.PaymentMethod != PaymentMethod.COD)
                throw new BadRequestException("Phương thức thanh toán này không hỗ trợ hoàn tiền.");

            using var transaction = await _unitOfWork.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);
            await _unitOfWork.AcquireResourceLockAsync(
                $"booking-payments:{initialPayment.BookingId}");

            var payment = await _unitOfWork.PaymentRepository.GetQueryable()
                .Include(candidate => candidate.Booking)
                .FirstOrDefaultAsync(candidate =>
                    candidate.Id == paymentId &&
                    candidate.Booking.StoreId == storeId);
            if (payment == null)
                throw new NotFoundException("Không tìm thấy giao dịch này.");
            if (payment.Status == PaymentStatus.Refunded)
            {
                await transaction.CommitAsync();
                return true;
            }
            if (payment.Status != PaymentStatus.Success)
                throw new BadRequestException("Giao dịch chưa thành công, không thể hoàn tiền.");

            payment.Status = PaymentStatus.Refunded;
            payment.RefundedAt = DateTime.UtcNow;
            payment.RefundReason = "StoreOwner";
            payment.RefundResponseCode = "MANUAL_COD_REFUND";
            payment.RefundResponseMessage =
                "Đã ghi nhận hoàn tiền COD thủ công.";

            _unitOfWork.PaymentRepository.Update(payment);
            var result = await _unitOfWork.SaveChangesAsync() > 0;
            await transaction.CommitAsync();

            if (result && payment.Booking.CustomerId.HasValue)
            {
                await _notificationService.CreateAndSendNotificationAsync(
                    payment.Booking.CustomerId.Value,
                    "🔄Thông báo hoàn tiền",
                    $"Số tiền của giao dịch #{payment.Id} đã được hoàn lại. Vui lòng kiểm tra tài khoản của bạn.",
                    NotificationType.SystemAlert
                );
            }

            return result;
        }
    }
}
