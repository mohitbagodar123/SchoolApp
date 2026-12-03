using School.Fees.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Fees.Domain.Entities;

/// <summary>
/// Term-wise fee template per grade/classroom (FEE-001).
/// </summary>
public class FeeStructure : TenantEntity
{
    private readonly List<FeeStructureItem> _items = [];

    protected FeeStructure() { }

    public Guid AcademicYearId { get; private set; }
    public Guid ClassRoomId { get; private set; }
    public string ClassName { get; private set; } = string.Empty;
    public string TermName { get; private set; } = string.Empty;
    public DateOnly DueDate { get; private set; }
    public string UpiVpa { get; private set; } = string.Empty;
    public int LateFeeGraceDays { get; private set; }
    public decimal LateFeeFlatAmount { get; private set; }
    public decimal LateFeePerDayAmount { get; private set; }
    public decimal? LateFeeMaxAmount { get; private set; }
    public bool IsActive { get; private set; } = true;

    public IReadOnlyCollection<FeeStructureItem> Items => _items.AsReadOnly();
    public decimal TotalAmount => _items.Sum(i => i.Amount);

    public static FeeStructure Create(
        Guid tenantId,
        Guid academicYearId,
        Guid classRoomId,
        string className,
        string termName,
        DateOnly dueDate,
        string upiVpa,
        IEnumerable<(string HeadName, FeeHeadCategory Category, decimal Amount, bool IsMandatory)> items,
        Guid? createdBy = null,
        int lateFeeGraceDays = 0,
        decimal lateFeeFlatAmount = 0m,
        decimal lateFeePerDayAmount = 0m,
        decimal? lateFeeMaxAmount = null)
    {
        if (string.IsNullOrWhiteSpace(termName))
        {
            throw new ArgumentException("Term name is required.", nameof(termName));
        }

        ValidateLateFeePolicy(lateFeeGraceDays, lateFeeFlatAmount, lateFeePerDayAmount, lateFeeMaxAmount);

        var now = DateTimeOffset.UtcNow;
        var structure = new FeeStructure
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            AcademicYearId = academicYearId,
            ClassRoomId = classRoomId,
            ClassName = string.IsNullOrWhiteSpace(className) ? "General" : className.Trim(),
            TermName = termName.Trim(),
            DueDate = dueDate,
            UpiVpa = string.IsNullOrWhiteSpace(upiVpa) ? "vidyalaya@upi" : upiVpa.Trim(),
            LateFeeGraceDays = lateFeeGraceDays,
            LateFeeFlatAmount = lateFeeFlatAmount,
            LateFeePerDayAmount = lateFeePerDayAmount,
            LateFeeMaxAmount = lateFeeMaxAmount,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };

        structure.SetItems(items);
        return structure;
    }

    public void Update(
        string termName,
        DateOnly dueDate,
        string upiVpa,
        bool isActive,
        IEnumerable<(string HeadName, FeeHeadCategory Category, decimal Amount, bool IsMandatory)> items,
        int lateFeeGraceDays = 0,
        decimal lateFeeFlatAmount = 0m,
        decimal lateFeePerDayAmount = 0m,
        decimal? lateFeeMaxAmount = null)
    {
        if (string.IsNullOrWhiteSpace(termName))
        {
            throw new ArgumentException("Term name is required.", nameof(termName));
        }

        ValidateLateFeePolicy(lateFeeGraceDays, lateFeeFlatAmount, lateFeePerDayAmount, lateFeeMaxAmount);

        TermName = termName.Trim();
        DueDate = dueDate;
        UpiVpa = string.IsNullOrWhiteSpace(upiVpa) ? "vidyalaya@upi" : upiVpa.Trim();
        LateFeeGraceDays = lateFeeGraceDays;
        LateFeeFlatAmount = lateFeeFlatAmount;
        LateFeePerDayAmount = lateFeePerDayAmount;
        LateFeeMaxAmount = lateFeeMaxAmount;
        IsActive = isActive;
        SetItems(items);
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    /// <summary>
    /// Computes the late fee accrued as of <paramref name="asOfDate"/> based on grace days, flat, per-day, and cap.
    /// </summary>
    public decimal CalculateLateFee(DateOnly asOfDate)
    {
        if (LateFeeFlatAmount <= 0m && LateFeePerDayAmount <= 0m)
        {
            return 0m;
        }

        var graceDeadline = DueDate.AddDays(LateFeeGraceDays);
        if (asOfDate <= graceDeadline)
        {
            return 0m;
        }

        var overdueDays = asOfDate.DayNumber - graceDeadline.DayNumber;
        var computed = LateFeeFlatAmount + (overdueDays * LateFeePerDayAmount);
        if (LateFeeMaxAmount.HasValue && computed > LateFeeMaxAmount.Value)
        {
            computed = LateFeeMaxAmount.Value;
        }

        return Math.Round(computed, 2, MidpointRounding.AwayFromZero);
    }

    private static void ValidateLateFeePolicy(
        int graceDays,
        decimal flatAmount,
        decimal perDayAmount,
        decimal? maxAmount)
    {
        if (graceDays < 0)
        {
            throw new ArgumentException("Late fee grace days cannot be negative.", nameof(graceDays));
        }
        if (flatAmount < 0m || perDayAmount < 0m)
        {
            throw new ArgumentException("Late fee amounts cannot be negative.");
        }
        if (maxAmount.HasValue && maxAmount.Value < 0m)
        {
            throw new ArgumentException("Late fee maximum cap cannot be negative.", nameof(maxAmount));
        }
    }

    public void Deactivate()
    {
        IsActive = false;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    private void SetItems(IEnumerable<(string HeadName, FeeHeadCategory Category, decimal Amount, bool IsMandatory)> items)
    {
        _items.Clear();
        foreach (var (headName, category, amount, isMandatory) in items)
        {
            if (string.IsNullOrWhiteSpace(headName))
            {
                throw new ArgumentException("Fee head name is required.", nameof(items));
            }
            if (amount <= 0)
            {
                throw new ArgumentException($"Fee head '{headName}' must have positive amount.", nameof(items));
            }
            _items.Add(new FeeStructureItem(headName.Trim(), category, amount, isMandatory));
        }

        if (_items.Count == 0)
        {
            throw new ArgumentException("At least one fee head item is required.", nameof(items));
        }
    }
}

public class FeeStructureItem
{
    protected FeeStructureItem() { }

    public FeeStructureItem(string headName, FeeHeadCategory category, decimal amount, bool isMandatory)
    {
        HeadName = headName;
        Category = category;
        Amount = amount;
        IsMandatory = isMandatory;
    }

    public string HeadName { get; private set; } = string.Empty;
    public FeeHeadCategory Category { get; private set; }
    public decimal Amount { get; private set; }
    public bool IsMandatory { get; private set; }
}
