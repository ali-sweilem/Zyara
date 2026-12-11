using MailKit.Security;
using Xunit;
using Zyara.Services.Features.Identity;

namespace Zyara.Tests;

public class SmtpEmailSenderTests
{
    [Theory]
    [InlineData(465, SecureSocketOptions.SslOnConnect)]
    [InlineData(25, SecureSocketOptions.None)]
    [InlineData(587, SecureSocketOptions.StartTls)]
    [InlineData(2525, SecureSocketOptions.StartTls)]
    public void ResolveSocketOptions_returns_expected_option_for_port(int port, SecureSocketOptions expected)
    {
        Assert.Equal(expected, SmtpEmailSender.ResolveSocketOptions(port));
    }
}

