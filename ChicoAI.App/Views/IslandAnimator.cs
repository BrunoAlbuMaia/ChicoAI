using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ChicoAI.App.Models;

namespace ChicoAI.App.Views;

/// <summary>Escolhe, toca e encerra as animações da pílula e dos painéis.</summary>
public sealed class IslandAnimator
{
    private const string Options = "Options";
    private const string ChatPanel = "ChatPanel";
    private const string TranslatorPanel = "TranslatorPanel";
    private const string ConfigPanel = "ConfigPanel";

    private static readonly Duration ScaleDuration = TimeSpan.FromMilliseconds(200);
    private static readonly Duration OpenPanelDuration = TimeSpan.FromMilliseconds(360);
    private static readonly Duration FitDuration = TimeSpan.FromMilliseconds(150);

    // O conteúdo de cada modo, pelo nome na ChicoWindow. Só um aparece por vez.
    private static readonly string[] Contents = [Options, ChatPanel, TranslatorPanel, ConfigPanel];

    private static readonly TimeSpan FadeOutDuration = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan FadeInDuration = TimeSpan.FromMilliseconds(160);

    // O conteúdo surge quando a ilha já tem quase o tamanho dele.
    private static readonly TimeSpan PillFadeInDelay = TimeSpan.FromMilliseconds(120);
    private static readonly TimeSpan PanelFadeInDelay = TimeSpan.FromMilliseconds(240);

    private readonly FrameworkElement _owner;
    private readonly FrameworkElement _island;
    private readonly ScaleTransform _scale;
    private readonly Storyboard _expand;
    private readonly Storyboard _collapse;
    private readonly Storyboard _widen;
    private readonly Storyboard _openChat;
    private readonly Storyboard _openTranslator;
    private readonly Storyboard _openConfig;
    private Storyboard _current;
    private bool _hasPlayed;
    private double _translatorHeight = IslandMetrics.TranslatorMinHeight;

    public IslandAnimator(
        FrameworkElement owner, FrameworkElement island, ScaleTransform scale, ChicoSize initialSize)
    {
        _owner = owner;
        _island = island;
        _scale = scale;
        _expand = Prepare("ExpandIsland", Options, PillFadeInDelay);
        _collapse = Prepare("CollapseIsland");
        _widen = Prepare("WidenIsland");
        _openChat = Prepare("OpenChat", ChatPanel, PanelFadeInDelay);
        _openTranslator = Prepare("OpenTranslator", TranslatorPanel, PanelFadeInDelay);
        _openConfig = Prepare("OpenConfig", ConfigPanel, PanelFadeInDelay);
        _current = _collapse;
        scale.ScaleX = scale.ScaleY = ScaleFor(initialSize);
    }

    /// <summary>Ocorre quando a animação em curso termina.</summary>
    public event EventHandler? Completed;

    public void Update(WindowMode mode, AgentState state, ChicoSize size)
    {
        Storyboard animation = mode switch
        {
            WindowMode.Config => _openConfig,
            WindowMode.Chat => _openChat,
            WindowMode.Translator => _openTranslator,
            WindowMode.Open => _expand,
            _ when state is AgentState.Listening => _widen,
            _ => _collapse
        };

        if (animation == _current)
        {
            return;
        }

        _current = animation;
        AnimateScale(mode is WindowMode.Chat or WindowMode.Translator or WindowMode.Config ? 1 : ScaleFor(size));
        Play(animation);

        if (animation == _openTranslator)
        {
            AnimateHeight(OpenPanelDuration, EasingMode.EaseInOut);
        }
    }

    /// <summary>Acompanha a altura do tradutor, que muda conforme o texto.</summary>
    public void FitTranslator(double height)
    {
        if (height == _translatorHeight)
        {
            return;
        }

        _translatorHeight = height;

        if (_current == _openTranslator)
        {
            AnimateHeight(FitDuration, EasingMode.EaseOut);
        }
    }

    /// <summary>Acompanha o tamanho escolhido nas configurações, fora dos painéis.</summary>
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
        foreach (Storyboard animation in new[] { _expand, _collapse, _widen, _openChat, _openTranslator, _openConfig })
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

    private Storyboard Prepare(string name, string? visibleContent = null, TimeSpan fadeInDelay = default)
    {
        // Uma cópia, porque os recursos do programa são somente leitura.
        Storyboard animation = ((Storyboard)_owner.FindResource(name)).Clone();

        foreach (string content in Contents)
        {
            bool visible = content == visibleContent;
            AddFade(animation, content, visible, visible ? fadeInDelay : TimeSpan.Zero);
        }

        animation.Completed += OnStoryboardCompleted;
        return animation;
    }

    private static void AddFade(Storyboard animation, string content, bool visible, TimeSpan delay)
    {
        var opacity = new DoubleAnimation
        {
            To = visible ? 1 : 0,
            BeginTime = delay,
            Duration = visible ? FadeInDuration : FadeOutDuration
        };

        // Aparece antes de surgir e só sai depois de sumir. Fora da tela, não custa nada nem recebe cliques.
        var visibility = new ObjectAnimationUsingKeyFrames();
        visibility.KeyFrames.Add(new DiscreteObjectKeyFrame(
            visible ? Visibility.Visible : Visibility.Collapsed,
            visible ? TimeSpan.Zero : FadeOutDuration));

        AddTo(animation, opacity, content, UIElement.OpacityProperty);
        AddTo(animation, visibility, content, UIElement.VisibilityProperty);
    }

    private static void AddTo(Storyboard storyboard, Timeline timeline, string target, DependencyProperty property)
    {
        Storyboard.SetTargetName(timeline, target);
        Storyboard.SetTargetProperty(timeline, new PropertyPath(property));
        storyboard.Children.Add(timeline);
    }

    private void OnStoryboardCompleted(object? sender, EventArgs e) => Completed?.Invoke(this, EventArgs.Empty);

    private void AnimateHeight(Duration duration, EasingMode easing)
    {
        var animation = new DoubleAnimation
        {
            To = _translatorHeight,
            Duration = SystemParameters.ClientAreaAnimation ? duration : TimeSpan.Zero,
            EasingFunction = new CubicEase { EasingMode = easing }
        };

        _island.BeginAnimation(FrameworkElement.HeightProperty, animation);
    }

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
