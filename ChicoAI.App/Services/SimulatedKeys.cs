using System.Runtime.InteropServices;

namespace ChicoAI.App.Services;

/// <summary>Aperta teclas no lugar da pessoa, no programa que está na frente.</summary>
internal static class SimulatedKeys
{
    // Valores definidos pelo Windows.
    private const uint KeyboardInput = 1;
    private const uint KeyUp = 2;
    private const ushort Control = 0x11;
    private const ushort Alt = 0x12;
    private const ushort Unassigned = 0xE8;
    private const int IsPressed = 0x8000;

    public static bool IsAltDown => (GetAsyncKeyState(Alt) & IsPressed) != 0;

    public static void Copy() => PressWithControl('C');

    public static void Paste() => PressWithControl('V');

    /// <summary>
    /// Evita que soltar o Alt abra o menu do programa: isso só acontece quando nenhuma outra tecla foi apertada com ele,
    /// e a do atalho não chega ao programa. Esta tecla não faz nada em lugar nenhum.
    /// </summary>
    public static void KeepMenuClosed() => Send(Key(Unassigned), Key(Unassigned, KeyUp));

    private static void PressWithControl(ushort key) =>
        Send(Key(Control), Key(key), Key(key, KeyUp), Key(Control, KeyUp));

    private static Input Key(ushort code, uint flags = 0) =>
        new() { Type = KeyboardInput, Key = new KeyInput { Code = code, Flags = flags } };

    // Todas de uma vez, para nenhuma tecla da pessoa cair no meio.
    private static void Send(params Input[] keys) => SendInput((uint)keys.Length, keys, Marshal.SizeOf<Input>());

    [DllImport("user32.dll")]
    private static extern uint SendInput(uint count, Input[] inputs, int size);

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int key);

    [StructLayout(LayoutKind.Sequential)]
    private struct Input
    {
        public uint Type;
        public KeyInput Key;

        // O Windows espera o tamanho da maior opção, que é a do mouse.
        public long Padding;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KeyInput
    {
        public ushort Code;
        public ushort Scan;
        public uint Flags;
        public uint Time;
        public nint Extra;
    }
}
