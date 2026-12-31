using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Traduz o texto selecionado em outro programa, sem a pessoa sair dele.</summary>
public sealed partial class SelectionViewModel(ISelectedText selectedText, ITranslatorService translator) : ObservableObject
{
    private const string NothingSelectedMessage =
        "Não encontrei um texto selecionado. Selecione e aperte de novo. "
        + "Em programas abertos como administrador, o Windows não deixa.";

    private static readonly string TooLongMessage =
        $"O texto selecionado passa de {TranslatorViewModel.MaxTextLength} letras. Selecione um pedaço menor.";

    private CancellationTokenSource? _cancellation;

    /// <summary>Ocorre quando a tradução tomou o lugar do texto.</summary>
    public event EventHandler? Replaced;

    /// <summary>Ocorre quando o texto ficou como estava e há o que mostrar.</summary>
    public event EventHandler<SelectionAnswer>? Answered;

    /// <summary>Ocorre quando a pessoa desistiu.</summary>
    public event EventHandler? Canceled;

    /// <summary>Verdadeiro enquanto lê, traduz e troca.</summary>
    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    /// <summary>Desiste do pedido. Sem um pedido, não faz nada.</summary>
    public void Cancel() => _cancellation?.Cancel();

    /// <summary>Troca o texto selecionado pelo mesmo em inglês.</summary>
    [RelayCommand]
    private Task ReplaceWithEnglishAsync() => RunAsync(Language.Portuguese, replaces: true);

    /// <summary>Mostra em português o texto selecionado, sem mexer nele: em geral, foi outra pessoa que o escreveu.</summary>
    [RelayCommand]
    private Task ShowInPortugueseAsync() => RunAsync(Language.English, replaces: false);

    /// <summary>Atende um pedido por vez. Termina com um só dos três avisos.</summary>
    private async Task RunAsync(Language source, bool replaces)
    {
        if (IsBusy)
        {
            return;
        }

        // Nulo quando o texto foi trocado ou a pessoa desistiu.
        SelectionAnswer? answer = null;
        bool wasCanceled = false;

        using (_cancellation = new CancellationTokenSource())
        {
            IsBusy = true;

            try
            {
                answer = await TranslateAsync(source, replaces, _cancellation.Token);
            }
            catch (OperationCanceledException) when (_cancellation.IsCancellationRequested)
            {
                wasCanceled = true;
            }
            finally
            {
                _cancellation = null;
                IsBusy = false;
            }
        }

        if (wasCanceled)
        {
            Canceled?.Invoke(this, EventArgs.Empty);
        }
        else if (answer is null)
        {
            Replaced?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Answered?.Invoke(this, answer);
        }
    }

    /// <summary>Devolve o que mostrar, ou nulo se o texto foi trocado.</summary>
    private async Task<SelectionAnswer?> TranslateAsync(Language source, bool replaces, CancellationToken cancellationToken)
    {
        SelectionAnswer Answer(string text, Translation? translation, string? error) =>
            new(text, source, translation, error, IsQuiet: replaces);

        TextSelection? selection = await selectedText.ReadAsync(cancellationToken);
        string text = selection?.Text.Trim() ?? "";

        if (selection is null || text.Length == 0)
        {
            return Answer("", null, NothingSelectedMessage);
        }

        if (text.Length > TranslatorViewModel.MaxTextLength)
        {
            return Answer("", null, TooLongMessage);
        }

        try
        {
            Translation translation = await translator.TranslateAsync(text, source, cancellationToken);

            // Os espaços e as linhas em volta não são traduzidos, mas continuam no lugar.
            bool wasReplaced = replaces && await selectedText.ReplaceAsync(
                selection, selection.Text.Replace(text, translation.Text), cancellationToken);

            return wasReplaced ? null : Answer(text, translation, null);
        }
        catch (ChicoApiException error)
        {
            return Answer(text, null, TranslatorViewModel.MessageFor(error));
        }
    }
}
