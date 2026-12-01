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
        Guid? createdBy = null)
    {
        if (string.IsNullOrWhiteSpace(termName))
        {
            throw new ArgumentException("Term name is required.", nameof(termName));
        }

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
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };

        foreach (var (headName, category, amount, isMandatory) in items)
        {
            if (amount <= 0)
            {
                throw new ArgumentException($"Fee head '{headName}' must have positive amount.", nameof(items));
            }
            structure._items.Add(new FeeStructureItem(headName.Trim(), category, amount, isMandatory));
        }

        if (structure._items.Count == 0)
        {
            throw new ArgumentException("At least one fee head item is required.", nameof(items));
        }

        return structure;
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
