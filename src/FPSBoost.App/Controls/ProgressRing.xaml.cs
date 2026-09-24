using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FPSBoost.App.Controls;

/// <summary>
/// Anel de porcentagem. A cor acompanha o valor, entao o anel comunica o estado antes de
/// alguem ler o numero: vermelho e maquina crua, ambar e caminho andado, verde e otimizada.
/// </summary>
public partial class ProgressRing : UserControl
{
    public static readonly DependencyProperty PercentProperty =
        DependencyProperty.Register(nameof(Percent), typeof(double), typeof(ProgressRing),
            new PropertyMetadata(0.0, OnVisualChanged));

    public static readonly DependencyProperty DiameterProperty =
        DependencyProperty.Register(nameof(Diameter), typeof(double), typeof(ProgressRing),
            new PropertyMetadata(64.0, OnVisualChanged));

    public static readonly DependencyProperty ThicknessProperty =
        DependencyProperty.Register(nameof(Thickness), typeof(double), typeof(ProgressRing),
            new PropertyMetadata(5.0, OnVisualChanged));

    public static readonly DependencyProperty CaptionProperty =
        DependencyProperty.Register(nameof(Caption), typeof(string), typeof(ProgressRing),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ValueFontSizeProperty =
        DependencyProperty.Register(nameof(ValueFontSize), typeof(double), typeof(ProgressRing),
            new PropertyMetadata(15.0));

    private static readonly DependencyPropertyKey DashesKey =
        DependencyProperty.RegisterReadOnly(nameof(Dashes), typeof(DoubleCollection), typeof(ProgressRing),
            new PropertyMetadata(new DoubleCollection([0, 1000])));

    private static readonly DependencyPropertyKey FillKey =
        DependencyProperty.RegisterReadOnly(nameof(Fill), typeof(Brush), typeof(ProgressRing),
            new PropertyMetadata(Brushes.Gray));

    private static readonly DependencyPropertyKey DisplayKey =
        DependencyProperty.RegisterReadOnly(nameof(Display), typeof(string), typeof(ProgressRing),
            new PropertyMetadata("0%"));

    private static readonly DependencyPropertyKey HalfThicknessKey =
        DependencyProperty.RegisterReadOnly(nameof(HalfThickness), typeof(System.Windows.Thickness), typeof(ProgressRing),
            new PropertyMetadata(new System.Windows.Thickness(2.5)));

    public static readonly DependencyProperty DashesProperty = DashesKey.DependencyProperty;
    public static readonly DependencyProperty FillProperty = FillKey.DependencyProperty;
    public static readonly DependencyProperty DisplayProperty = DisplayKey.DependencyProperty;
    public static readonly DependencyProperty HalfThicknessProperty = HalfThicknessKey.DependencyProperty;

    public ProgressRing()
    {
        InitializeComponent();
        Redraw();
    }

    /// <summary>Valor de 0 a 100.</summary>
    public double Percent
    {
        get => (double)GetValue(PercentProperty);
        set => SetValue(PercentProperty, value);
    }

    public double Diameter
    {
        get => (double)GetValue(DiameterProperty);
        set => SetValue(DiameterProperty, value);
    }

    public double Thickness
    {
        get => (double)GetValue(ThicknessProperty);
        set => SetValue(ThicknessProperty, value);
    }

    /// <summary>Rotulo curto sob o numero. Ex.: "OTIMIZADO".</summary>
    public string Caption
    {
        get => (string)GetValue(CaptionProperty);
        set => SetValue(CaptionProperty, value);
    }

    public double ValueFontSize
    {
        get => (double)GetValue(ValueFontSizeProperty);
        set => SetValue(ValueFontSizeProperty, value);
    }

    public DoubleCollection Dashes => (DoubleCollection)GetValue(DashesProperty);

    public Brush Fill => (Brush)GetValue(FillProperty);

    public System.Windows.Thickness HalfThickness => (System.Windows.Thickness)GetValue(HalfThicknessProperty);

    /// <summary>Numero formatado no centro do anel.</summary>
    public string Display => (string)GetValue(DisplayProperty);

    private double Clamped => Math.Clamp(Percent, 0, 100);

    private static void OnVisualChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((ProgressRing)d).Redraw();

    private void Redraw()
    {
        SetValue(HalfThicknessKey, new System.Windows.Thickness(Thickness / 2));

        // O tracejado e medido em multiplos da espessura do traco, entao a volta completa
        // do circulo precisa ser convertida para essa unidade antes de virar proporcao.
        var radius = (Diameter - Thickness) / 2;
        var circumference = 2 * Math.PI * radius / Math.Max(Thickness, 0.1);
        var filled = circumference * Clamped / 100.0;

        SetValue(DashesKey, new DoubleCollection([filled, Math.Max(0.001, circumference - filled)]));
        SetValue(FillKey, BrushFor(Clamped));
        SetValue(DisplayKey, $"{Math.Round(Clamped)}%");
    }

    private static Brush BrushFor(double percent)
    {
        var key = percent switch
        {
            < 40 => "CriticalBrush",
            < 75 => "WarningBrush",
            _ => "SuccessBrush"
        };

        return Application.Current?.TryFindResource(key) as Brush ?? Brushes.Gray;
    }
}
