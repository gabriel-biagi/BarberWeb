using System.Text.Json;
using BarberWeb.Application.Common;

namespace BarberWeb.Application.Tests.Common;

public class TimeOnlyJsonConverterTests
{
    private static readonly JsonSerializerOptions Options = new()
    {
        Converters = { new TimeOnlyJsonConverter() }
    };

    private sealed record Payload(TimeOnly? StartTime);

    [Theory]
    [InlineData("\"20:00\"", 20, 0, 0)]
    [InlineData("\"09:30\"", 9, 30, 0)]
    [InlineData("\"20:00:15\"", 20, 0, 15)]
    public void Read_ShouldAcceptHoursMinutesWithOrWithoutSeconds(string json, int hour, int minute, int second)
    {
        var time = JsonSerializer.Deserialize<TimeOnly>(json, Options);

        Assert.Equal(new TimeOnly(hour, minute, second), time);
    }

    [Fact]
    public void Read_ShouldWorkForNullableProperties()
    {
        var payload = JsonSerializer.Deserialize<Payload>("{\"StartTime\":\"20:00\"}", Options);

        Assert.Equal(new TimeOnly(20, 0), payload!.StartTime);
    }

    [Theory]
    [InlineData("\"25:00\"")]
    [InlineData("\"8h\"")]
    [InlineData("\"9:30\"")]
    [InlineData("1200")]
    public void Read_WithInvalidValue_ShouldThrowJsonException(string json)
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<TimeOnly>(json, Options));
    }

    [Fact]
    public void Write_ShouldKeepSeconds()
    {
        var json = JsonSerializer.Serialize(new TimeOnly(10, 0), Options);

        Assert.Equal("\"10:00:00\"", json);
    }
}
