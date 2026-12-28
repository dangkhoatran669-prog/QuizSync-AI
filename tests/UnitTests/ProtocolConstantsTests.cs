using QuizSync.Shared.Protocol;

namespace QuizSync.UnitTests;

public class ProtocolConstantsTests
{
    // TC01: Kiểm tra cổng TCP mặc định.
    [Fact]
    public void DefaultTcpPort_ShouldBe9121()
    {
        Assert.Equal(9121, ProtocolConstants.DefaultTcpPort);
    }

    // TC02: Kiểm tra cổng UDP mặc định.
    [Fact]
    public void DefaultUdpPort_ShouldBe9122()
    {
        Assert.Equal(9122, ProtocolConstants.DefaultUdpPort);
    }

    // TC03: Kiểm tra số lần gửi lại tối đa.
    [Fact]
    public void MaxAnswerRetries_ShouldBeTwo()
    {
        Assert.Equal(2, ProtocolConstants.MaxAnswerRetries);
    }

    // TC04: Kiểm tra khoảng thời gian gửi lại.
    [Fact]
    public void RetryDelayMs_ShouldBe250()
    {
        Assert.Equal(250, ProtocolConstants.RetryDelayMs);
    }
}