using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using ChicoAI.App.Services;
using ChicoAI.App.ViewModels;
using ChicoAI.App.ViewModels.Config;
using ChicoAI.App.Views;
using Microsoft.Extensions.DependencyInjection;
#if DEBUG
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
#endif

namespace ChicoAI.App;

/// <summary>Registra as dependências e abre a janela do Chico.</summary>
public partial class App : Application
{
    private static readonly string DataFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ChicoAI");

    private static readonly string SettingsFile = Path.Combine(DataFolder, "configuracoes.json");
    private static readonly string RemindersFile = Path.Combine(DataFolder, "lembretes.json");
    private static readonly string FavoritesFile = Path.Combine(DataFolder, "favoritos.json");
    private static readonly string IconsFolder = Path.Combine(DataFolder, "icones");

    private static readonly string VoiceFolder = Path.Combine(AppContext.BaseDirectory, "Voz");

    private const string WindowsKey = @"Software\Microsoft\Windows\CurrentVersion";

    private readonly SingleInstance _singleInstance = new("ChicoAI");
    private ServiceProvider? _services;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (!_singleInstance.IsFirst)
        {
            _singleInstance.NotifyFirst();
            Shutdown();
            return;
        }

        // Sem a placa de vídeo, o Chico gasta cerca de metade da memória. Vale antes de criar a janela.
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;

        _services = RegisterServices();

        MainWindow = _services.GetRequiredService<ChicoWindow>();
        MainWindow.Show();

#if DEBUG
        AddTestAlertShortcut(MainWindow, _services.GetRequiredService<IReminderService>());
#endif

        // Pedir o ícone já o cria e o mostra. O contêiner o remove ao fechar.
        _services.GetRequiredService<TrayIcon>();

        var chico = _services.GetRequiredService<ChicoViewModel>();
        _singleInstance.OnAnotherOpened(() => Dispatcher.BeginInvoke(() => chico.ShowCommand.Execute(null)));
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _singleInstance.Dispose();
        _services?.Dispose();
        base.OnExit(e);
    }

#if DEBUG
    /// <summary>Ctrl+Shift+L simula um alerta. A espera dá tempo de ir para outro programa.</summary>
    private static void AddTestAlertShortcut(Window window, IReminderService reminders)
    {
        TimeSpan delay = TimeSpan.FromSeconds(3);
        var simulate = new RelayCommand(() => reminders.Add("Lembrete de teste", DateTimeOffset.Now + delay));
        window.InputBindings.Add(new KeyBinding(simulate, Key.L, ModifierKeys.Control | ModifierKeys.Shift));
    }
#endif

    private static ServiceProvider RegisterServices()
    {
        var services = new ServiceCollection();

        services.AddSingleton<IInactivityTimer, InactivityTimer>();
        services.AddSingleton<IUsageMeter, UsageMeter>();
        services.AddSingleton<ISecretProtector, WindowsSecretProtector>();
        services.AddSingleton<ISettingsStorage>(provider =>
            new SettingsStorage(SettingsFile, provider.GetRequiredService<ISecretProtector>()));
        services.AddSingleton<ISettingsManager, SettingsManager>();
        services.AddSingleton<IWindowsStartup>(_ => new WindowsStartup(Environment.ProcessPath!, WindowsKey));

        // A ordem aqui é a ordem do menu.
        services.AddSingleton<ShortcutsSectionViewModel>();
        services.AddSingleton<SectionViewModel>(provider => provider.GetRequiredService<ShortcutsSectionViewModel>());
        services.AddSingleton<SectionViewModel, ChicoSectionViewModel>();
        services.AddSingleton<SectionViewModel, GeneralSectionViewModel>();
        services.AddSingleton<SectionViewModel, ConnectionSectionViewModel>();
        services.AddSingleton<SectionViewModel, SpendingSectionViewModel>();
        services.AddSingleton<SectionViewModel, UsageSectionViewModel>();

        services.AddSingleton<IChatService, ChatFakeService>();
        services.AddSingleton<IClipboard, WindowsClipboard>();
        services.AddSingleton(TimeProvider.System);

        services.AddSingleton(provider =>
            new ChicoApiClient(new SocketsHttpHandler(), provider.GetRequiredService<ISettingsManager>()));
        services.AddSingleton<ITranslatorService, TranslatorApiService>();
        services.AddSingleton<IAiSpendingService, AiSpendingApiService>();
        services.AddSingleton<IReminderStorage>(_ => new ReminderStorage(RemindersFile));
        services.AddSingleton<IClockWatcher, WindowsClockWatcher>();
        services.AddSingleton<IReminderSound, WindowsReminderSound>();
        services.AddSingleton<IReminderService, ReminderService>();

        services.AddSingleton<IFavoritesStorage>(_ => new FavoritesStorage(FavoritesFile));
        services.AddSingleton<IAppCatalog, WindowsAppCatalog>();
        services.AddSingleton<IAppLauncher, WindowsAppLauncher>();
        services.AddSingleton<IAppIcons>(_ => new WindowsAppIcons(IconsFolder));
        services.AddSingleton<IFilePicker, WindowsFilePicker>();

        services.AddSingleton<IMicrophone, WindowsMicrophone>();
        services.AddSingleton<ISpeechRecognizer>(provider =>
            new TinyAsrRecognizer(VoiceFolder, provider.GetRequiredService<TimeProvider>()));
        services.AddSingleton<IVoiceCommandListener, VoiceCommandListener>();

        services.AddSingleton<ISelectedText, WindowsSelectedText>();

        services.AddSingleton<ConfigViewModel>();
        services.AddSingleton<ChatViewModel>();
        services.AddSingleton<TranslatorViewModel>();
        services.AddSingleton<ReminderViewModel>();
        services.AddSingleton<AlertViewModel>();
        services.AddSingleton<SearchViewModel>();
        services.AddSingleton<VoiceViewModel>();
        services.AddSingleton<SelectionViewModel>();
        services.AddSingleton<ChicoViewModel>();
        services.AddSingleton<ChicoWindow>();
        services.AddSingleton<TrayIcon>();

        return services.BuildServiceProvider();
    }
}
