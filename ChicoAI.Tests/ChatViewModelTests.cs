using ChicoAI.App.Models;
using ChicoAI.App.ViewModels;

namespace ChicoAI.Tests;

public sealed class ChatViewModelTests
{
    private readonly ControlledChatService _service = new();
    private readonly ChatViewModel _chat;

    public ChatViewModelTests() => _chat = new ChatViewModel(_service);

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    public void Send_WhenBlank_DoesNothing(string draft)
    {
        _chat.Draft = draft;

        _chat.SendCommand.Execute(null);

        Assert.Empty(_chat.Messages);
        Assert.Equal(0, _service.Requests);
    }

    [Fact]
    public async Task Send_AddsMessageThinksAndJoinsReplyPieces()
    {
        _chat.Draft = "  Oi, Chico!  ";

        Task sending = _chat.SendCommand.ExecuteAsync(null);

        ChatMessage sent = Assert.Single(_chat.Messages);
        Assert.Equal((MessageAuthor.User, "Oi, Chico!"), (sent.Author, sent.Text));
        Assert.Equal("", _chat.Draft);
        Assert.True(_chat.IsThinking);

        _service.Finish("Tudo ", "bem?");
        await sending;

        ChatMessage reply = _chat.Messages[1];
        Assert.Equal((MessageAuthor.Chico, "Tudo bem?"), (reply.Author, reply.Text));
        Assert.False(_chat.IsThinking);
    }

    [Fact]
    public async Task Send_WhileReplying_KeepsDraft()
    {
        _chat.Draft = "Primeira";
        Task sending = _chat.SendCommand.ExecuteAsync(null);
        _chat.Draft = "Segunda";

        await _chat.SendCommand.ExecuteAsync(null);

        Assert.Single(_chat.Messages);
        Assert.Equal("Segunda", _chat.Draft);
        Assert.True(_chat.SendCommand.CanExecute(null));

        _service.Finish("Pronto");
        await sending;

        Assert.Equal(1, _service.Requests);
    }

    [Fact]
    public void IsWriting_FollowsDraft()
    {
        Assert.False(_chat.IsWriting);
        _chat.Draft = "a";
        Assert.True(_chat.IsWriting);
        _chat.Draft = "";
        Assert.False(_chat.IsWriting);
    }
}
