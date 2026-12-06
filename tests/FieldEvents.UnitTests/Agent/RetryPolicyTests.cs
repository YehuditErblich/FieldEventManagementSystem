using FieldEvents.Agent.Delivery;
using Shouldly;

namespace FieldEvents.UnitTests.Agent;

public sealed class RetryPolicyTests
{
    [Theory]
    [InlineData(1, 5)]
    [InlineData(2, 10)]
    [InlineData(3, 20)]
    [InlineData(4, 40)]
    public void NextDelay_EarlyAttempts_DoublesEachTime(int attemptCount, int expectedSeconds) =>
        RetryPolicy.NextDelay(attemptCount).ShouldBe(TimeSpan.FromSeconds(expectedSeconds));

    [Theory]
    [InlineData(8)]
    [InlineData(50)]
    [InlineData(int.MaxValue)]
    public void NextDelay_ManyAttempts_StaysAtCap(int attemptCount) =>
        RetryPolicy.NextDelay(attemptCount).ShouldBe(RetryPolicy.MaxDelay);
}
