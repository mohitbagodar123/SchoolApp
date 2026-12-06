namespace School.Fees.Contracts;

public record MonthlyFeeCollectionDto(
    int Year,
    int Month,
    decimal TotalCollected);

public interface IFeeCollectionAnalyticsService
{
    Task<List<MonthlyFeeCollectionDto>> GetMonthlyCollectionsAsync(
        Guid tenantId,
        DateOnly fromMonth,
        DateOnly toMonth,
        CancellationToken cancellationToken = default);
}
