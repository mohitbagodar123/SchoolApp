using FluentAssertions;
using School.Attendance.Domain.Entities;
using School.Attendance.Domain.Enums;
using School.Attendance.Domain.Services;
using School.Attendance.Application.Common;
using School.Tenancy.Contracts.DTOs;
using Xunit;

namespace School.Attendance.Tests;

public class StaffGeofenceAttendanceTests
{
    [Fact]
    public void GeofenceHelper_SameCoordinates_ReturnsZeroMeters()
    {
        var dist = GeofenceHelper.CalculateDistanceMeters(28.6139, 77.2090, 28.6139, 77.2090);
        dist.Should().Be(0);
    }

    [Fact]
    public void GeofenceHelper_NearbyAndFarCoordinates_ComputesExpectedDistance()
    {
        // ~111m north per 0.001 degree latitude
        var nearby = GeofenceHelper.CalculateDistanceMeters(28.6139, 77.2090, 28.6148, 77.2090);
        nearby.Should().BeInRange(90, 115);

        var far = GeofenceHelper.CalculateDistanceMeters(28.6139, 77.2090, 28.6200, 77.2090);
        far.Should().BeGreaterThan(500);
    }

    [Theory]
    [InlineData(8, 30, StaffAttendanceStatus.Present)]
    [InlineData(8, 45, StaffAttendanceStatus.Present)] // within 15-min grace
    [InlineData(8, 46, StaffAttendanceStatus.Late)]    // after grace
    [InlineData(11, 0, StaffAttendanceStatus.HalfDay)] // at half-day cutoff
    public void StaffAttendanceClassifier_ClassifiesArrivalCorrectly(int hour, int minute, StaffAttendanceStatus expected)
    {
        var settings = new StaffAttendanceSettingsDto(
            Guid.NewGuid(), 28.6139, 77.2090, 150, false,
            new TimeSpan(8, 30, 0), 15, new TimeSpan(11, 0, 0), 3,
            "CalendarDays", [DayOfWeek.Sunday]);

        // IST is UTC+05:30
        var localIst = new DateTimeOffset(2026, 12, 2, hour, minute, 0, TimeSpan.FromMinutes(330));
        var result = StaffAttendanceClassifier.ClassifyArrival(localIst, settings, "Asia/Kolkata");

        result.Should().Be(expected);
    }

    [Fact]
    public void StaffLeaveRequest_HalfDayOnSingleDate_ReturnsHalfDayCount()
    {
        var req = StaffLeaveRequest.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            new DateOnly(2026, 12, 5),
            new DateOnly(2026, 12, 5),
            StaffLeaveType.Casual,
            isHalfDay: true,
            "Doctor appointment",
            Guid.NewGuid());

        req.CalculateRequestedDays().Should().Be(0.5m);
    }
}
