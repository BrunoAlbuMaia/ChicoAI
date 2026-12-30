using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Onde está a ChicoAPI, o token para usá-la e a chave de IA de quem quiser traduções melhores.</summary>
public sealed partial class ConnectionSectionViewModel(
    ISettingsManager settingsManager,
    ITranslatorService translator) : EditableSectionViewModel(settingsManager)
{
    private const string AddressWarning =
        "Use um endereço com https://. O http:// só vale para este computador. O endereço anterior continua valendo.";
    private const string TokenWarning =
        "O token não pode ter espaços nem acentos. O anterior continua valendo.";
    private const string AiKeyWarning =
        "A chave da OpenAI não pode ter espaços nem acentos. A anterior continua valendo.";
    private const string AiModelWarning =
        "O modelo só pode ter letras sem acento, números, ponto, hífen, dois-pontos e sublinhado. O anterior continua valendo.";

    private const string TestingMessage = "Testando...";
    private const string ConnectedMessage = "Conectado";
    private const string ConnectedWithAiMessage = "Conectado, com IA";
    private const string OfflineMessage = "Sem resposta";
    private const string TokenRejectedMessage = "Token recusado";
    private const string FailureMessage = "Não funcionou";

    // Uma palavra só, para o teste gastar pouco da API.
    private const string TestText = "Hello";

    // O limite da ChicoAPI.
    private const int MaxAiKeyLength = 300;

    // O que a pessoa escreveu e não serve. Continua no campo, para ela corrigir.
    private string? _invalidAddress;
    private bool _isTokenInvalid;
    private bool _isAiKeyInvalid;
    private string? _invalidAiModel;

    public override string Title => "Conexão";

    public override string Icon => "\uE71B";

    /// <summary>A URL base. Vazio volta ao endereço inicial.</summary>
    public string ApiAddress
    {
        get => _invalidAddress ?? Current.ApiAddress;
        set
        {
            string address = value.Trim().TrimEnd('/');
            if (address.Length == 0)
            {
                address = AppSettings.DefaultApiAddress;
            }

            bool isValid = AppSettings.IsValidApiAddress(address);
            _invalidAddress = isValid ? null : value;
            Apply(isValid ? Current with { ApiAddress = address } : Current);
        }
    }

    public string ApiToken
    {
        get => Current.ApiToken;
        set
        {
            string token = value.Trim();
            _isTokenInvalid = !token.All(IsAllowedInHeader);
            Apply(_isTokenInvalid ? Current : Current with { ApiToken = token });
        }
    }

    /// <summary>A chave da OpenAI. Vazia, a tradução é sem IA.</summary>
    public string AiKey
    {
        get => Current.AiKey;
        set
        {
            string key = value.Trim();
            _isAiKeyInvalid = key.Length > MaxAiKeyLength || !key.All(IsAllowedInHeader);
            Apply(_isAiKeyInvalid ? Current : Current with { AiKey = key });
        }
    }

    /// <summary>O modelo da OpenAI. Vazio volta ao inicial.</summary>
    public string AiModel
    {
        get => _invalidAiModel ?? Current.AiModel;
        set
        {
            string model = value.Trim();
            if (model.Length == 0)
            {
                model = AppSettings.DefaultAiModel;
            }

            bool isValid = AppSettings.IsValidAiModel(model);
            _invalidAiModel = isValid ? null : value;
            Apply(isValid ? Current with { AiModel = model } : Current);
        }
    }

    /// <summary>O que há de errado nos campos, ou nulo.</summary>
    public string? Warning =>
        _invalidAddress is not null ? AddressWarning
        : _isTokenInvalid ? TokenWarning
        : _isAiKeyInvalid ? AiKeyWarning
        : _invalidAiModel is not null ? AiModelWarning
        : null;

    /// <summary>O resultado do último teste. Vazio antes do primeiro e depois de uma mudança.</summary>
    [ObservableProperty]
    public partial string Status { get; private set; } = "";

    // Os cabeçalhos de um pedido só levam letras sem acento, números e símbolos.
    private static bool IsAllowedInHeader(char letter) => letter is > ' ' and <= '~';

    /// <remarks>Sempre disponível: desativado, o botão não tiraria o cursor do campo, e a correção não valeria.</remarks>
    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = true)]
    private async Task TestAsync(CancellationToken cancellationToken)
    {
        // O aviso à vista já diz o que falta corrigir.
        if (Warning is not null)
        {
            return;
        }

        Status = TestingMessage;

        try
        {
            Translation translation = await translator.TranslateAsync(TestText, Language.English, cancellationToken);
            string result = translation switch
            {
                { AiProblem: { } problem } => $"Conectado, sem IA: {AiProblemText.For(problem)}",
                { ByAi: true } => ConnectedWithAiMessage,
                _ => ConnectedMessage
            };
            Finish(result, cancellationToken);
        }
        catch (ChicoApiException error)
        {
            string result = error switch
            {
                { IsTokenRejected: true } => TokenRejectedMessage,
                { IsOffline: true } => OfflineMessage,
                _ => FailureMessage
            };
            Finish(result, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Algo mudou no meio do teste, ou outro começou: este resultado já não vale.
        }
    }

    private void Finish(string result, CancellationToken cancellationToken)
    {
        if (!cancellationToken.IsCancellationRequested)
        {
            Status = result;
        }
    }

    private void Apply(AppSettings updated)
    {
        TestCancelCommand.Execute(null);
        Status = "";
        Change(updated);
        OnPropertyChanged(string.Empty);
    }
}
