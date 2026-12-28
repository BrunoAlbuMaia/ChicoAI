using CommunityToolkit.Mvvm.ComponentModel;

namespace ChicoAI.App.ViewModels.Config;

/// <summary>O que toda seção das configurações tem em comum.</summary>
public abstract class SectionViewModel : ObservableObject
{
    /// <summary>O nome mostrado no menu e no topo do conteúdo.</summary>
    public abstract string Title { get; }
}
