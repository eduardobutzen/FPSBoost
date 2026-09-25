using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PhantonBoost.App.Controls;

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

        // IsMouseOver em vez de MouseEnter/MouseLeave: a propriedade e mantida pelo proprio
        // WPF e nao depende de o evento alcancar este nivel da arvore, o que e fragil quando
        // ha um Button com template proprio no meio do caminho.
        DependencyPropertyDescriptor
            .FromProperty(IsMouseOverProperty, typeof(SlideActionButton))
            .AddValueChanged(this, (_, _) => Slide(IsMouseOver));

        // O Button so fica habilitado quando o comando aceita executar; refletir isso no
        // visual e o que separa "nao ha nada para aplicar" de "o botao esta quebrado".
        DependencyPropertyDescriptor
            .FromProperty(IsEnabledProperty, typeof(Button))
            .AddValueChanged(Host, (_, _) => UpdateEnabledLook());

        Loaded += (_, _) => UpdateEnabledLook();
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

    private void UpdateEnabledLook()
    {
        Surface.Opacity = Host.IsEnabled ? 1 : 0.38;
        Host.Cursor = Host.IsEnabled ? Cursors.Hand : Cursors.Arrow;

        if (!Host.IsEnabled)
        {
            Slide(open: false);
        }
    }

    private void Slide(bool open)
    {
        // Botao desabilitado nao reage: movimento sugeriria que ha algo a clicar.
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

    private static void Animate(IAnimatable target, DependencyProperty property, double to)
    {
        var animation = new DoubleAnimation
        {
            To = to,
            Duration = Travel,
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
        };

        target.BeginAnimation(property, animation);
    }
}
