using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ChicoAI.App.Models;

namespace ChicoAI.App.Services;

/// <summary>Pede o ícone ao Windows na primeira vez e guarda em uma pasta para as próximas.</summary>
public sealed class WindowsAppIcons(string folder) : IAppIcons, IDisposable
{
    // O dobro do tamanho na tela, para continuar nítido com a escala do Windows em 200%.
    private const int IconSize = 96;
    private const int BytesPerPixel = 4;

    // Depois disso, o ícone é lido de novo, porque o app pode ter mudado o dele.
    private static readonly TimeSpan KeepTime = TimeSpan.FromDays(30);

    // Um por vez: ler um ícone usa o disco e o processador, e a grade pode pedir vários juntos.
    private readonly SemaphoreSlim _turn = new(1);

    public async Task<byte[]?> GetAsync(AppEntry app)
    {
        await _turn.WaitAsync();

        try
        {
            return await ShellThread.RunAsync(() => ReadSaved(app) ?? Extract(app));
        }
        catch (Exception error) when (ShellItems.IsShellError(error))
        {
            return null;
        }
        finally
        {
            _turn.Release();
        }
    }

    public void Dispose() => _turn.Dispose();

    private static byte[] ToPng(nint bitmap)
    {
        BitmapSource image = Imaging.CreateBitmapSourceFromHBitmap(
            bitmap, 0, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
        int stride = image.PixelWidth * BytesPerPixel;
        byte[] pixels = new byte[stride * image.PixelHeight];
        image.CopyPixels(pixels, stride, 0);

        // O Windows já entrega as cores multiplicadas pela transparência, e o WPF não percebe.
        // Ícones muito antigos não têm transparência nenhuma e sumiriam se ela fosse levada em conta.
        PixelFormat format = HasTransparency(pixels) ? PixelFormats.Pbgra32 : PixelFormats.Bgr32;
        BitmapSource icon = BitmapSource.Create(
            image.PixelWidth, image.PixelHeight, image.DpiX, image.DpiY, format, null, pixels, stride);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(icon));
        using var png = new MemoryStream();
        encoder.Save(png);
        return png.ToArray();
    }

    private static bool HasTransparency(byte[] pixels)
    {
        for (int alpha = BytesPerPixel - 1; alpha < pixels.Length; alpha += BytesPerPixel)
        {
            if (pixels[alpha] != 0)
            {
                return true;
            }
        }

        return false;
    }

    private byte[]? ReadSaved(AppEntry app)
    {
        var file = new FileInfo(PathFor(app));

        try
        {
            return file.Exists && DateTime.UtcNow - file.LastWriteTimeUtc < KeepTime
                ? File.ReadAllBytes(file.FullName)
                : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // O arquivo só poupa tempo. Sem ele, o ícone é lido do Windows.
            return null;
        }
    }

    private byte[] Extract(AppEntry app)
    {
        nint bitmap = ShellItems.GetIcon(app.Target, IconSize);

        try
        {
            byte[] png = ToPng(bitmap);
            TrySave(app, png);
            return png;
        }
        finally
        {
            DeleteObject(bitmap);
        }
    }

    private void TrySave(AppEntry app, byte[] png)
    {
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(PathFor(app), png);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            // Sem gravar, o ícone aparece do mesmo jeito e só demora mais na próxima vez.
        }
    }

    // O endereço de um app tem letras que um nome de arquivo não aceita.
    private string PathFor(AppEntry app)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(app.Target.ToUpperInvariant()));
        return Path.Combine(folder, Convert.ToHexString(hash) + ".png");
    }

    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(nint handle);
}
