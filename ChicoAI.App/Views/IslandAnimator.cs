using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ChicoAI.App.Models;

namespace ChicoAI.App.Views;

/// <summary>Escolhe, toca e encerra as animações da pílula e do painel.</summary>
public sealed class IslandAnimator
{
    private static readonly Duration ScaleDuration = TimeSpan.FromMilliseconds(200);

    private readonly FrameworkElement _owner;
    private readonly ScaleTransform _scale;
    private readonly Storyboard _expand;
    private readonly Storyboard _collapse;
    private readonly Storyboard _widen;
    private readonly Storyboard _openConfig;
    private Storyboard _current;
    private bool _hasPlayed;

    public IslandAnimator(FrameworkElement owner, ScaleTransform scale, ChicoSize initialSize)
    {
        _owner = owner;
        _scale = scale;
        _expand = Prepare("ExpandIsland");
        _collapse = Prepare("CollapseIsland");
        _widen = Prepare("WidenIsland");
        _openConfig = Prepare("OpenConfig");
        _current = _collapse;
        scale.ScaleX = scale.ScaleY = ScaleFor(initialSize);
    }

    /// <summary>Ocorre quando a animação em curso termina.</summary>
    public event EventHandler? Completed;

    /// <summary>Verdadeiro quando a animação atual é a de abrir o painel.</summary>
    public bool IsOpeningConfig => _current == _openConfig;

    public void Update(WindowMode mode, AgentState state, ChicoSize size)
    {
        Storyboard animation = mode switch
        {
            WindowMode.Config => _openConfig,
            WindowMode.Open => _expand,
            _ when state is AgentState.Listening => _widen,
            _ => _collapse
        };

        if (animation == _current)
        {
            return;
        }

        _current = animation;
        AnimateScale(mode is WindowMode.Config ? 1 : ScaleFor(size));
        Play(animation);
    }

    /// <summary>Acompanha o tamanho escolhido nas configurações, fora do painel.</summary>
    public void UpdateScale(ChicoSize size) => AnimateScale(ScaleFor(size));

    /// <summary>Leva a animação em curso direto para o fim, sem esperar.</summary>
    public void SkipToEnd()
    {
        // O WPF dá erro ao controlar uma animação que nunca começou.
        if (_hasPlayed)
        {
            _current.SkipToFill(_owner);
        }
    }

    /// <summary>Remove os avisos e para a animação em curso ao fechar a janela.</summary>
    public void Detach()
    {
        foreach (Storyboard animation in new[] { _expand, _collapse, _widen, _openConfig })
        {
            animation.Completed -= OnStoryboardCompleted;
        }

        // Só a atual pode estar em andamento, porque cada uma substitui a anterior.
        if (_hasPlayed)
        {
            _current.Stop(_owner);
        }
    }

    private static double ScaleFor(ChicoSize size) => size switch
    {
        ChicoSize.Small => IslandMetrics.SmallScale,
        ChicoSize.Large => IslandMetrics.MaxScale,
        _ => 1
    };

    private Storyboard Prepare(string name)
    {
        // Uma cópia, porque os recursos do programa são somente leitura.
        Storyboard animation = ((Storyboard)_owner.FindResource(name)).Clone();
        animation.Completed += OnStoryboardCompleted;
        return animation;
    }

    private void OnStoryboardCompleted(object? sender, EventArgs e) => Completed?.Invoke(this, EventArgs.Empty);

    private void AnimateScale(double scale)
    {
        var animation = new DoubleAnimation
        {
            To = scale,
            Duration = SystemParameters.ClientAreaAnimation ? ScaleDuration : TimeSpan.Zero,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };

        _scale.BeginAnimation(ScaleTransform.ScaleXProperty, animation);
        _scale.BeginAnimation(ScaleTransform.ScaleYProperty, animation);
    }

    private void Play(Storyboard animation)
    {
        _hasPlayed = true;

        // Continua do ponto atual se outra animação estiver no meio.
        animation.Begin(_owner, HandoffBehavior.SnapshotAndReplace, isControllable: true);

        // Respeita a opção do Windows que desliga os efeitos de animação.
        if (!SystemParameters.ClientAreaAnimation)
        {
            animation.SkipToFill(_owner);
        }
    }
}
