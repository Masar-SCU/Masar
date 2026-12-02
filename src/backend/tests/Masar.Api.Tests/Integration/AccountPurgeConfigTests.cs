using FluentAssertions;
using Masar.Infrastructure.BackgroundJobs;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace Masar.Api.Tests.Integration;

public class AccountPurgeConfigTests
{
    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-00:05:00")]
    [InlineData("2.00:00:00")]
    public void Startup_WithInvalidPurgeInterval_FailsImmediatelyWithClearError(string interval)
    {
        using var factory = new MasarApiFactory();
        using var misconfigured = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("AccountPurge:Enabled", "true");
            builder.UseSetting("AccountPurge:Interval", interval);
        });

        var act = () => misconfigured.CreateClient();

        act.Should().Throw<Exception>()
            .Where(ex => ex.ToString().Contains("AccountPurge:Interval must be greater than zero"));
    }

    [Fact]
    public void Startup_WithInvalidIntervalButJobDisabled_Starts()
    {
        using var factory = new MasarApiFactory();
        using var disabled = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("AccountPurge:Interval", "00:00:00"));

        var act = () => disabled.CreateClient().Dispose();

        act.Should().NotThrow();
    }

    [Theory]
    [InlineData("00:00:00", false)]
    [InlineData("00:00:01", true)]
    [InlineData("06:00:00", true)]
    [InlineData("1.00:00:00", true)]
    [InlineData("1.00:00:01", false)]
    public void HasValidInterval_AcceptsOnlyPositiveIntervalsUpToOneDay(string interval, bool expected)
    {
        new AccountPurgeOptions { Interval = TimeSpan.Parse(interval) }.HasValidInterval.Should().Be(expected);
    }
}
