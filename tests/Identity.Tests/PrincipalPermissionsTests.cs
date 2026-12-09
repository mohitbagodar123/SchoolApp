using FluentAssertions;
using School.Identity.Contracts;
using Xunit;

namespace School.Identity.Tests;

public class PrincipalPermissionsTests
{
    [Theory]
    [InlineData(Permissions.StudentsRead)]
    [InlineData(Permissions.StudentsWrite)]
    [InlineData(Permissions.CertificatesIssue)]
    [InlineData(Permissions.ReportCardsRead)]
    [InlineData(Permissions.SchoolManage)]
    public void PrincipalRole_ShouldBeGrantedStudentAndCertificatePermissions(string permission)
    {
        Permissions.IsGranted("Principal", permission).Should().BeTrue();
    }

    [Theory]
    [InlineData(Permissions.FeesManage)]
    [InlineData(Permissions.FeesRead)]
    [InlineData(Permissions.FeesPay)]
    public void PrincipalRole_ShouldBeGrantedFeesPermissions(string permission)
    {
        Permissions.IsGranted("Principal", permission).Should().BeTrue();
    }
}
