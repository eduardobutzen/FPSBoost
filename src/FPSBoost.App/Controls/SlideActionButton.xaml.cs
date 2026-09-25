using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace FPSBoost.App.Controls;

/// <summary>
/// Botao em pilula com bolha deslizante: o rotulo fica a esquerda e a bolha a direita e,
/// ao passar o mouse, os dois trocam de lado enquanto a seta gira.
/// <para>
/// A distancia que a bolha percorre depende da largura do botao, que muda conforme o
/// espaco disponivel. Por isso a animacao e montada em codigo a partir de ActualWidth, e
/// nao declarada no XAML com um valor fixo que so serviria para um tamanho.
/// </para>
/// </summary>
public partial class SlideActionButton : UserControl
{
    private static readonly Duration Travel = new(TimeSpan.FromMilliseconds(500));

    /// <summary>Folga entre a bolha e a borda, dos dois lados.</summary>
    private const double Inset = 4;

    private const double BadgeSize = 40;

    /// <summary>Quanto o rotulo anda para abrir espaco para a bolha.</summary>
    private const double LabelTravel = 32;

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(SlideActionButton),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(SlideActionButton),
            new PropertyMetadata(null));

    public static readonly DependencyProperty CommandParameterProperty =
        DependencyProperty.Register(nameof(CommandParameter), typeof(object), typeof(SlideActionButton),
            new PropertyMetadata(null));

    public SlideActionButton()
    {
        InitializeComponent();

        MouseEnter += (_, _) => Slide(open: true);
        MouseLeave += (_, _) => Slide(open: false);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public object? CommandParameter
    {
        get => GetValue(CommandParameterProperty);
        set => SetValue(CommandParameterProperty, value);
    }

    private void Slide(bool open)
    {
        // Botao desabilitado nao reage: mover a bolha sugeriria que ha algo a clicar.
        if (!Host.IsEnabled)
        {
            return;
        }

        // Da direita ate encostar na esquerda, mantendo a mesma folga dos dois lados.
        var distance = Math.Max(0, ActualWidth - BadgeSize - Inset * 2);

        Animate(BadgeShift, TranslateTransform.XProperty, open ? -distance : 0);
        Animate(LabelShift, TranslateTransform.XProperty, open ? LabelTravel : 0);
        Animate(ArrowSpin, RotateTransform.AngleProperty, open ? 45 : 0);
    }

    private static void Animate(Animatable target, DependencyProperty property, double to)
    {
        var animation = new DoubleAnimation
        {
            To = to,
            Duration = Travel,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };

        ((IAnimatable)target).BeginAnimation(property, animation);
    }
}
