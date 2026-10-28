using FluentAssertions;
using NetArchTest.Rules;
using School.SharedKernel.Primitives;
using Xunit;

namespace School.Architecture.Tests;

public class SharedKernelTests
{
    [Fact]
    public void SharedKernel_ShouldNotDependOn_HostApiOrWorker()
    {
        var result = Types.InAssembly(typeof(Result).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny("School.Host.Api", "School.Host.Worker")
            .GetResult();

        result.IsSuccessful.Should().BeTrue("SharedKernel must remain pure and free from Host dependencies");
    }

    [Fact]
    public void Result_Success_ShouldHaveIsSuccessTrue()
    {
        var result = Result.Success();
        result.IsSuccess.Should().BeTrue();
        result.IsFailure.Should().BeFalse();
        result.Error.Should().Be(Error.None);
    }
}
