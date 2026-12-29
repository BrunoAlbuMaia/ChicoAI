using ChicoAI.App.Models;

namespace ChicoAI.Tests;

public sealed class AppSettingsTests
{
    [Theory]
    [InlineData("http://127.0.0.1:8000", true)]
    [InlineData("http://localhost:8000", true)]
    [InlineData("https://api.exemplo.com", true)]
    [InlineData("https://exemplo.com/chico", true)]
    [InlineData("http://api.exemplo.com", false)]
    [InlineData("http://192.168.0.10:8000", false)]
    [InlineData("http://localhost.exemplo.com", false)]
    [InlineData("https://usuario:senha@api.exemplo.com", false)]
    [InlineData("https://api.exemplo.com?a=1", false)]
    [InlineData("ftp://api.exemplo.com", false)]
    [InlineData("api.exemplo.com", false)]
    [InlineData("https://", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidApiAddress_OnlyAcceptsSafeOnes(string? address, bool expected)
    {
        Assert.Equal(expected, AppSettings.IsValidApiAddress(address));
    }
}
