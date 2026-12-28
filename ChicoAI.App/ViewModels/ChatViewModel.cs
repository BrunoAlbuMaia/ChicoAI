using System.Collections.ObjectModel;
using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda a conversa e o texto que está sendo escrito.</summary>
public sealed partial class ChatViewModel(IChatService chatService) : ObservableObject
{
    private bool _isReplying;

    /// <summary>A conversa, da mensagem mais antiga para a mais nova. Vive só na memória.</summary>
    public ObservableCollection<ChatMessage> Messages { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWriting))]
    public partial string Draft { get; set; } = "";

    /// <summary>Verdadeiro com algum texto no campo.</summary>
    public bool IsWriting => Draft.Length > 0;

    /// <summary>Verdadeiro entre o envio e o começo da resposta.</summary>
    [ObservableProperty]
    public partial bool IsThinking { get; private set; }

    // O comando aceita ser chamado durante uma resposta e não faz nada. Se ficasse desligado,
    // o Enter passaria direto e quebraria a linha no campo.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task SendAsync()
    {
        string text = Draft.Trim();

        if (_isReplying || text.Length == 0)
        {
            return;
        }

        _isReplying = true;
        Messages.Add(new ChatMessage(MessageAuthor.User, text, DateTime.Now));
        Draft = "";
        IsThinking = true;

        try
        {
            await ReceiveReplyAsync();
        }
        finally
        {
            IsThinking = false;
            _isReplying = false;
        }
    }

    private async Task ReceiveReplyAsync()
    {
        ChatMessage? reply = null;

        // Ainda não há como parar uma resposta. Quando houver, o cancelamento entra aqui.
        await foreach (string piece in chatService.ReplyAsync(Messages, CancellationToken.None))
        {
            if (reply is null)
            {
                IsThinking = false;
                reply = new ChatMessage(MessageAuthor.Chico, "", DateTime.Now);
                Messages.Add(reply);
            }

            reply.Text += piece;
        }
    }
}
