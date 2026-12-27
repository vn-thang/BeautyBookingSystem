// Vị trí: Application/Services/WithdrawalService.cs
using AutoMapper;
using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Application.DTOs.StoreWallet;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Entities;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace BeautyBookingSystem.Application.Services
{
    public class WithdrawalService : IWithdrawalService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly ICurrentUserService _currentUserService;
        private readonly IFirebasePhoneTokenValidator _firebaseTokenValidator;

        public WithdrawalService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            ICurrentUserService currentUserService,
            IFirebasePhoneTokenValidator firebaseTokenValidator)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _currentUserService = currentUserService;
            _firebaseTokenValidator = firebaseTokenValidator;
        }
        public async Task<bool> CreateRequestAsync(CreateWithdrawalDto dto)
        {
            int storeId = await _currentUserService.GetCurrentStoreIdAsync();

            var initialStore = await _unitOfWork.StoreRepository.GetQueryable()
                .AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == storeId);
            if (initialStore == null)
                throw new BadRequestException("Không tìm thấy cửa hàng.");

            if (string.IsNullOrEmpty(dto.FirebaseIdToken))
                throw new BadRequestException("Yêu cầu mã xác thực OTP để rút tiền.");

            var verifiedPhone = await _firebaseTokenValidator
                .GetVerifiedPhoneNumberAsync(dto.FirebaseIdToken);

            if (string.IsNullOrEmpty(verifiedPhone))
                throw new BadRequestException("Không lấy được số điện thoại từ hệ thống xác thực.");

            var owner = await _unitOfWork.UserRepository.GetByIdAsync(initialStore.OwnerId);
            if (owner == null)
                throw new BadRequestException("Không tìm thấy thông tin chủ cửa hàng.");

            if (owner.Phone != verifiedPhone)
            {
                throw new BadRequestException("Số điện thoại xác thực OTP không khớp với số điện thoại của tài khoản chủ cửa hàng.");
            }

            using var transaction = await _unitOfWork.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);
            await _unitOfWork.AcquireResourceLockAsync($"store-wallet:{storeId}");

            var store = await _unitOfWork.StoreRepository.GetByIdAsync(storeId);
            if (store == null)
                throw new BadRequestException("Không tìm thấy cửa hàng.");

            ValidateStoreForWithdrawal(store, dto.Amount);

            decimal balanceBefore = store.WalletBalance;
            store.WalletBalance -= dto.Amount;
            var request = new WithdrawalRequest
            {
                StoreId = storeId,
                Amount = dto.Amount,
                BankName = store.BankName!,
                BankAccountNumber = store.BankAccountNumber!,
                BankAccountName = store.BankAccountName!,
                Status = WithdrawalStatus.Pending
            };

            await _unitOfWork.WithdrawalRequestRepository.AddAsync(request);
            _unitOfWork.StoreRepository.Update(store);
            await _unitOfWork.SaveChangesAsync();

            await _unitOfWork.WalletTransactionRepository.AddAsync(new WalletTransaction
            {
                StoreId = storeId,
                Amount = -dto.Amount,
                Type = TransactionType.Withdrawal,
                Status = TransactionStatus.Pending,
                BalanceBefore = balanceBefore,
                BalanceAfter = store.WalletBalance,
                Description = $"Withdrawal request #{request.Id}"
            });

            var changes = await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();
            return changes > 0;
        }
       public async Task<bool> ApproveRequestAsync(int requestId, ApproveWithdrawalDto dto)
{
    if (string.IsNullOrWhiteSpace(dto.ReceiptImageUrl))
    {
        throw new BadRequestException("Vui lòng tải lên hình ảnh biên lai chuyển khoản thành công từ ngân hàng."); 
    }

    int adminId = _currentUserService.GetUserId();

    var initialRequest = await _unitOfWork.WithdrawalRequestRepository.GetQueryable()
        .AsNoTracking()
        .FirstOrDefaultAsync(candidate => candidate.Id == requestId);
    if (initialRequest == null)
        throw new BadRequestException("Không tìm thấy yêu cầu rút tiền.");

    using var transaction = await _unitOfWork.BeginTransactionAsync(
        System.Data.IsolationLevel.ReadCommitted);
    await _unitOfWork.AcquireResourceLockAsync($"store-wallet:{initialRequest.StoreId}");
    await _unitOfWork.AcquireResourceLockAsync($"withdrawal-request:{requestId}");

    var request = await _unitOfWork.WithdrawalRequestRepository.GetByIdAsync(requestId);
    ValidatePendingRequest(request);
    request!.Status = WithdrawalStatus.Approved;
    request.ReceiptImageUrl = dto.ReceiptImageUrl;
    request.ProcessedByAdminId = adminId;
    request.ProcessedAt = DateTime.UtcNow;
    var pendingTransaction = await _unitOfWork.WalletTransactionRepository.GetQueryable()
        .Where(t => t.StoreId == request.StoreId 
                 && t.Type == TransactionType.Withdrawal 
                 && t.Status == TransactionStatus.Pending
                 && t.Description == $"Withdrawal request #{requestId}")
        .FirstOrDefaultAsync();

    if (pendingTransaction != null)
    {
        pendingTransaction.Status = TransactionStatus.Completed; 
        _unitOfWork.WalletTransactionRepository.Update(pendingTransaction);
    }

    _unitOfWork.WithdrawalRequestRepository.Update(request);
    var changes = await _unitOfWork.SaveChangesAsync();
    await transaction.CommitAsync();
    return changes > 0;
}
        public async Task<bool> RejectRequestAsync(int requestId, RejectWithdrawalDto dto)
        {
            int adminId = _currentUserService.GetUserId();

            var initialRequest = await _unitOfWork.WithdrawalRequestRepository.GetQueryable()
                .AsNoTracking()
                .FirstOrDefaultAsync(candidate => candidate.Id == requestId);
            if (initialRequest == null)
                throw new BadRequestException("Không tìm thấy yêu cầu rút tiền.");

            using var transaction = await _unitOfWork.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);
            await _unitOfWork.AcquireResourceLockAsync($"store-wallet:{initialRequest.StoreId}");
            await _unitOfWork.AcquireResourceLockAsync($"withdrawal-request:{requestId}");

            var request = await _unitOfWork.WithdrawalRequestRepository.GetByIdAsync(requestId);
            ValidatePendingRequest(request);

            var store = await _unitOfWork.StoreRepository.GetByIdAsync(request!.StoreId);
            if (store == null) 
                throw new BadRequestException("Không tìm thấy cửa hàng của yêu cầu này.");

            // Hoàn lại tiền vào ví
            decimal balanceBefore = store.WalletBalance;
            store.WalletBalance += request.Amount;
            var pendingTransaction = await _unitOfWork.WalletTransactionRepository.GetQueryable()
                .Where(t => t.StoreId == request.StoreId 
                         && t.Type == TransactionType.Withdrawal 
                         && t.Status == TransactionStatus.Pending
                         && t.Description == $"Withdrawal request #{requestId}")
                .FirstOrDefaultAsync();

            if (pendingTransaction != null)
            {
                pendingTransaction.Status = TransactionStatus.Failed; 
                _unitOfWork.WalletTransactionRepository.Update(pendingTransaction);
            }

            var refundTransaction = new WalletTransaction
            {
                StoreId = store.Id,
                Amount = request.Amount,
                Type = TransactionType.WithdrawalRefund, 
                Status = TransactionStatus.Completed, 
                BalanceBefore = balanceBefore,
                BalanceAfter = store.WalletBalance,
                Description = $"Hoàn tiền lệnh rút #{requestId} bị từ chối. Lý do: {dto.AdminNote}"
            };
            request.Status = WithdrawalStatus.Rejected;
            request.AdminNote = dto.AdminNote;
            request.ProcessedByAdminId = adminId;
            request.ProcessedAt = DateTime.UtcNow;

            await _unitOfWork.WalletTransactionRepository.AddAsync(refundTransaction);
            _unitOfWork.WithdrawalRequestRepository.Update(request);
            _unitOfWork.StoreRepository.Update(store);

            var changes = await _unitOfWork.SaveChangesAsync();
            await transaction.CommitAsync();
            return changes > 0;
        }

        public async Task<IEnumerable<WithdrawalRequestDto>> GetStoreRequestsAsync()
        {
            int storeId = await _currentUserService.GetCurrentStoreIdAsync();

            var requests = await _unitOfWork.WithdrawalRequestRepository
                .GetQueryable()
                .Include(r => r.Store)
                .Where(r => r.StoreId == storeId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return _mapper.Map<IEnumerable<WithdrawalRequestDto>>(requests);
        }

        public async Task<IEnumerable<WithdrawalRequestDto>> GetAllPendingRequestsAsync()
        {
            var requests = await _unitOfWork.WithdrawalRequestRepository
                .GetQueryable()
                .Include(r => r.Store)
                .Where(r => r.Status == WithdrawalStatus.Pending)
                .OrderBy(r => r.CreatedAt)
                .ToListAsync();

            return _mapper.Map<IEnumerable<WithdrawalRequestDto>>(requests);
        }

        private void ValidateStoreForWithdrawal(Store store, decimal amount)
        {
            if (amount < 100000) 
                throw new BadRequestException("Số tiền rút tối thiểu là 100,000đ.");
            
            if (store.WalletBalance < amount) 
                throw new BadRequestException("Số dư ví không đủ để thực hiện giao dịch.");
            
            if (string.IsNullOrEmpty(store.BankAccountNumber) || string.IsNullOrEmpty(store.BankName)) 
                throw new BadRequestException("Vui lòng cập nhật đầy đủ thông tin ngân hàng trước khi rút tiền.");
        }

        private void ValidatePendingRequest(WithdrawalRequest? request)
        {
            if (request == null) 
                throw new BadRequestException("Không tìm thấy yêu cầu rút tiền.");

            if (request.Status != WithdrawalStatus.Pending) 
                throw new BadRequestException("Yêu cầu không hợp lệ hoặc đã được xử lý.");
        }
    }
}