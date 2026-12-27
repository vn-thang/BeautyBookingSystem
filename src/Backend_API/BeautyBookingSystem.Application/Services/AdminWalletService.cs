using BeautyBookingSystem.Application.DTOs.Common;
using BeautyBookingSystem.Application.DTOs.AdminWallet;
using BeautyBookingSystem.Application.Interfaces;
using BeautyBookingSystem.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using BeautyBookingSystem.Application.Common.Exceptions;
using BeautyBookingSystem.Domain.Entities;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using BeautyBookingSystem.Application.DTOs.StoreWallet; 
using Microsoft.Extensions.Logging;

namespace BeautyBookingSystem.Application.Services
{
    public class AdminWalletService : IAdminWalletService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper; 
        private readonly INotificationService _notificationService;
        private readonly IWithdrawalService _withdrawalService;
        private readonly IAdminAuditService _adminAuditService;
        private readonly Microsoft.Extensions.Logging.ILogger<AdminWalletService> _logger;

        public AdminWalletService(
            IUnitOfWork unitOfWork,
            IMapper mapper,
            INotificationService notificationService,
            IWithdrawalService withdrawalService,
            IAdminAuditService adminAuditService,
            Microsoft.Extensions.Logging.ILogger<AdminWalletService> logger)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _notificationService = notificationService;
            _withdrawalService = withdrawalService;
            _adminAuditService = adminAuditService;
            _logger = logger;
        }

        public async Task<PagedResponse<AdminWalletTransactionDto>> GetAllTransactionsAsync(
            int pageIndex, 
            int pageSize, 
            DateTime? startDate = null, 
            DateTime? endDate = null, 
            string? storeName = null, 
            TransactionType? type = null)
        {
            var query = _unitOfWork.WalletTransactionRepository.GetQueryable()
                .AsNoTracking(); 

            if (startDate.HasValue)
            {
                var utcStartDate = DateTime.SpecifyKind(
                    startDate.Value,
                    DateTimeKind.Utc);
                query = query.Where(t => t.CreatedAt >= utcStartDate);
            }

            if (endDate.HasValue)
            {
                var endOfDay = DateTime.SpecifyKind(
                    endDate.Value.Date.AddDays(1).AddTicks(-1),
                    DateTimeKind.Utc);
                query = query.Where(t => t.CreatedAt <= endOfDay);
            }

            if (type.HasValue)
            {
                query = query.Where(t => t.Type == type.Value);
            }

            if (!string.IsNullOrWhiteSpace(storeName))
            {
                query = query.Where(t => t.Store.Name.Contains(storeName));
            }

            int totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(t => t.CreatedAt)
                .Skip((pageIndex - 1) * pageSize)
                .Take(pageSize)
                .ProjectTo<AdminWalletTransactionDto>(_mapper.ConfigurationProvider) 
                .ToListAsync();

           var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            return new PagedResponse<AdminWalletTransactionDto>
            {
                Items = items,
                TotalCount = totalCount,
                TotalPages = totalPages,
                PageIndex = pageIndex,
                PageSize = pageSize,
            };
        }

        public async Task<bool> AdjustStoreWalletBalanceAsync(int storeId, AdjustWalletRequest request)
        {
            var store = await _unitOfWork.StoreRepository.GetByIdAsync(storeId);
            if (store == null) throw new NotFoundException("Không tìm thấy cửa hàng.");

            if (request.Amount <= 0) 
                throw new BadRequestException("Số tiền điều chỉnh phải lớn hơn 0.");

            decimal balanceBefore = store.WalletBalance;
            decimal balanceAfter = request.Type == TransactionType.TopUp 
                ? balanceBefore + request.Amount 
                : balanceBefore - request.Amount;

            store.WalletBalance = balanceAfter;
            _unitOfWork.StoreRepository.Update(store);

            var transaction = _mapper.Map<WalletTransaction>(request);
            
            transaction.StoreId = storeId;
            transaction.BalanceBefore = balanceBefore;
            transaction.BalanceAfter = balanceAfter;
            transaction.CreatedAt = DateTime.UtcNow;

            await _unitOfWork.WalletTransactionRepository.AddAsync(transaction);
            var result = await _unitOfWork.SaveChangesAsync() > 0;
            await TryRecordAuditAsync(
                "AdjustStoreWallet",
                "Store",
                storeId.ToString(),
                $"Type={request.Type}; Amount={request.Amount:N0}đ.",
                result);
            return result;
        }

  public async Task<PagedResponse<WithdrawalRequestDto>> GetPendingWithdrawalsAsync(
            int pageIndex, 
            int pageSize, 
            string? storeName = null)
{
    var query = _unitOfWork.WithdrawalRequestRepository.GetQueryable()
        .AsNoTracking()
        .Where(t => t.Status == WithdrawalStatus.Pending); 

    if (!string.IsNullOrWhiteSpace(storeName))
    {
        query = query.Where(t => t.Store.Name.Contains(storeName));
    }

    int totalCount = await query.CountAsync();

    var items = await query
        .OrderBy(t => t.CreatedAt) 
        .Skip((pageIndex - 1) * pageSize)
        .Take(pageSize)
        .ProjectTo<WithdrawalRequestDto>(_mapper.ConfigurationProvider)
        .ToListAsync();

    var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

    return new PagedResponse<WithdrawalRequestDto>
    {
        Items = items,
        TotalCount = totalCount,
        TotalPages = totalPages,
        PageIndex = pageIndex,
        PageSize = pageSize,
    };
}

