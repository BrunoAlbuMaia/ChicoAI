using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda o texto a traduzir, os idiomas, a tradução e o que deu errado. Vive só na memória.</summary>
public sealed partial class TranslatorViewModel(
    ITranslatorService translator,
    IClipboard clipboard,
    TimeProvider time) : ObservableObject
{
    /// <summary>O limite da ChicoAPI, em letras.</summary>
    public const int MaxTextLength = 5000;

    private const string OfflineMessage = "O tradutor não respondeu. Veja se a ChicoAPI está ligada e se o endereço, em Configurações, está certo.";
    private const string TokenRejectedMessage = "A ChicoAPI recusou o token. Confira em Configurações, na seção Conexão.";
    private const string FailureMessage = "Não consegui traduzir.";
    private const string TranslatingMessage = "Traduzindo...";
    private const string CopyFailedMessage = "Não consegui copiar";

    // O tempo sem digitar que conta como uma pausa.
    private static readonly TimeSpan TypingPause = TimeSpan.FromMilliseconds(500);

    // O pedido que está esperando a pausa ou a resposta. Só o mais novo atualiza a tela.
    private CancellationTokenSource? _current;

    /// <summary>Ocorre quando a tradução foi copiada.</summary>
    public event EventHandler? Copied;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWriting))]
    public partial string Draft { get; set; } = "";

    /// <summary>Verdadeiro com algum texto no campo.</summary>
    public bool IsWriting => Draft.Length > 0;

    /// <summary>O idioma em que a pessoa escreve. A tradução sai no outro.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SourceName), nameof(TargetName))]
    public partial Language Source { get; private set; } = Language.Portuguese;

    public string SourceName => NameOf(Source);

    public string TargetName => NameOf(OtherThan(Source));

    /// <summary>A tradução à vista, ou nulo com o campo vazio ou depois de uma falha.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CopyCommand))]
    public partial Translation? Translation { get; private set; }

    /// <summary>O aviso de que não deu para traduzir, ou nulo.</summary>
    [ObservableProperty]
    public partial string? Error { get; private set; }

    /// <summary>Um recado curto ao lado dos ícones. Vazio quando não há o que dizer.</summary>
    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    private bool CanCopy => Translation is not null;

    private static Language OtherThan(Language language) =>
        language is Language.Portuguese ? Language.English : Language.Portuguese;

    private static string NameOf(Language language) =>
        language is Language.Portuguese ? "Português" : "Inglês";

    /// <summary>Mostra um texto que veio de outro programa, já com o resultado, sem pedir de novo à ChicoAPI.</summary>
    public void Show(SelectionAnswer answer)
    {
        Source = answer.Source;
        Draft = answer.Text;

        // Mudar o campo pede uma tradução, e esta já chegou.
        _current?.Cancel();
        _current = null;
        Finish(answer.Translation, answer.Error);
    }

    public static string MessageFor(ChicoApiException error) => error switch
    {
        { IsTokenRejected: true } => TokenRejectedMessage,
        { IsOffline: true } => OfflineMessage,
        _ => FailureMessage
    };

    partial void OnDraftChanged(string value) => TranslateAfterPauseCommand.Execute(null);

    // Cada tecla recomeça a espera, cancelando a anterior.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task TranslateAfterPauseAsync() => RequestAsync(TypingPause);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task TranslateAsync() => RequestAsync(TimeSpan.Zero);

    /// <summary>Troca os idiomas, e a tradução vira o texto de entrada.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task SwapAsync()
    {
        // Com um pedido em andamento, a tradução à vista é de um texto antigo e apagaria o novo.
        string? nextDraft = _current is null ? Translation?.Text : null;
        Source = OtherThan(Source);
        Draft = nextDraft ?? Draft;
        return RequestAsync(TimeSpan.Zero);
    }

    [RelayCommand(CanExecute = nameof(CanCopy))]
    private void Copy()
    {
        if (Translation is not { } translation)
        {
            return;
        }

        if (clipboard.TryCopy(translation.Text))
        {
            Status = "";
            Copied?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Status = CopyFailedMessage;
        }
    }

    private async Task RequestAsync(TimeSpan pause)
    {
        _current?.Cancel();
        _current = null;
        string text = Draft.Trim();

        if (text.Length == 0)
        {
            Finish(translation: null, error: null);
            return;
        }

        using var request = new CancellationTokenSource();
        _current = request;

        try
        {
            await Task.Delay(pause, time, request.Token);
            Status = TranslatingMessage;
            Translation translation = await translator.TranslateAsync(text, Source, request.Token);

            if (_current == request)
            {
                Finish(translation, error: null);
            }
        }
        catch (OperationCanceledException) when (request.IsCancellationRequested)
        {
            // Um pedido mais novo tomou o lugar deste, e é ele quem atualiza a tela.
        }
        catch (ChicoApiException error)
        {
            if (_current == request)
            {
                Finish(translation: null, MessageFor(error));
            }
        }
        finally
        {
            if (_current == request)
            {
                _current = null;
            }
        }
    }

    private void Finish(Translation? translation, string? error)
    {
        Translation = translation;
        Error = error;
        Status = translation?.AiProblem is { } problem ? $"Sem IA: {AiProblemText.For(problem)}" : "";
    }
}
