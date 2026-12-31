using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels;

/// <summary>Guarda em que ponto está um pedido falado e abre o app pedido.</summary>
public sealed partial class VoiceViewModel : ObservableObject, IDisposable
{
    /// <summary>
    /// O mínimo em Pensando. Achar o app leva um instante, e os olhos mal mudariam de cor. O app não espera por isso.
    /// </summary>
    public static readonly TimeSpan ShortestThinking = TimeSpan.FromMilliseconds(700);

    private readonly IVoiceCommandListener _listener;
    private readonly IAppLauncher _launcher;
    private readonly TimeProvider _time;
    private CancellationTokenSource? _cancellation;

    public VoiceViewModel(IVoiceCommandListener listener, IAppLauncher launcher, TimeProvider time)
    {
        _listener = listener;
        _listener.StoppedListening += OnStoppedListening;
        _launcher = launcher;
        _time = time;
    }

    /// <summary>Ocorre quando o app pedido foi aberto.</summary>
    public event EventHandler? Opened;

    /// <summary>Ocorre quando nada foi aberto e há o que explicar ou escolher.</summary>
    public event EventHandler<VoiceAnswer>? Answered;

    /// <summary>Ocorre quando a pessoa desistiu.</summary>
    public event EventHandler? Canceled;

    /// <summary>Verdadeiro com o microfone aberto.</summary>
    [ObservableProperty]
    public partial bool IsListening { get; private set; }

    /// <summary>Verdadeiro com o microfone já fechado e o app ainda sendo achado e aberto.</summary>
    [ObservableProperty]
    public partial bool IsThinking { get; private set; }

    public bool IsBusy => _cancellation is not null;

    public void Dispose()
    {
        _listener.StoppedListening -= OnStoppedListening;
        Cancel();
    }

    /// <summary>Desiste do pedido e fecha o microfone. Sem um pedido, não faz nada.</summary>
    public void Cancel() => _cancellation?.Cancel();

    /// <summary>Ouve um pedido e o atende. Termina com um só dos três avisos.</summary>
    [RelayCommand]
    private async Task ListenAsync()
    {
        VoiceResult? result = null;
        bool opened = false;

        using (_cancellation = new CancellationTokenSource())
        {
            IsListening = true;

            try
            {
                result = await _listener.ListenAsync(_cancellation.Token);

                if (result.Outcome is VoiceOutcome.Certain)
                {
                    Task shortestThinking = Task.Delay(ShortestThinking, _time);
                    opened = await _launcher.OpenAsync(result.Apps[0]);
                    await shortestThinking;
                }
            }
            catch (OperationCanceledException)
            {
                // Desistir é normal, e quem escuta é avisado abaixo.
            }
            finally
            {
                _cancellation = null;
                IsListening = false;
                IsThinking = false;
            }
        }

        if (opened)
        {
            Opened?.Invoke(this, EventArgs.Empty);
        }
        else if (result is null)
        {
            Canceled?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            // Se o app falhou ao abrir, oferecê-lo de novo não ajuda.
            Answered?.Invoke(this, new VoiceAnswer(
                VoiceAnswerText.For(result), result.Outcome is VoiceOutcome.Unsure ? result.Apps : []));
        }
    }

    private void OnStoppedListening(object? sender, EventArgs e)
    {
        // Nesta ordem, para os olhos irem direto de Ouvindo para Pensando.
        IsThinking = true;
        IsListening = false;
    }
}
