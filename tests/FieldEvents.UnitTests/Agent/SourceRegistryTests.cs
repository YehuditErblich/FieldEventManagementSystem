using FieldEvents.Agent.Sources;
using FieldEvents.Hosting;
using Microsoft.Extensions.Options;
using Shouldly;

namespace FieldEvents.UnitTests.Agent;

public sealed class SourceRegistryTests
{
    private static readonly SourceRegistry Registry = new(Options.Create(new SourcesOptions
    {
        Registered = new()
        {
            ["sensor-gateway"] = new() { KeyHash = Convert.ToBase64String(ApiKeys.Hash("sensor-key")) },
            ["alarm-system"] = new()
            {
                KeyHash = Convert.ToBase64String(ApiKeys.Hash("alarm-key")),
                FieldMapping = new() { ["Title"] = "$.alarm.name" },
            },
        },
    }));

    [Theory]
    [InlineData("sensor-key", "sensor-gateway")]
    [InlineData("alarm-key", "alarm-system")]
    public void FindSourceByKey_RegisteredKey_ReturnsItsSource(string key, string expectedSource) =>
        Registry.FindSourceByKey(key).ShouldBe(expectedSource);

    [Theory]
    [InlineData("")]
    [InlineData("unknown-key")]
    [InlineData("sensor-key ")]
    public void FindSourceByKey_UnknownKey_ReturnsNull(string key) =>
        Registry.FindSourceByKey(key).ShouldBeNull();

    [Fact]
    public void AdapterFor_SourceWithoutMapping_UsesDirectFormat() =>
        Registry.AdapterFor("sensor-gateway").ShouldBeOfType<DirectFormatAdapter>();

    [Fact]
    public void AdapterFor_SourceWithMapping_UsesFieldMapping() =>
        Registry.AdapterFor("alarm-system").ShouldBeOfType<FieldMappingAdapter>();
}
