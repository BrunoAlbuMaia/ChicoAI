using System.Runtime.InteropServices;

namespace ChicoAI.App.Services;

/// <summary>Toca o som de lembrete do Windows, o mesmo escolhido no Painel de Controle.</summary>
public sealed class WindowsReminderSound : IReminderSound
{
    // Nomes e valores definidos pelo Windows.
    private const string ReminderSound = "Notification.Reminder";
    private const uint Async = 0x1;
    private const uint IsAlias = 0x10000;
    private const uint UseSystemVolume = 0x200000;

    public void Play() => PlaySound(ReminderSound, 0, IsAlias | Async | UseSystemVolume);

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(string sound, nint module, uint options);
}