public async Task<PagedResponse<WithdrawalRequestDto>> GetProcessedWithdrawalsAsync(
    int pageIndex, int pageSize, string? storeName = null)
{
    var query = _unitOfWork.WithdrawalRequestRepository.GetQueryable()
        .AsNoTracking()
        .Where(t => t.Status != WithdrawalStatus.Pending); 

    if (!string.IsNullOrWhiteSpace(storeName))
    {
        query = query.Where(t => t.Store.Name.Contains(storeName));
    }

    int totalCount = await query.CountAsync();
    var items = await query
        .OrderByDescending(t => t.CreatedAt) 
        .Skip((pageIndex - 1) * pageSize)
        .Take(pageSize)
        .ProjectTo<WithdrawalRequestDto>(_mapper.ConfigurationProvider)
        .ToListAsync();

    return new PagedResponse<WithdrawalRequestDto>
    {
        Items = items, TotalCount = totalCount, TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize), PageIndex = pageIndex, PageSize = pageSize
    };
}

        public async Task<bool> ApproveWithdrawalAsync(int requestId, ApproveWithdrawalDto requestDto)
{
    var request = await _unitOfWork.WithdrawalRequestRepository.GetQueryable()
        .AsNoTracking()
        .Include(candidate => candidate.Store)
        .FirstOrDefaultAsync(candidate => candidate.Id == requestId);
    if (request == null)
        throw new NotFoundException("Không tìm thấy yêu cầu rút tiền.");

    var isSaved = await _withdrawalService.ApproveRequestAsync(requestId, requestDto);
    if (isSaved)
    {
        await _notificationService.CreateAndSendNotificationAsync(
            request.Store.OwnerId,
            "Rút tiền thành công",
            $"Yêu cầu rút {request.Amount:N0}đ của bạn đã được duyệt. Vui lòng kiểm tra tài khoản ngân hàng.",
            NotificationType.SystemAlert);
        await TryRecordAuditAsync(
            "ApproveWithdrawal",
            "WithdrawalRequest",
            requestId.ToString(),
            $"Approved withdrawal amount {request.Amount:N0}đ; receipt={requestDto.ReceiptImageUrl}.",
            true);
    }
    return isSaved;
}

public async Task<bool> RejectWithdrawalAsync(int requestId, RejectWithdrawalDto requestDto)
{
    var request = await _unitOfWork.WithdrawalRequestRepository.GetQueryable()
        .AsNoTracking()
        .Include(candidate => candidate.Store)
        .FirstOrDefaultAsync(candidate => candidate.Id == requestId);
    if (request == null)
        throw new NotFoundException("Không tìm thấy yêu cầu rút tiền.");

    var isSaved = await _withdrawalService.RejectRequestAsync(requestId, requestDto);
    if (isSaved)
    {
        await _notificationService.CreateAndSendNotificationAsync(
            request.Store.OwnerId,
            "Lệnh rút tiền bị từ chối",
            $"Yêu cầu rút {request.Amount:N0}đ đã bị từ chối. Lý do: {requestDto.AdminNote}. Số tiền đã được hoàn lại vào ví cửa hàng.",
            NotificationType.SystemAlert);
        await TryRecordAuditAsync(
            "RejectWithdrawal",
            "WithdrawalRequest",
            requestId.ToString(),
            $"Rejected withdrawal amount {request.Amount:N0}đ. Reason={requestDto.AdminNote}.",
            true);
    }
    return isSaved;
}

        private async Task TryRecordAuditAsync(
            string action,
            string targetType,
            string targetId,
            string details,
            bool success)
        {
            try
            {
                await _adminAuditService.RecordAsync(
                    action,
                    targetType,
                    targetId,
                    details,
                    success,
                    null);
            }
            catch (Exception exception)
            {
                _logger.LogWarning(
                    exception,
                    "Could not persist admin audit event {Action} for {TargetType} {TargetId}.",
                    action,
                    targetType,
                    targetId);
            }
        }
    }
}