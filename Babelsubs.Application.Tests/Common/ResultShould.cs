using Babelsubs.Application.Common;
using Xunit;

namespace Babelsubs.Application.Tests.Common;

public class ResultShould
{
    [Fact]
    public void InvokeOnlyTheSuccessHandlerAndReturnItsResult()
    {
        var result = Result<int>.Ok(42);
        var calls = 0;

        var matched = result.Match(
            value =>
            {
                calls++;
                return $"Value: {value}";
            },
            _ => throw new InvalidOperationException("The failure handler should not be called."));

        Assert.Equal("Value: 42", matched);
        Assert.Equal(1, calls);
    }

    [Fact]
    public void InvokeOnlyTheFailureHandlerAndReturnItsResult()
    {
        var error = new Error("Example.NotFound", "Example not found.", ErrorType.NotFound);
        var result = Result<int>.Fail(error);
        var calls = 0;

        var matched = result.Match(
            _ => throw new InvalidOperationException("The success handler should not be called."),
            failure =>
            {
                calls++;
                Assert.Same(error, failure);
                return failure.Code;
            });

        Assert.Equal("Example.NotFound", matched);
        Assert.Equal(1, calls);
    }
}
