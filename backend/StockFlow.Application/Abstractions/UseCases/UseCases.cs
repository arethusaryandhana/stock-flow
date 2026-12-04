using StockFlow.Application.Models;

namespace StockFlow.Application.Abstractions.UseCases;

public interface IAuthUseCase
{
    Task<UseCaseResult<SessionResponse>> GetProfileAsync(
        CancellationToken cancellationToken = default);

    /// <param name="clientKey">Identifies the caller for per-client lockout, normally its IP address.</param>
    Task<UseCaseResult<LoginResponse>> LoginAsync(
        LoginRequest request,
        string? clientKey,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<SessionResponse>> UpdateProfileAsync(
        UpdateAccountProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<PasswordResetRequestResponse>> RequestPasswordResetAsync(
        ForgotPasswordRequest request,
        bool exposeResetToken,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<MessageResponse>> ResetPasswordAsync(
        ResetPasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<MessageResponse>> ChangePasswordAsync(
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<MessageResponse>> RevokeAllSessionsAsync(
        CancellationToken cancellationToken = default);
}

public interface IDashboardUseCase
{
    Task<DashboardResponse> GetAsync(CancellationToken cancellationToken = default);

    Task<DashboardActivityResponse> GetActivityAsync(
        string? timeZone,
        CancellationToken cancellationToken = default);
}

public interface IProductUseCase
{
    Task<PagedResponse<ProductResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        string? status = null,
        Guid? categoryId = null,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<ProductResponse>> CreateAsync(
        ProductRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<ProductResponse>> UpdateAsync(
        Guid id,
        ProductRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<ProductResponse>> UpdateReorderLevelAsync(
        Guid id,
        ProductReorderLevelRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult> SetActiveAsync(
        Guid id,
        bool active,
        CancellationToken cancellationToken = default);
}

public interface IInventorySettingsUseCase
{
    Task<InventorySettingsResponse> GetAsync(CancellationToken cancellationToken = default);

    Task<UseCaseResult<InventorySettingsResponse>> UpdateAsync(
        InventorySettingsRequest request,
        CancellationToken cancellationToken = default);
}

public interface ICompanyProfileUseCase
{
    Task<CompanyProfileResponse> GetAsync(CancellationToken cancellationToken = default);

    Task<UseCaseResult<CompanyProfileResponse>> UpdateAsync(
        CompanyProfileRequest request,
        CancellationToken cancellationToken = default);
}

public interface IUserManagementUseCase
{
    Task<PagedResponse<ManagedUserResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        string? role = null,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RoleOptionResponse>> GetRolesAsync(CancellationToken cancellationToken = default);

    Task<UseCaseResult<ManagedUserResponse>> CreateAsync(
        ManagedUserRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<ManagedUserResponse>> UpdateAsync(
        Guid id,
        ManagedUserRequest request,
        Guid actorId,
        CancellationToken cancellationToken = default);
}

public interface ICategoryUseCase
{
    Task<PagedResponse<CategoryResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<CategoryResponse>> CreateAsync(
        CategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<CategoryResponse>> UpdateAsync(
        Guid id,
        CategoryRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult> SetActiveAsync(
        Guid id,
        bool active,
        CancellationToken cancellationToken = default);
}

public interface IInventoryUseCase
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

    Task<UseCaseResult<StockAdjustmentResponse>> CreateAdjustmentAsync(
        StockAdjustmentRequest request,
        Guid createdById,
        CancellationToken cancellationToken = default);
}

public interface IPurchasingUseCase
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

    Task<UseCaseResult<PurchaseOrderResponse>> CreatePurchaseOrderAsync(
        PurchaseOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<PurchaseOrderResponse>> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken = default);

    Task<PagedResponse<GoodsReceiptResponse>> GetGoodsReceiptsAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<GoodsReceiptResponse>> CreateGoodsReceiptAsync(
        GoodsReceiptRequest request,
        Guid receivedById,
        CancellationToken cancellationToken = default);
}

public interface ISalesUseCase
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

    Task<UseCaseResult<SalesOrderResponse>> CreateSalesOrderAsync(
        SalesOrderRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<SalesOrderResponse>> UpdateStatusAsync(
        Guid id,
        string status,
        Guid updatedById,
        CancellationToken cancellationToken = default);
}

public interface ISupplierUseCase
{
    Task<PagedResponse<SupplierResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<SupplierResponse>> CreateAsync(
        MasterDataRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<SupplierResponse>> UpdateAsync(
        Guid id,
        MasterDataRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult> SetActiveAsync(
        Guid id,
        bool active,
        CancellationToken cancellationToken = default);
}

public interface ICustomerUseCase
{
    Task<PagedResponse<CustomerResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<CustomerResponse>> CreateAsync(
        MasterDataRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<CustomerResponse>> UpdateAsync(
        Guid id,
        MasterDataRequest request,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult> SetActiveAsync(
        Guid id,
        bool active,
        CancellationToken cancellationToken = default);
}

public interface IReportExportUseCase
{
    Task<ReportExportPageResponse> GetAllAsync(
        Guid requestedById,
        int page,
        int pageSize,
        string? status = null,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<ReportExportResponse>> RequestAsync(
        ReportExportRequest request,
        Guid requestedById,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<ReportDownloadResponse>> GetDownloadAsync(
        Guid id,
        Guid requestedById,
        string reportStoragePath,
        CancellationToken cancellationToken = default);

    Task ProcessNextAsync(string reportStoragePath, CancellationToken cancellationToken = default);
}

public interface INotificationUseCase
{
    Task<UseCaseResult<NotificationPreferencesResponse>> GetPreferencesAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult<NotificationPreferencesResponse>> UpdatePreferencesAsync(
        Guid userId,
        NotificationPreferencesRequest request,
        CancellationToken cancellationToken = default);

    Task<NotificationPageResponse> GetAllAsync(
        Guid userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult> MarkReadAsync(
        Guid id,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<UseCaseResult> MarkAllReadAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task ProcessLowStockAsync(CancellationToken cancellationToken = default);
}

public interface IAuditLogUseCase
{
    Task<PagedResponse<AuditLogResponse>> GetAllAsync(
        int page,
        int pageSize,
        string? search = null,
        string? entityType = null,
        string? action = null,
        CancellationToken cancellationToken = default);
}
