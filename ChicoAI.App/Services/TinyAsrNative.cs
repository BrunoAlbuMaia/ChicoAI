using System.Runtime.InteropServices;

// A DLL só é procurada na pasta do Chico, e não em outros lugares do Windows.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.AssemblyDirectory | DllImportSearchPath.System32)]

namespace ChicoAI.App.Services;

/// <summary>As funções da tinyasr.dll que o Chico usa.</summary>
/// <remarks>Os textos devolvidos são dela e só valem até a próxima chamada.</remarks>
internal static class TinyAsrNative
{
    private const string Library = "tinyasr.dll";

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern nint tinyasr_load_file(
        [MarshalAs(UnmanagedType.LPUTF8Str)] string modelPath,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string voiceDetectorPath,
        [Out] byte[] error,
        nuint errorLength);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern void tinyasr_free(nint model);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern void tinyasr_set_threads(nint model, uint threads);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern nint tinyasr_session_new(
        nint model,
        [MarshalAs(UnmanagedType.LPUTF8Str)] string language,
        nint clock,
        uint beam,
        int lowCpu,
        [Out] byte[] error,
        nuint errorLength);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern nint tinyasr_session_push(nint session, float[] sound, nuint length);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern nint tinyasr_session_finish(nint session);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    public static extern void tinyasr_session_free(nint session);
}
