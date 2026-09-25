using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PhantonBoost.App.Controls;

/// <summary>
/// Grafico de uso ao longo dos ultimos sessenta segundos.
/// <para>
/// Desenhado a mao com as formas do proprio WPF. Uma biblioteca de graficos resolveria o
/// mesmo, mas traria dependencia, peso no instalador e mais superficie para antivirus
/// reclamar - por uma linha, quatro riscos de grade e cinco rotulos.
/// </para>
/// </summary>
public partial class UsageChart : UserControl
{
    private static readonly double[] Niveis = [100, 80, 60, 40, 20, 0];

    public static readonly DependencyProperty SamplesProperty =
        DependencyProperty.Register(nameof(Samples), typeof(double[]), typeof(UsageChart),
            new PropertyMetadata(null, OnSamplesChanged));

    public UsageChart()
    {
        InitializeComponent();
        Loaded += (_, _) => Redraw();
    }

    /// <summary>Leituras em porcentagem, da mais antiga para a mais recente.</summary>
    public double[]? Samples
    {
        get => (double[]?)GetValue(SamplesProperty);
        set => SetValue(SamplesProperty, value);
    }

    private static void OnSamplesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) =>
        ((UsageChart)d).Redraw();

    private void OnAreaResized(object sender, SizeChangedEventArgs e) => Redraw();

    private void Redraw()
    {
        var largura = Area.ActualWidth;
        var altura = Area.ActualHeight;

        if (largura <= 0 || altura <= 0)
        {
            return;
        }

        DesenharGrade(largura, altura);
        DesenharTraco(largura, altura);
    }

    private void DesenharGrade(double largura, double altura)
    {
        Grade.Children.Clear();
        Escala.Children.Clear();

        var linha = Pincel("BorderBrush2");
        var texto = Pincel("TextSecondaryBrush");

        foreach (var nivel in Niveis)
        {
            var y = altura - altura * nivel / 100.0;

            Grade.Children.Add(new Line
            {
                X1 = 0, X2 = largura, Y1 = y, Y2 = y,
                Stroke = linha,
                StrokeThickness = 1,
                Opacity = nivel is 0 or 100 ? 0.6 : 0.3
            });

            var rotulo = new TextBlock
            {
                Text = $"{nivel:0}%",
                FontSize = 12,
                Foreground = texto,
                Opacity = 0.6,
                HorizontalAlignment = HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Top,
                // Sobe meia linha para o texto ficar centrado no risco.
                Margin = new Thickness(0, y - 8, 0, 0)
            };

            Escala.Children.Add(rotulo);
        }
    }

    private void DesenharTraco(double largura, double altura)
    {
        Traco.Children.Clear();

        if (Samples is not { Length: > 1 } amostras)
        {
            return;
        }

        var passo = largura / (amostras.Length - 1);
        var pontos = new PointCollection(amostras.Length);

        for (var i = 0; i < amostras.Length; i++)
        {
            pontos.Add(new Point(i * passo, altura - altura * Math.Clamp(amostras[i], 0, 100) / 100.0));
        }

        var cor = Pincel("AccentBrush");

        // Area sob a linha: mesma cor do traco, quase transparente, para dar leitura de
        // volume sem competir com a grade.
        var area = new PointCollection(pontos) { new(largura, altura), new(0, altura) };

        Traco.Children.Add(new Polygon
        {
            Points = area,
            Fill = Pincel("AccentTintBrush")
        });

        Traco.Children.Add(new Polyline
        {
            Points = pontos,
            Stroke = cor,
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round
        });

        // Marca a leitura mais recente, que e a que o usuario esta olhando.
        var ultimo = pontos[^1];

        Traco.Children.Add(new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = cor,
            Margin = new Thickness(ultimo.X - 4, ultimo.Y - 4, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Top
        });
    }

    private static Brush Pincel(string chave) =>
        Application.Current?.TryFindResource(chave) as Brush ?? Brushes.Gray;
}
