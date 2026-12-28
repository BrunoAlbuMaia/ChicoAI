using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ChicoAI.App.Models;

namespace ChicoAI.App.Views.Controls;

/// <summary>Desenha os olhos do Chico conforme o estado recebido e os movimenta.</summary>
public partial class EyesControl : UserControl
{
    private const double DoubleBlinkChance = 0.15;
    private const int GazeFrameRate = 30;

    // Até onde os olhos se deslocam, e a que distância o mouse os leva ao limite.
    private const double HorizontalOffset = 5;
    private const double VerticalOffset = 3;
    private const double HorizontalReach = 500;
    private const double VerticalReach = 300;
    private const double MinGazeChange = 0.4;

    private static readonly Duration GazeDuration = TimeSpan.FromMilliseconds(300);

    public static readonly DependencyProperty StateProperty = DependencyProperty.Register(
        nameof(State),
        typeof(AgentState),
        typeof(EyesControl),
        new PropertyMetadata(AgentState.Idle, OnStateChanged));

    public static readonly DependencyProperty FollowsMouseProperty = DependencyProperty.Register(
        nameof(FollowsMouse),
        typeof(bool),
        typeof(EyesControl),
        new PropertyMetadata(true, OnMovementOptionChanged));

    public static readonly DependencyProperty CanBlinkProperty = DependencyProperty.Register(
        nameof(CanBlink),
        typeof(bool),
        typeof(EyesControl),
        new PropertyMetadata(true, OnMovementOptionChanged));

    private readonly DispatcherTimer _blinkTimer = new();
    private readonly DispatcherTimer _thinkTimer = new();
    private readonly MouseTracker _mouseTracker = new();
    private Vector _gazeDirection;

    public EyesControl()
    {
        InitializeComponent();

        _blinkTimer.Tick += (_, _) => Blink();
        _thinkTimer.Tick += (_, _) => LookToOtherSide();
        _mouseTracker.Moved += LookAtMouse;
        Loaded += (_, _) => ShowState(useTransitions: false);
        Unloaded += (_, _) => StopMovements();
        IsVisibleChanged += (_, _) => UpdateMovements();
    }

    public AgentState State
    {
        get => (AgentState)GetValue(StateProperty);
        set => SetValue(StateProperty, value);
    }

    public bool FollowsMouse
    {
        get => (bool)GetValue(FollowsMouseProperty);
        set => SetValue(FollowsMouseProperty, value);
    }

    public bool CanBlink
    {
        get => (bool)GetValue(CanBlinkProperty);
        set => SetValue(CanBlinkProperty, value);
    }

    private bool ShouldBlink => CanBlink && State is (AgentState.Idle or AgentState.Listening);

    private bool ShouldFollowMouse => FollowsMouse && State is AgentState.Idle;

    private static void OnStateChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((EyesControl)d).ShowState(useTransitions: SystemParameters.ClientAreaAnimation);

    private static void OnMovementOptionChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((EyesControl)d).UpdateMovements();

    private void ShowState(bool useTransitions)
    {
        if (!IsLoaded)
        {
            return;
        }

        // Cada estado visual do XAML tem o mesmo nome do valor no enum.
        VisualStateManager.GoToState(LeftEye, State.ToString(), useTransitions);
        VisualStateManager.GoToState(RightEye, State.ToString(), useTransitions);
        UpdateMovements();
    }

    private void UpdateMovements()
    {
        StopMovements();

        // Escondido, nada se move. Mover custaria CPU sem ninguém ver.
        if (!IsLoaded || !IsVisible)
        {
            return;
        }

        // Interrompe uma piscada em andamento, para a nova forma não aparecer achatada.
        BlinkScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);

        // Respeita a opção do Windows que desliga os efeitos de animação.
        bool animationsEnabled = SystemParameters.ClientAreaAnimation;

        if (ShouldBlink && animationsEnabled)
        {
            _blinkTimer.Interval = RandomBlinkInterval();
            _blinkTimer.Start();
        }

        if (State is AgentState.Thinking)
        {
            MoveGaze(new Vector(HorizontalOffset, 0));

            if (animationsEnabled)
            {
                _thinkTimer.Interval = RandomThinkInterval();
                _thinkTimer.Start();
            }
        }
        else
        {
            MoveGaze(new Vector(0, 0));
        }

        if (ShouldFollowMouse && animationsEnabled)
        {
            _mouseTracker.Start();
        }
    }

    private void StopMovements()
    {
        _blinkTimer.Stop();
        _thinkTimer.Stop();
        _mouseTracker.Stop();
    }

    private void Blink()
    {
        // Intervalo novo a cada vez: um ritmo fixo pareceria mecânico.
        _blinkTimer.Interval = RandomBlinkInterval();

        if (!SystemParameters.ClientAreaAnimation)
        {
            return;
        }

        string blinkKey = Random.Shared.NextDouble() < DoubleBlinkChance ? "DoubleBlink" : "SingleBlink";
        BlinkScale.BeginAnimation(ScaleTransform.ScaleYProperty, (AnimationTimeline)Resources[blinkKey]);
    }

    private void LookToOtherSide()
    {
        _thinkTimer.Interval = RandomThinkInterval();

        if (SystemParameters.ClientAreaAnimation)
        {
            MoveGaze(-_gazeDirection);
        }
    }

    private void LookAtMouse(Point mouseOnScreen)
    {
        // Um aviso atrasado pode chegar quando a janela já não está na tela.
        if (PresentationSource.FromVisual(this) is null)
        {
            return;
        }

        // A partir do centro do controle, que não se move junto com o olhar.
        Point mouse = PointFromScreen(mouseOnScreen);
        double horizontal = (mouse.X - ActualWidth / 2) / HorizontalReach;
        double vertical = (mouse.Y - ActualHeight / 2) / VerticalReach;

        MoveGaze(new Vector(
            Math.Clamp(horizontal, -1, 1) * HorizontalOffset,
            Math.Clamp(vertical, -1, 1) * VerticalOffset));
    }

    private void MoveGaze(Vector direction)
    {
        bool returningToCenter = direction.Length == 0 && _gazeDirection.Length > 0;

        // Uma mudança que ninguém percebe não vale uma animação.
        if (!returningToCenter && (direction - _gazeDirection).Length < MinGazeChange)
        {
            return;
        }

        _gazeDirection = direction;
        Gaze.BeginAnimation(TranslateTransform.XProperty, CreateGazeAnimation(direction.X));
        Gaze.BeginAnimation(TranslateTransform.YProperty, CreateGazeAnimation(direction.Y));
    }

    private static DoubleAnimation CreateGazeAnimation(double target)
    {
        var animation = new DoubleAnimation
        {
            To = target,
            Duration = SystemParameters.ClientAreaAnimation ? GazeDuration : TimeSpan.Zero,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseOut }
        };

        // Metade dos quadros basta para um movimento lento e poupa CPU.
        Timeline.SetDesiredFrameRate(animation, GazeFrameRate);
        return animation;
    }

    private static TimeSpan RandomBlinkInterval() => RandomBetween(2.5, 6);

    private static TimeSpan RandomThinkInterval() => RandomBetween(1, 1.8);

    private static TimeSpan RandomBetween(double minSeconds, double maxSeconds)
    {
        double variation = Random.Shared.NextDouble() * (maxSeconds - minSeconds);
        return TimeSpan.FromSeconds(minSeconds + variation);
    }
}
