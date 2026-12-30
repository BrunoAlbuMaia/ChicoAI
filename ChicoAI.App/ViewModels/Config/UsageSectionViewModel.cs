using ChicoAI.App.Models;
using ChicoAI.App.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>Quanto o Chico gasta do computador, medido só enquanto a seção está à vista.</summary>
public sealed partial class UsageSectionViewModel(IUsageMeter usageMeter) : SectionViewModel
{
    private static readonly TimeSpan MeasureInterval = TimeSpan.FromSeconds(2);

    public override string Title => "Uso do PC";

    public override string Icon => "\uE9D9";

    [ObservableProperty]
    public partial string Memory { get; private set; } = "";

    [ObservableProperty]
    public partial string Processor { get; private set; } = "";

    [ObservableProperty]
    public partial string Uptime { get; private set; } = "";

    /// <summary>Mede até ser cancelado.</summary>
    /// <remarks>Aceita uma nova execução antes de a cancelada terminar, para trocas rápidas de seção.</remarks>
    [RelayCommand(IncludeCancelCommand = true, AllowConcurrentExecutions = true)]
    private async Task TrackAsync(CancellationToken cancellationToken)
    {
        // A primeira medição só marca o ponto de partida do processador.
        Show(usageMeter.Measure());
        Processor = "medindo…";

        using var timer = new PeriodicTimer(MeasureInterval);

        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                Show(usageMeter.Measure());
            }
        }
        catch (OperationCanceledException)
        {
            // É o jeito normal de terminar: a seção saiu da tela.
        }
    }

    private void Show(ChicoUsage usage)
    {
        Memory = $"{usage.MemoryInMegabytes:0} MB";
        Processor = $"{usage.ProcessorPercent:0.0}%";
        Uptime = usage.Uptime.TotalHours >= 1
            ? $"{(int)usage.Uptime.TotalHours} h {usage.Uptime.Minutes} min"
            : $"{usage.Uptime.Minutes} min";
    }
}
