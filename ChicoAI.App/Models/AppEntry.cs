namespace ChicoAI.App.Models;

/// <summary>Um app que o Chico pode abrir.</summary>
/// <param name="Name">O nome mostrado.</param>
/// <param name="Target">O endereço no Windows: um arquivo ou um item de shell:AppsFolder, onde ficam também os da Store.</param>
public sealed record AppEntry(string Name, string Target)
{
    /// <summary>O Windows não diferencia maiúsculas nos endereços.</summary>
    public bool IsSameApp(AppEntry other) => string.Equals(Target, other.Target, StringComparison.OrdinalIgnoreCase);
}
