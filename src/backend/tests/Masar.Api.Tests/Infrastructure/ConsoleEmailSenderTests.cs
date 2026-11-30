using FluentAssertions;
using Masar.Infrastructure.Email;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NSubstitute;
using Xunit;

namespace Masar.Api.Tests.Infrastructure;

public class ConsoleEmailSenderTests
{
    [Fact]
    public async Task SendVerificationEmailAsync_OutsideDevelopment_DoesNotLogTokenOrEmail()
    {
        var logger = Substitute.For<ILogger<ConsoleEmailSender>>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Production"
            })
            .Build();
        var sender = new ConsoleEmailSender(logger, config);

        await sender.SendVerificationEmailAsync("student@suez.edu.eg", "secret-token-123");

        logger.Received(1).Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(state =>
                !state.ToString()!.Contains("secret-token-123")
                && !state.ToString()!.Contains("student@suez.edu.eg")),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task SendVerificationEmailAsync_InDevelopment_LogsVerificationLink()
    {
        var logger = Substitute.For<ILogger<ConsoleEmailSender>>();
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ASPNETCORE_ENVIRONMENT"] = "Development"
            })
            .Build();
        var sender = new ConsoleEmailSender(logger, config);

        await sender.SendVerificationEmailAsync("student@suez.edu.eg", "dev-token-123");

        logger.Received(1).Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(state => state.ToString()!.Contains("dev-token-123")),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }
}
