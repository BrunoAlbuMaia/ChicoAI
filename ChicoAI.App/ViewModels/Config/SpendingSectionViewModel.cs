using System.Globalization;
using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Quanto a chave de IA gastou no mês e o limite dela, que a pessoa pode mudar.</summary>
public sealed partial class SpendingSectionViewModel(
    ISettingsManager settingsManager,
    IAiSpendingService spendingService) : SectionViewModel
{
    private const string LoadingMessage = "Buscando...";
    private const string NoKeyMessage = "Os gastos aparecem quando há uma chave da OpenAI. Coloque a sua na seção Conexão.";
    private const string LimitReachedMessage = "Limite atingido. O tradutor segue sem IA até o mês virar ou o limite aumentar.";
    private const string LimitWarning = "Use um valor de 0,01 a 1000, com até duas casas. O limite anterior continua valendo.";
    private const string UnconfirmedLimit = "Não deu para confirmar o novo limite.";

    private const string OfflineMessage = "A ChicoAPI não respondeu. Veja se ela está ligada e se o endereço, em Conexão, está certo.";
    private const string TokenRejectedMessage = "A ChicoAPI recusou o token. Confira na seção Conexão.";
    private const string UnavailableMessage = "A ChicoAPI não está conseguindo consultar os gastos.";
    private const string NotFoundMessage = "Esta ChicoAPI ainda não mostra os gastos. Atualize-a, ou confira o endereço em Conexão.";
    private const string FailureMessage = "A resposta da ChicoAPI não veio como esperado.";

    private const string MoneyFormat = "#,##0.00##";
    private const string LimitFormat = "0.00";
    private const decimal SmallestShownCost = 0.0001m;
    private const double FullBar = 100;

    // Os textos da tela são em português, seja qual for o idioma do Windows.
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");

    private string _limit = "";

    // O próximo limite a enviar. Se a pessoa mudar duas vezes seguidas, só o último importa.
    private decimal? _nextLimit;

    // De onde veio o que está à vista. Outra chave tem outros gastos.
    private (string Address, string Token, string Key) _source;

    public override string Title => "Gastos com IA";

    public override string Icon => "\uE8C7";

    /// <summary>O gasto à vista, ou nulo antes da primeira resposta e depois de uma falha.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasSpending), nameof(Period), nameof(Summary), nameof(Percent), nameof(Remaining), nameof(Features))]
    public partial AiSpending? Spending { get; private set; }

    public bool HasSpending => Spending is not null;

    public string Period => Spending is { } spending
        ? string.Create(Portuguese, $"{spending.FirstDay.Day} a {spending.LastDay.Day} de {spending.LastDay:MMMM}, valor estimado")
        : "";

    public string Summary => Spending is { } spending ? $"{Money(spending.Cost)} de {Money(spending.Limit)}" : "";

    /// <summary>Quanto do limite já foi, de 0 a 100.</summary>
    public double Percent => Spending switch
    {
        null => 0,
        { IsLimitReached: true } => FullBar,
        { } spending => Math.Min((double)(spending.Cost / spending.Limit) * FullBar, FullBar)
    };

    public string Remaining => Spending is { } spending ? Money(spending.Remaining) : "";

    /// <summary>O nome de cada função e o que ela gastou.</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Features => Spending is { } spending
        ? [.. spending.Features.Select(item => KeyValuePair.Create(NameOf(item.Feature), DetailOf(item)))]
        : [];

    /// <summary>O limite no campo. Um valor novo é enviado; um que não serve fica no campo, para a pessoa corrigir.</summary>
    public string Limit
    {
        get => _limit;
        set
        {
            SetProperty(ref _limit, value);

            if (ParseLimit(value) is not { } limit)
            {
                _nextLimit = null;
                Warning = LimitWarning;
                return;
            }

            Warning = null;
            bool isSaving = ChangeLimitCommand.IsRunning;

            if (!isSaving && limit == Spending?.Limit)
            {
                ShowLimit();
                return;
            }

            _nextLimit = limit;

            // Já enviando, o próprio envio pega este valor ao terminar.
            if (!isSaving)
            {
                ChangeLimitCommand.Execute(null);
            }
        }
    }

    /// <summary>O que há de errado com o limite digitado, ou nulo.</summary>
    [ObservableProperty]
    public partial string? Warning { get; private set; }

    /// <summary>O que a pessoa precisa saber sobre os gastos. Vazio quando não há nada a dizer.</summary>
    [ObservableProperty]
    public partial string Message { get; private set; } = "";

    private (string Address, string Token, string Key) CurrentSource =>
        (settingsManager.Current.ApiAddress, settingsManager.Current.ApiToken, settingsManager.Current.AiKey);

    /// <summary>Busca o gasto uma vez. A tela pede ao aparecer e cancela ao sumir.</summary>
    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = true)]
    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        Warning = null;
        ShowLimit();

        if (Spending is null || CurrentSource != _source || CurrentSource.Key.Length == 0)
        {
            Clear(CurrentSource.Key.Length == 0 ? NoKeyMessage : LoadingMessage);
        }

        if (CurrentSource.Key.Length == 0)
        {
            return;
        }

        try
        {
            // Um limite ainda sendo enviado faria esta busca trazer o antigo.
            await (ChangeLimitCommand.ExecutionTask ?? Task.CompletedTask).WaitAsync(cancellationToken);

            var source = CurrentSource;
            AiSpending spending = await spendingService.GetCurrentMonthAsync(cancellationToken);

            if (!cancellationToken.IsCancellationRequested)
            {
                Show(spending, source);
            }
        }
        catch (ChicoApiException error)
        {
            if (!cancellationToken.IsCancellationRequested)
            {
                Clear(MessageFor(error));
            }
        }
        catch (OperationCanceledException)
        {
            // A seção saiu da tela, ou um limite novo vai trazer a resposta mais atual.
        }
    }

    // Não é cancelado ao sair da seção: a pessoa já escolheu o limite.
    [RelayCommand]
    private async Task ChangeLimitAsync()
    {
        LoadCancelCommand.Execute(null);

        while (_nextLimit is { } limit)
        {
            _nextLimit = null;
            string typed = _limit;
            var source = CurrentSource;

            try
            {
                AiSpending spending = await spendingService.ChangeLimitAsync(limit, CancellationToken.None);

                if (source == CurrentSource)
                {
                    Show(spending, source, typed);
                }
            }
            catch (ChicoApiException error)
            {
                // Se a pessoa já escreveu outro valor, o aviso seria sobre o antigo.
                if (source == CurrentSource && typed == _limit)
                {
                    Warning = $"{UnconfirmedLimit} {MessageFor(error)}";
                }
            }
        }
    }

    /// <param name="sentLimit">O texto do limite enviado, ou nulo se foi só uma busca.</param>
    private void Show(AiSpending spending, (string Address, string Token, string Key) source, string? sentLimit = null)
    {
        Spending = spending;
        _source = source;
        Message = spending switch
        {
            { IsLimitReached: true } => LimitReachedMessage,
            { CallsWithoutCost: 1 } => "1 uso pode ter custado algo que não entrou na conta.",
            { CallsWithoutCost: > 1 } => $"{spending.CallsWithoutCost} usos podem ter custado algo que não entrou na conta.",
            _ => ""
        };

        // Um valor com aviso, ou escrito depois do envio, continua no campo.
        if (sentLimit is null ? Warning is null : sentLimit == _limit)
        {
            ShowLimit();
        }
    }

    private void Clear(string message)
    {
        Spending = null;
        Message = message;
    }

    private void ShowLimit() =>
        SetProperty(ref _limit, Spending?.Limit.ToString(LimitFormat, Portuguese) ?? "", nameof(Limit));

    private static decimal? ParseLimit(string text) =>
        decimal.TryParse(
            text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal limit)
        && AiSpending.IsValidLimit(limit)
            ? limit
            : null;

    private static string Money(decimal value) => value is > 0 and < SmallestShownCost
        ? $"menos de US$ {SmallestShownCost.ToString(MoneyFormat, Portuguese)}"
        : $"US$ {value.ToString(MoneyFormat, Portuguese)}";

    private static string DetailOf(FeatureSpending item) =>
        $"{item.Calls} {(item.Calls == 1 ? "uso" : "usos")}, {Money(item.Cost)}";

    // Uma função que este Chico não conhece aparece com o nome que veio.
    private static string NameOf(string feature) => feature is "translation" ? "Tradução" : feature;

    private static string MessageFor(ChicoApiException error) => error switch
    {
        { IsOffline: true } => OfflineMessage,
        { IsTokenRejected: true } => TokenRejectedMessage,
        { IsUnavailable: true } => UnavailableMessage,
        { IsNotFound: true } => NotFoundMessage,
        _ => FailureMessage
    };
}
