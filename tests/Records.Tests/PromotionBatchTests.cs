using FluentAssertions;
using School.Records.Domain.Entities;
using School.Records.Infrastructure.Services;
using Xunit;

namespace School.Records.Tests;

public class PromotionBatchTests
{
    [Fact]
    public void PromotionBatch_ExecuteTwice_ThrowsInvalidOperationException()
    {
        var batch = PromotionBatch.CreateDraft(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            Guid.NewGuid(),
            RollNumberStrategy.MeritOrder);

        batch.MarkExecuted(Guid.NewGuid());
        batch.Status.Should().Be(PromotionBatchStatus.Executed);

        var act = () => batch.MarkExecuted(Guid.NewGuid());
        act.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData("en")]
    [InlineData("hi")]
    public void TransferCertificatePdfGenerator_GeneratesValidPdf(string lang)
    {
        var gen = new TransferCertificatePdfGenerator();
        var bytes = gen.GenerateTransferCertificatePdf(
            "Vidyalaya Public School",
            "Ananya Verma",
            "ADM-2024-001",
            new DateOnly(2011, 5, 14),
            "Class 10",
            "Course Completed",
            new DateOnly(2026, 4, 1),
            lang);

        bytes.Should().NotBeEmpty();
        bytes[0].Should().Be((byte)'%');
        bytes[1].Should().Be((byte)'P');
        bytes[2].Should().Be((byte)'D');
        bytes[3].Should().Be((byte)'F');
    }
}
