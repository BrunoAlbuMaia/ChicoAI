using System.IO;
using System.Runtime.InteropServices;

namespace ChicoAI.App.Services;

/// <summary>O que o Windows Explorer sabe sobre um item: o nome, o que há dentro e a imagem.</summary>
/// <remarks>Chamar só pela ShellThread.</remarks>
internal static class ShellItems
{
    // Nomes e valores definidos pelo Windows.
    private const uint NormalName = 0;
    private const uint NameInsideParent = 0x80018001;
    private const int IconOnly = 0x4;

    private static readonly Guid EnumerateItems = new("94f60519-2850-4924-aa5a-d15e84868039");

    /// <summary>Verdadeiro se o arquivo ou app ainda existe.</summary>
    public static bool Exists(string target)
    {
        try
        {
            Release(Open<IShellItem>(target));
            return true;
        }
        catch (Exception error) when (IsShellError(error))
        {
            return false;
        }
    }

    /// <summary>O nome e o endereço, dentro da pasta, de cada item dela.</summary>
    public static List<(string Name, string Address)> ListFolder(string folder)
    {
        List<(string, string)> items = [];
        var shellFolder = Open<IShellItem>(folder);
        Guid enumerate = EnumerateItems;
        Guid type = typeof(IEnumShellItems).GUID;
        shellFolder.BindToHandler(0, ref enumerate, ref type, out object handler);
        var contents = (IEnumShellItems)handler;

        while (contents.Next(1, out IShellItem? item, out _) == 0 && item is not null)
        {
            item.GetDisplayName(NormalName, out string name);
            item.GetDisplayName(NameInsideParent, out string address);
            items.Add((name, address));
            Release(item);
        }

        Release(contents);
        Release(shellFolder);
        return items;
    }

    /// <summary>A imagem do ícone, que quem chama deve apagar com o DeleteObject do Windows.</summary>
    public static nint GetIcon(string target, int size)
    {
        var factory = Open<IShellItemImageFactory>(target);

        try
        {
            factory.GetImage(new ImageSize(size, size), IconOnly, out nint bitmap);
            return bitmap;
        }
        finally
        {
            Release(factory);
        }
    }

    /// <summary>Os erros esperados quando um item não existe ou o Windows não consegue lê-lo.</summary>
    public static bool IsShellError(Exception error) =>
        error is COMException or IOException or UnauthorizedAccessException or ArgumentException or InvalidCastException;

    private static T Open<T>(string target) where T : class
    {
        Guid type = typeof(T).GUID;
        SHCreateItemFromParsingName(target, 0, ref type, out object item);
        return (T)item;
    }

    // São objetos do Windows: sem isto, ficariam na memória até o coletor de lixo passar.
    private static void Release(object item) => Marshal.ReleaseComObject(item);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    private static extern void SHCreateItemFromParsingName(
        string name, nint context, ref Guid type, [MarshalAs(UnmanagedType.IUnknown)] out object item);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct ImageSize(int Width, int Height);

    // A ordem dos métodos é a do Windows e não pode mudar, mesmo a dos que não são usados.
    [ComImport]
    [Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler(nint context, ref Guid handler, ref Guid type, [MarshalAs(UnmanagedType.IUnknown)] out object result);

        void GetParent(out IShellItem parent);

        void GetDisplayName(uint kind, [MarshalAs(UnmanagedType.LPWStr)] out string name);
    }

    [ComImport]
    [Guid("70629033-e363-4a28-a567-0db78006e6d7")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEnumShellItems
    {
        [PreserveSig]
        int Next(uint count, out IShellItem? item, out uint fetched);
    }

    [ComImport]
    [Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        void GetImage(ImageSize size, int options, out nint bitmap);
    }
}
