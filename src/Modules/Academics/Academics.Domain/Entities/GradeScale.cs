using School.Academics.Domain.Enums;
using School.SharedKernel.Primitives;

namespace School.Academics.Domain.Entities;

public class GradeBand
{
    public decimal MinPercentage { get; set; }
    public decimal MaxPercentage { get; set; }
    public string GradeLabel { get; set; } = string.Empty;
    public decimal GradePoint { get; set; }
    public string? Description { get; set; }
}

public class GradeScale : TenantEntity
{
    private readonly List<GradeBand> _bands = [];

    protected GradeScale() { }

    public string Name { get; private set; } = string.Empty;
    public GradeScaleType Type { get; private set; } = GradeScaleType.Letter;
    public bool IsDefault { get; private set; }
    public IReadOnlyCollection<GradeBand> Bands => _bands.AsReadOnly();

    public static GradeScale Create(
        Guid tenantId,
        string name,
        GradeScaleType type,
        bool isDefault = false,
        List<GradeBand>? bands = null)
    {
        var scale = new GradeScale
        {
            Id = Guid.CreateVersion7(),
            TenantId = tenantId,
            Name = name.Trim(),
            Type = type,
            IsDefault = isDefault,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        if (bands != null && bands.Count > 0)
        {
            scale._bands.AddRange(bands);
        }
        else
        {
            // Default CBSE 9-point bands
            scale._bands.AddRange([
                new GradeBand { MinPercentage = 91m, MaxPercentage = 100m, GradeLabel = "A1", GradePoint = 10.0m, Description = "Outstanding" },
                new GradeBand { MinPercentage = 81m, MaxPercentage = 90.99m, GradeLabel = "A2", GradePoint = 9.0m, Description = "Excellent" },
                new GradeBand { MinPercentage = 71m, MaxPercentage = 80.99m, GradeLabel = "B1", GradePoint = 8.0m, Description = "Very Good" },
                new GradeBand { MinPercentage = 61m, MaxPercentage = 70.99m, GradeLabel = "B2", GradePoint = 7.0m, Description = "Good" },
                new GradeBand { MinPercentage = 51m, MaxPercentage = 60.99m, GradeLabel = "C1", GradePoint = 6.0m, Description = "Fair" },
                new GradeBand { MinPercentage = 41m, MaxPercentage = 50.99m, GradeLabel = "C2", GradePoint = 5.0m, Description = "Average" },
                new GradeBand { MinPercentage = 33m, MaxPercentage = 40.99m, GradeLabel = "D", GradePoint = 4.0m, Description = "Pass" },
                new GradeBand { MinPercentage = 21m, MaxPercentage = 32.99m, GradeLabel = "E1", GradePoint = 0.0m, Description = "Needs Improvement" },
                new GradeBand { MinPercentage = 0m, MaxPercentage = 20.99m, GradeLabel = "E2", GradePoint = 0.0m, Description = "Unsatisfactory" }
            ]);
        }

        return scale;
    }

    public (string GradeLabel, decimal GradePoint) GetGrade(decimal percentage)
    {
        var clamped = Math.Clamp(percentage, 0m, 100m);
        var match = _bands.FirstOrDefault(b => clamped >= b.MinPercentage && clamped <= b.MaxPercentage);
        if (match != null)
        {
            return (match.GradeLabel, match.GradePoint);
        }

        return percentage >= 33m ? ("Pass", 4.0m) : ("E", 0.0m);
    }
}
