using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class WindowsSecretProtectorTests
{
    private readonly WindowsSecretProtector _protector = new();

    [Theory]
    [InlineData("")]
    [InlineData("um-token-bem-comprido-de-teste-123456")]
    public void ProtectAndUnprotect_ReturnsTheSecret(string secret)
    {
        Assert.Equal(secret, _protector.Unprotect(_protector.Protect(secret)));
    }

    [Fact]
    public void Protect_HidesTheSecret()
    {
        string hidden = _protector.Protect("segredo");

        Assert.NotEmpty(hidden);
        Assert.DoesNotContain("segredo", hidden);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("isto não é base64")]
    [InlineData("AAAA")]
    public void Unprotect_Unreadable_ReturnsEmpty(string? hidden)
    {
        Assert.Equal("", _protector.Unprotect(hidden));
    }
}
