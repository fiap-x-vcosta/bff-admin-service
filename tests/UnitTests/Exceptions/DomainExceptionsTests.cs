using Domain.Exceptions;

namespace UnitTests.Exceptions;

public sealed class DomainExceptionsTests
{
    [Fact]
    public void BusinessRuleException_KeepsMessage()
    {
        var ex = new BusinessRuleException("regra");

        Assert.Equal("regra", ex.Message);
    }

    [Fact]
    public void DomainNotFoundException_KeepsMessage()
    {
        var ex = new DomainNotFoundException("sumiu");

        Assert.Equal("sumiu", ex.Message);
    }

    [Fact]
    public void DownstreamUnavailableException_KeepsMessage()
    {
        var ex = new DownstreamUnavailableException("fora");

        Assert.Equal("fora", ex.Message);
    }
}
