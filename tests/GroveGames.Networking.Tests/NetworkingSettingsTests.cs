namespace GroveGames.Networking.Tests;

public sealed class NetworkingSettingsTests
{
    [Fact]
    public void Constructor_ValidValues_KeepsThem()
    {
        var settings = new NetworkingSettings("https://example.test", 10f, 3, 1f);

        Assert.Equal("https://example.test", settings.HttpBaseAddress);
        Assert.Equal(10f, settings.HttpTimeoutSeconds);
        Assert.Equal(3, settings.HttpMaxAttempts);
        Assert.Equal(1f, settings.HttpRetryDelaySeconds);
    }

    [Fact]
    public void Constructor_EmptyBaseAddress_Throws()
    {
        Assert.Throws<ArgumentException>(() => new NetworkingSettings("", 10f, 3, 1f));
    }

    [Theory]
    [InlineData(0f, 3, 1f)]
    [InlineData(10f, 0, 1f)]
    [InlineData(10f, 3, -1f)]
    public void Constructor_ValueOutOfRange_Throws(float timeoutSeconds, int maxAttempts, float retryDelaySeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new NetworkingSettings("https://example.test", timeoutSeconds, maxAttempts, retryDelaySeconds));
    }
}
