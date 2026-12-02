using FluentAssertions;
using School.Payroll.Contracts.DTOs;
using School.Payroll.Domain.Entities;
using School.Payroll.Domain.Services;
using School.Payroll.Infrastructure.Services;
using Xunit;

namespace School.Payroll.Tests;

public class PayrollCalculatorTests
{
    [Fact]
    public void Calculate_Fixed30WithLateConversionAndAbsence_ComputesExactLopAndNetPay()
    {
        // Gross 30,000 -> Daily rate 1,000; 1 absent + 3 lates (1 half-day) = 1.5 LOP days = 1,500 LOP
        // Fixed deductions = 1,800 -> Net = 30,000 - 1,500 - 1,800 = 26,700
        var result = PayrollCalculator.Calculate(new PayrollCalculationInput(
            GrossSalary: 30_000m,
            FixedDeductions: 1_800m,
            DayBasis: "Fixed30",
            CalendarDays: 31,
            WorkingDays: 25,
            PresentDays: 23,
            LateCount: 3,
            LatesPerHalfDayDeduction: 3,
            HalfDays: 0,
            PaidLeaveDays: 1m,
            UnpaidLeaveDays: 0m,
            AbsentDays: 1,
            OnDutyDays: 0));

        result.LateConvertedHalfDays.Should().Be(1);
        result.TotalLopDays.Should().Be(1.5m);
        result.PayableDays.Should().Be(28.5m);
        result.DailyRate.Should().Be(1_000m);
        result.LopDeduction.Should().Be(1_500m);
        result.NetPayable.Should().Be(26_700m);
    }

    [Fact]
    public void Calculate_WorkingDaysBasis_UsesWorkingDaysDenominator()
    {
        // Gross 25,000 / 25 working days = 1,000/day; 2 unpaid leave days = 2,000 LOP -> Net 23,000
        var result = PayrollCalculator.Calculate(new PayrollCalculationInput(
            GrossSalary: 25_000m,
            FixedDeductions: 0m,
            DayBasis: "WorkingDays",
            CalendarDays: 30,
            WorkingDays: 25,
            PresentDays: 23,
            LateCount: 0,
            LatesPerHalfDayDeduction: 3,
            HalfDays: 0,
            PaidLeaveDays: 0m,
            UnpaidLeaveDays: 2m,
            AbsentDays: 0,
            OnDutyDays: 0));

        result.DailyRate.Should().Be(1_000m);
        result.LopDeduction.Should().Be(2_000m);
        result.NetPayable.Should().Be(23_000m);
    }

    [Fact]
    public void PayrollRun_FinalizeTwice_ThrowsInvalidOperationException()
    {
        var run = PayrollRun.CreateDraft(Guid.NewGuid(), 2026, 12, "CalendarDays");
        run.FinalizeRun(Guid.NewGuid());

        run.Status.Should().Be(PayrollRunStatus.Finalized);
        var act = () => run.FinalizeRun(Guid.NewGuid());
        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("en")]
    [InlineData("hi")]
    public void QuestPdfPayslipGenerator_GeneratesNonEmptyPdf(string lang)
    {
        var generator = new QuestPdfPayslipGenerator();
        var item = new PayrollLineItemDto(
            Guid.NewGuid(), Guid.NewGuid(), "Ramesh Sharma", "EMP-101", "Teacher",
            31, 25, 24, 1, 0, 0, 1m, 0m, 0, 0, 31m,
            20_000m, 8_000m, 2_000m, 30_000m, 967.74m, 0m, 1_800m, 0m, null, 28_200m);

        var bytes = generator.GeneratePayslipPdf(item, 2026, 12, "Vidyalaya Public School", lang);

        bytes.Should().NotBeEmpty();
        // PDF magic header %PDF
        bytes[0].Should().Be((byte)'%');
        bytes[1].Should().Be((byte)'P');
        bytes[2].Should().Be((byte)'D');
        bytes[3].Should().Be((byte)'F');
    }
}
