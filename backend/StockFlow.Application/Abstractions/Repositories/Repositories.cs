using StockFlow.Application.Models;
using StockFlow.Core;

namespace StockFlow.Application.Abstractions.Repositories;

public interface IUserRepository
{
    Task<User?> GetActiveByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task<DateTime?> GetClientLockoutEndAsync(Guid userId, string clientKey, CancellationToken cancellationToken = default);

    Task RecordFailedLoginAsync(Guid userId, string clientKey, CancellationToken cancellationToken = default);

    Task ResetFailedLoginsAsync(Guid userId, string clientKey, CancellationToken cancellationToken = default);

    Task<User?> GetActiveByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsForOtherUserAsync(
        string email,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<PasswordResetToken?> GetPasswordResetTokenAsync(string tokenHash, CancellationToken cancellationToken = default);

    Task<bool> ConsumePasswordResetTokenAsync(
        Guid tokenId,
        string newPasswordHash,
        CancellationToken cancellationToken = default);

    Task InvalidatePasswordResetTokensAsync(Guid userId, CancellationToken cancellationToken = default);

    Task AddPasswordResetTokenAsync(PasswordResetToken token, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IDashboardRepository
{
    Task<DashboardResponse> GetAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Inbound and outbound quantities per calendar day in <paramref name="ianaTimeZone"/>, for movements
    /// at or after <paramref name="fromUtc"/>. Days without movements are left out.
    /// </summary>
    Task<IReadOnlyList<DashboardActivityDayResponse>> GetDailyMovementTotalsAsync(
        DateTime fromUtc,
        string ianaTimeZone,
        CancellationToken cancellationToken = default);
}

public interface IProductRepository
{
    Task<PagedResponse<ProductResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        string? status = null,
        Guid? categoryId = null,
        CancellationToken cancellationToken = default);

    Task<ProductResponse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Product?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsBySkuAsync(string sku, CancellationToken cancellationToken = default);

    Task<bool> ExistsBySkuExceptAsync(
        string sku,
        Guid id,
        CancellationToken cancellationToken = default);

    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IInventorySettingsRepository
{
    Task<InventorySettingsResponse> GetAsync(CancellationToken cancellationToken = default);

    Task<InventorySettingsResponse> UpdateAsync(
        InventorySettingsRequest request,
        CancellationToken cancellationToken = default);
}

public interface ICompanyProfileRepository
{
    Task<CompanyProfileResponse> GetAsync(CancellationToken cancellationToken = default);

    Task<CompanyProfileResponse> UpdateAsync(
        CompanyProfileRequest request,
        CancellationToken cancellationToken = default);
}

public interface IUserManagementRepository
{
    Task<PagedResponse<ManagedUserResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        string? role = null,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleOptionResponse>> GetRolesAsync(CancellationToken cancellationToken = default);

    Task<User?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Role?> FindRoleAsync(string name, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(string email, Guid? exceptId = null, CancellationToken cancellationToken = default);

    Task<bool> SaveChangesPreservingActiveAdminAsync(
        Guid changingUserId,
        Action applyChanges,
        CancellationToken cancellationToken = default);

    Task AddAsync(User user, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICategoryRepository
{
    Task<PagedResponse<CategoryResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Category category, CancellationToken cancellationToken = default);

    Task<Category?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(
        string name,
        Guid? exceptId = null,
        CancellationToken cancellationToken = default);

    Task<bool> ExistsActiveAsync(Guid id, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IInventoryRepository
{
    Task<StockMovementPageResponse> GetMovementsAsync(
        int page,
        int pageSize,
        string? search = null,
        string? type = null,
        int? periodDays = null,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<StockAdjustmentResponse>> GetAdjustmentsAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<StockAdjustmentCreationResult> CreateAdjustmentAsync(
        StockAdjustmentRequest request,
        Guid createdById,
        CancellationToken cancellationToken = default);
}

public enum StockAdjustmentCreationStatus
{
    Created,
    ProductNotFound,
    ProductInactive,
    NegativeBalance,
    QuantityOutOfRange,
    AlreadyProcessed,
    IdempotencyKeyConflict
}

public sealed record StockAdjustmentCreationResult(
    StockAdjustmentCreationStatus Status,
    StockAdjustmentResponse? Data = null);

public interface IPurchasingRepository
{
    Task<PagedResponse<ReorderCandidateResponse>> GetReorderCandidatesAsync(
        int page, int pageSize, Guid? productId, CancellationToken cancellationToken);

    Task<PurchaseOrderPageResponse> GetPurchaseOrdersAsync(
        int page,
        int pageSize,
        string? search = null,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderResponse?> GetPurchaseOrderAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task<PurchaseOrderStatusUpdateStatus> UpdatePurchaseOrderStatusAsync(
        Guid id,
        PurchaseOrderStatus nextStatus,
        CancellationToken cancellationToken = default);

    Task AddPurchaseOrderAsync(
        PurchaseOrder purchaseOrder,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<GoodsReceiptResponse>> GetGoodsReceiptsAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<GoodsReceiptCreationResult> CreateGoodsReceiptAsync(
        GoodsReceiptRequest request,
        Guid receivedById,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public enum PurchaseOrderStatusUpdateStatus
{
    Updated,
    NotFound,
    InvalidTransition
}

public enum GoodsReceiptCreationStatus
{
    Created,
    PurchaseOrderNotFound,
    InvalidPurchaseOrderState,
    InvalidItems,
    QuantityExceedsOutstanding,
    ProductNotFound,
    ProductInactive,
    QuantityOutOfRange,
    AlreadyProcessed,
    IdempotencyKeyConflict
}

public sealed record GoodsReceiptCreationResult(
    GoodsReceiptCreationStatus Status,
    GoodsReceiptResponse? Data = null);

public interface ISalesRepository
{
    Task<SalesOrderPageResponse> GetSalesOrdersAsync(
        int page,
        int pageSize,
        string? search = null,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<SalesOrderResponse?> GetSalesOrderAsync(
        Guid id,
        CancellationToken cancellationToken = default);

    Task AddSalesOrderAsync(
        SalesOrder salesOrder,
        CancellationToken cancellationToken = default);

    Task<SalesOrderStatusUpdateResult> UpdateStatusAsync(
        Guid id,
        SalesOrderStatus nextStatus,
        Guid updatedById,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public enum SalesOrderStatusUpdateStatus
{
    Updated,
    SalesOrderNotFound,
    InvalidTransition,
    ProductNotFound,
    ProductInactive,
    InsufficientStock,
    StockOutOfRange
}

public sealed record SalesOrderStatusUpdateResult(
    SalesOrderStatusUpdateStatus Status,
    SalesOrderResponse? Data = null,
    IReadOnlyList<string>? InsufficientProducts = null);

public interface ISupplierRepository
{
    Task<PagedResponse<SupplierResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default);

    Task<Supplier?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string code,
        Guid? exceptId = null,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface ICustomerRepository
{
    Task<PagedResponse<CustomerResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task AddAsync(Customer customer, CancellationToken cancellationToken = default);

    Task<Customer?> FindAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(
        string code,
        Guid? exceptId = null,
        CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IReportExportRepository
{
    Task<ReportExportPageResponse> GetAllAsync(
        Guid requestedById,
        int page,
        int pageSize,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<ReportExportJob?> GetAsync(
        Guid id,
        Guid requestedById,
        CancellationToken cancellationToken = default);

    Task<ReportExportCreationResult> CreateAsync(
        ReportExportJob job,
        CancellationToken cancellationToken = default);

    Task<ReportExportJob?> ClaimNextAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ReportProductRow>> GetProductRowsAsync(
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> RenewLeaseAsync(Guid jobId, Guid leaseToken, CancellationToken cancellationToken = default);

    Task<ReportCompanyProfile> GetCompanyProfileAsync(CancellationToken cancellationToken = default);

    Task<bool> CompleteAsync(
        ReportExportJob job,
        string filePath,
        long fileSize,
        CancellationToken cancellationToken = default);

    Task<bool> FailAsync(
        ReportExportJob job,
        string errorMessage,
        CancellationToken cancellationToken = default);
}

public enum ReportExportCreationStatus
{
    Created,
    ActiveJobAlreadyExists
}

public sealed record ReportExportCreationResult(
    ReportExportCreationStatus Status,
    ReportExportResponse? Data = null);

public interface INotificationRepository
{
    Task<NotificationPreferencesResponse?> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<NotificationPreferencesResponse?> UpdatePreferencesAsync(
        Guid userId,
        NotificationPreferencesRequest request,
        CancellationToken cancellationToken = default);

    Task<NotificationPageResponse> GetAllAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<bool> MarkReadAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task MarkAllReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task CreateLowStockNotificationsAsync(CancellationToken cancellationToken = default);
}

public interface IAuditLogRepository
{
    Task<PagedResponse<AuditLogResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        string? entityType = null,
        string? action = null,
        CancellationToken cancellationToken = default);
}
