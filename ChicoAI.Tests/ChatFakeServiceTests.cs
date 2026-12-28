using ChicoAI.App.Services;

namespace ChicoAI.Tests;

public sealed class ChatFakeServiceTests
{
    [Fact]
    public async Task Reply_ArrivesInPieces_AndSaysItIsAnExample()
    {
        var pieces = new List<string>();

        await foreach (string piece in new ChatFakeService().ReplyAsync([], CancellationToken.None))
        {
            pieces.Add(piece);
        }

        Assert.True(pieces.Count > 1);
        Assert.Contains("exemplo", string.Concat(pieces));
    }
}
