using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Application.DTOs.Payments;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyBookingSystem.Application.Services
{
    public class CustomerPaymentService : ICustomerPaymentService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ICustomerVnPayService _vnPayService;
        private readonly INotificationService _notificationService; 
        private readonly ILogger<CustomerPaymentService> _logger;
        
        public CustomerPaymentService(
            IUnitOfWork unitOfWork, 
            ICustomerVnPayService vnPayService,
            INotificationService notificationService,
            ILogger<CustomerPaymentService> logger)
        {
            _unitOfWork = unitOfWork;
            _vnPayService = vnPayService;
            _notificationService = notificationService;
            _logger = logger;
        }

        public async Task<PaymentCreationResult> CreatePaymentAsync(
            int customerId,
            CreatePaymentRequest req,
            string ipAddress)
        {
            if (req.BookingId <= 0)
                throw new BadRequestException("BookingId invalid.");
            if (req.Amount <= 0)
                throw new BadRequestException("Amount invalid.");
            if (req.PaymentMethod != PaymentMethod.VNPAY)
                throw new BadRequestException("VNPay payment method is required.");

            using var transaction = await _unitOfWork.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);
            await _unitOfWork.AcquireResourceLockAsync($"booking-payments:{req.BookingId}");

            var booking = await _unitOfWork.BookingRepository
                .GetByIdWithDetailsAsync(req.BookingId);
            if (booking == null)
                throw new NotFoundException("Booking not found.");
            if (booking.CustomerId != customerId)
                throw new UnauthorizedAccessException("Booking does not belong to the current customer.");
            if (booking.Status == BookingStatus.Cancelled || booking.Status == BookingStatus.Completed)
                throw new BadRequestException("Payment is not allowed for a closed booking.");

            var successfulPayments = booking.Payments
                .Where(payment => payment.Status == PaymentStatus.Success)
                .ToList();
            var paidAmount = successfulPayments.Sum(payment => payment.Amount);
            var remainingAmount = Math.Max(0, booking.FinalPrice - paidAmount);
            if (remainingAmount == 0)
                throw new BadRequestException("Booking is already fully paid.");

            PaymentType ResolvePaymentType(decimal amount)
            {
                if (booking.DepositAmount > 0 &&
                    booking.DepositAmount < booking.FinalPrice &&
                    successfulPayments.Count == 0 &&
                    amount == booking.DepositAmount)
                    return PaymentType.Deposit;

                if (amount == remainingAmount)
                {
                    return successfulPayments.Any(payment => payment.PaymentType == PaymentType.Deposit)
                        ? PaymentType.Remaining
                        : PaymentType.Full;
                }

                throw new BadRequestException("Số tiền thanh toán không hợp lệ.");
            }

            var paymentType = ResolvePaymentType(req.Amount);

            var expireTime = DateTime.UtcNow.AddMinutes(-15);

            var activePayment = booking.Payments.FirstOrDefault(payment =>
                payment.PaymentMethod == req.PaymentMethod &&
                payment.Status == PaymentStatus.Pending &&
                payment.Amount == req.Amount &&
                payment.PaymentType == paymentType &&
                payment.CreatedAt > expireTime);

            if (activePayment == null)
            {
                activePayment = new Payment
                {
                    BookingId = booking.Id,
                    Amount = req.Amount,
                    PaymentMethod = req.PaymentMethod,
                    PaymentType = paymentType,
                    Status = PaymentStatus.Pending,
                    CreatedAt = DateTime.UtcNow
                };

                await _unitOfWork.PaymentRepository.AddAsync(activePayment);
                await _unitOfWork.SaveChangesAsync();
            }

            await transaction.CommitAsync();

            var url = _vnPayService.CreatePaymentUrl(activePayment, req, ipAddress);
            return new PaymentCreationResult
            {
                Url = url,
                PaymentId = activePayment.Id,
                BookingId = activePayment.BookingId,
                Amount = activePayment.Amount
            };
        }

        public async Task<(bool Success, string Message)> ProcessVnpayCallbackAsync(IQueryCollection query)
        {
            var result = _vnPayService.ValidateCallback(query);
            if (!result.IsValidSignature)
                return (false, result.Message);

            const string orderPrefix = "PAY_";
            if (!result.OrderId.StartsWith(orderPrefix, StringComparison.Ordinal) ||
                !int.TryParse(result.OrderId.Substring(orderPrefix.Length), out var paymentId))
            {
                return (false, "Invalid payment reference.");
            }

            var initialPayment = await _unitOfWork.PaymentRepository.GetQueryable()
                .AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == paymentId);
            if (initialPayment == null)
                return (false, "Payment not found.");

            using var transaction = await _unitOfWork.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);
            await _unitOfWork.AcquireResourceLockAsync(
                $"booking-payments:{initialPayment.BookingId}");

            var payment = await _unitOfWork.PaymentRepository.GetByIdAsync(paymentId);
            if (payment == null)
                return (false, "Payment not found.");
            if (payment.PaymentMethod != PaymentMethod.VNPAY)
                return (false, "Payment method does not match the callback.");
            if (payment.Amount != result.Amount)
                return (false, "Payment amount does not match the callback.");
            if (payment.Status == PaymentStatus.Success)
            {
                await transaction.CommitAsync();
                return (true, "Already processed.");
            }
            if (payment.Status != PaymentStatus.Pending)
                return (false, "Payment is not pending.");

            var booking = await _unitOfWork.BookingRepository
                .GetByIdWithDetailsAsync(payment.BookingId);
            if (booking == null)
                return (false, "Booking not found.");

            if (result.ResponseCode != "00" || result.TransactionStatus != "00")
            {
                payment.Status = PaymentStatus.Failed;
                _unitOfWork.PaymentRepository.Update(payment);
                await _unitOfWork.SaveChangesAsync();
                await transaction.CommitAsync();
                return (false, "Payment failed.");
            }

            await _unitOfWork.AcquireResourceLockAsync($"store-wallet:{booking.StoreId}");
            var store = await _unitOfWork.StoreRepository.GetByIdFreshAsync(booking.StoreId);
            if (store == null)
                return (false, "Store not found.");

            payment.Status = PaymentStatus.Success;
            payment.PaidAt = DateTime.UtcNow;
            payment.TransactionId = result.OrderId;
            payment.VnpTransactionNo = result.TransactionId;
            payment.VnpPayDate = result.PayDate;
            _unitOfWork.PaymentRepository.Update(payment);

            foreach (var duplicate in booking.Payments.Where(other =>
                         other.Id != payment.Id &&
                         other.Status == PaymentStatus.Pending &&
                         other.PaymentType == payment.PaymentType))
            {
                duplicate.Status = PaymentStatus.Failed;
                _unitOfWork.PaymentRepository.Update(duplicate);
            }

            if (payment.PaymentType == PaymentType.Deposit &&
                booking.Status == BookingStatus.Pending)
            {
                booking.Status = BookingStatus.DepositPaid;
            }
            else if ((payment.PaymentType == PaymentType.Full ||
                      payment.PaymentType == PaymentType.Remaining) &&
                     (booking.Status == BookingStatus.Pending ||
                      booking.Status == BookingStatus.DepositPaid))
            {
                booking.Status = BookingStatus.DepositPaid;
            }

            _unitOfWork.BookingRepository.Update(booking);

            var balanceBefore = store.WalletBalance;
            store.WalletBalance += payment.Amount;
            _unitOfWork.StoreRepository.Update(store);
            await _unitOfWork.WalletTransactionRepository.AddAsync(new WalletTransaction
            {
                StoreId = store.Id,
                Type = TransactionType.TopUp,
                Amount = payment.Amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = store.WalletBalance,
                Status = TransactionStatus.Completed,
                Description = payment.PaymentType == PaymentType.Deposit
                    ? $"Cộng tiền cọc cho đơn hàng #{booking.Id}"
                    : $"Cộng tiền thanh toán cho đơn hàng #{booking.Id}",
                CreatedAt = DateTime.UtcNow
            });

            await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();

            try
            {
                if (booking.CustomerId.HasValue)
                {
                    await _notificationService.CreateAndSendNotificationAsync(
                        booking.CustomerId.Value,
                        payment.PaymentType == PaymentType.Deposit
                            ? "💸 Cọc thành công"
                            : "✅ Thanh toán thành công",
                        $"Thanh toán qua VNPay cho lịch hẹn #{booking.Id} thành công.",
                        NotificationType.BookingUpdate);
                }

                await _notificationService.CreateAndSendNotificationAsync(
                    store.OwnerId,
                    "💰 Nhận tiền thành công",
                    $"Đã cộng {payment.Amount:N0}đ vào ví cho lịch hẹn #{booking.Id}.",
                    NotificationType.SystemAlert);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "VNPay payment {PaymentId} committed but notification delivery failed.",
                    payment.Id);
            }

            return (true, "Payment confirmed.");
        }


        public async Task<bool> RefundPaymentAsync(
            int paymentId,
            int storeId,
            string cancelBy = "System")
        {
            var initialPayment = await _unitOfWork.PaymentRepository.GetQueryable()
                .AsNoTracking()
                .Include(candidate => candidate.Booking)
                .FirstOrDefaultAsync(candidate =>
                    candidate.Id == paymentId &&
                    candidate.Booking.StoreId == storeId);

            if (initialPayment == null)
                throw new NotFoundException("Không tìm thấy giao dịch này.");
            if (initialPayment.PaymentMethod != PaymentMethod.VNPAY)
                throw new BadRequestException("VNPay refund can only be used for VNPay payments.");

            using var transaction = _unitOfWork.HasActiveTransaction
                ? null
                : await _unitOfWork.BeginTransactionAsync(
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
                if (transaction != null)
                    await transaction.CommitAsync();
                return true;
            }
            if (payment.Status != PaymentStatus.Success)
                throw new BadRequestException("Giao dịch chưa thành công, không thể hoàn tiền.");
            if (string.IsNullOrEmpty(payment.VnpPayDate) ||
                string.IsNullOrEmpty(payment.VnpTransactionNo))
            {
                throw new BadRequestException(
                    "Thiếu thông tin giao dịch gốc từ VNPay, không thể tự động hoàn tiền.");
            }

            await _unitOfWork.AcquireResourceLockAsync($"store-wallet:{storeId}");

            var refundResult = await _vnPayService.RefundAsync(
                vnp_TxnRef: $"PAY_{payment.Id}",
                vnp_TransactionDate: payment.VnpPayDate,
                amount: payment.Amount,
                createBy: cancelBy,
                vnp_TransactionNo: payment.VnpTransactionNo);

            if (!refundResult.IsSuccess)
            {
                payment.RefundResponseCode = refundResult.ResponseCode;
                payment.RefundResponseMessage = refundResult.Message;
                payment.RefundReason = cancelBy;
                _unitOfWork.PaymentRepository.Update(payment);
                await _unitOfWork.SaveChangesAsync();
                throw new BadRequestException(
                    $"VNPay từ chối hoàn tiền: {refundResult.ResponseCode} - {refundResult.Message}");
            }

            var store = await _unitOfWork.StoreRepository.GetByIdFreshAsync(storeId);
            if (store == null)
                throw new NotFoundException("Không tìm thấy cửa hàng.");

            payment.Status = PaymentStatus.Refunded;
            payment.RefundedAt = DateTime.UtcNow;
            payment.RefundReason = cancelBy;
            payment.RefundResponseCode = refundResult.ResponseCode;
            payment.RefundResponseMessage = refundResult.Message;
            _unitOfWork.PaymentRepository.Update(payment);

            var balanceBefore = store.WalletBalance;
            store.WalletBalance -= payment.Amount;
            _unitOfWork.StoreRepository.Update(store);
            await _unitOfWork.WalletTransactionRepository.AddAsync(new WalletTransaction
            {
                StoreId = store.Id,
                Type = TransactionType.ClawbackDeposit,
                Amount = payment.Amount,
                BalanceBefore = balanceBefore,
                BalanceAfter = store.WalletBalance,
                Status = TransactionStatus.Completed,
                Description = $"Trừ tiền do hoàn thanh toán đơn #{payment.BookingId}",
                CreatedAt = DateTime.UtcNow
            });

            await _unitOfWork.SaveChangesAsync();
            if (transaction != null)
                await transaction.CommitAsync();

            if (transaction != null && payment.Booking.CustomerId.HasValue)
            {
                try
                {
                    await _notificationService.CreateAndSendNotificationAsync(
                        payment.Booking.CustomerId.Value,
                        "🔄 Thông báo hoàn tiền",
                        $"Số tiền {payment.Amount:N0}đ của lịch hẹn #{payment.BookingId} đã được hoàn lại qua VNPay.",
                        NotificationType.SystemAlert);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "VNPay refund {PaymentId} committed but notification delivery failed.",
                        payment.Id);
                }
            }

            return true;
        }
    }
}