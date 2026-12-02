using School.SharedKernel.Primitives;

namespace School.Payroll.Domain.Entities;

public class StaffSalaryStructure : TenantEntity
{
    protected StaffSalaryStructure() { }

    public Guid StaffId { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }
    public decimal BasicSalary { get; private set; }
    public decimal HraAmount { get; private set; }
    public decimal OtherAllowances { get; private set; }
    public decimal PfDeduction { get; private set; }
    public decimal ProfessionalTax { get; private set; }
    public decimal TdsDeduction { get; private set; }
    public decimal OtherDeductions { get; private set; }
    public string? BankAccountLast4 { get; private set; }
    public string? IfscCode { get; private set; }
    public bool IsActive { get; private set; } = true;

    public decimal GrossSalary => BasicSalary + HraAmount + OtherAllowances;
    public decimal TotalFixedDeductions => PfDeduction + ProfessionalTax + TdsDeduction + OtherDeductions;

    public static StaffSalaryStructure Create(
        Guid tenantId,
        Guid staffId,
        DateOnly effectiveFrom,
        decimal basicSalary,
        decimal hraAmount,
        decimal otherAllowances,
        decimal pfDeduction,
        decimal professionalTax,
        decimal tdsDeduction,
        decimal otherDeductions,
        string? bankAccountLast4 = null,
        string? ifscCode = null,
        Guid? createdBy = null)
    {
        if (basicSalary < 0 || hraAmount < 0 || otherAllowances < 0 ||
            pfDeduction < 0 || professionalTax < 0 || tdsDeduction < 0 || otherDeductions < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(basicSalary), "Salary components and deductions cannot be negative.");
        }

        var now = DateTimeOffset.UtcNow;
        return new StaffSalaryStructure
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            StaffId = staffId,
            EffectiveFrom = effectiveFrom,
            BasicSalary = basicSalary,
            HraAmount = hraAmount,
            OtherAllowances = otherAllowances,
            PfDeduction = pfDeduction,
            ProfessionalTax = professionalTax,
            TdsDeduction = tdsDeduction,
            OtherDeductions = otherDeductions,
            BankAccountLast4 = string.IsNullOrWhiteSpace(bankAccountLast4) ? null : bankAccountLast4.Trim(),
            IfscCode = string.IsNullOrWhiteSpace(ifscCode) ? null : ifscCode.Trim().ToUpperInvariant(),
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
            CreatedBy = createdBy
        };
    }

    public void Update(
        DateOnly effectiveFrom,
        decimal basicSalary,
        decimal hraAmount,
        decimal otherAllowances,
        decimal pfDeduction,
        decimal professionalTax,
        decimal tdsDeduction,
        decimal otherDeductions,
        string? bankAccountLast4,
        string? ifscCode)
    {
        if (basicSalary < 0 || hraAmount < 0 || otherAllowances < 0 ||
            pfDeduction < 0 || professionalTax < 0 || tdsDeduction < 0 || otherDeductions < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(basicSalary), "Salary components and deductions cannot be negative.");
        }

        EffectiveFrom = effectiveFrom;
        BasicSalary = basicSalary;
        HraAmount = hraAmount;
        OtherAllowances = otherAllowances;
        PfDeduction = pfDeduction;
        ProfessionalTax = professionalTax;
        TdsDeduction = tdsDeduction;
        OtherDeductions = otherDeductions;
        BankAccountLast4 = string.IsNullOrWhiteSpace(bankAccountLast4) ? null : bankAccountLast4.Trim();
        IfscCode = string.IsNullOrWhiteSpace(ifscCode) ? null : ifscCode.Trim().ToUpperInvariant();
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}
