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
/// reclamar - por uma linha, seis riscos de grade e seis rotulos.
/// </para>
/// <para>
/// Regra que nao pode ser quebrada aqui: o que o codigo desenha vai sempre em Canvas.
/// Canvas nao soma o conteudo ao tamanho desejado. Numa versao anterior os rotulos iam
/// num Grid, e desenhar na altura H fazia o controle pedir H de altura; o pai crescia, o
/// SizeChanged disparava de novo, e o layout entrava em laco infinito.
/// </para>
/// </summary>
public partial class UsageChart : UserControl
{
    private static readonly double[] Niveis = [100, 80, 60, 40, 20, 0];

    private const double LarguraEscala = 52;

    public static readonly DependencyProperty SamplesProperty =
        DependencyProperty.Register(nameof(Samples), typeof(double[]), typeof(UsageChart),
            new PropertyMetadata(null, OnSamplesChanged));

    private bool _desenhando;
    private Size _ultimoTamanho;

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

    private void OnAreaResized(object sender, SizeChangedEventArgs e)
    {
        // Redesenhar so quando o tamanho muda de verdade. Sem isso, qualquer reentrada de
        // layout viraria trabalho repetido a cada passe.
        if (e.NewSize == _ultimoTamanho)
        {
            return;
        }

        _ultimoTamanho = e.NewSize;
        Redraw();
    }

    private void Redraw()
    {
        if (_desenhando)
        {
            return;
        }

        var largura = Area.ActualWidth;
        var altura = Area.ActualHeight;

        if (largura <= 0 || altura <= 0)
        {
            return;
        }

        _desenhando = true;

        try
        {
            DesenharGrade(largura, altura);
            DesenharTraco(largura, altura);
        }
        finally
        {
            _desenhando = false;
        }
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
                X1 = 0,
                X2 = largura,
                Y1 = y,
                Y2 = y,
                Stroke = linha,
                StrokeThickness = 1,
                Opacity = nivel is 0 or 100 ? 0.55 : 0.25
            });

            var rotulo = new TextBlock
            {
                Text = $"{nivel:0}%",
                FontSize = 12,
                Foreground = texto,
                Opacity = 0.6,
                Width = LarguraEscala - 10,
                TextAlignment = TextAlignment.Right
            };

            const double MeiaLinha = 8;
            const double AlturaTexto = 16;

            Canvas.SetLeft(rotulo, 0);

            // Centra o texto no risco, mas sem deixar sair da area: o rotulo de 100% fica
            // no topo, e subir meia linha ali o cortava pela metade.
            Canvas.SetTop(rotulo, Math.Clamp(y - MeiaLinha, 0, Math.Max(0, altura - AlturaTexto)));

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
            Stroke = Pincel("AccentBrush"),
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round
        });

        // Marca a leitura mais recente, que e a que o usuario esta olhando.
        var ultimo = pontos[^1];

        var ponta = new Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = Pincel("AccentBrush")
        };

        Canvas.SetLeft(ponta, ultimo.X - 4);
        Canvas.SetTop(ponta, ultimo.Y - 4);

        Traco.Children.Add(ponta);
    }

    private static Brush Pincel(string chave) =>
        Application.Current?.TryFindResource(chave) as Brush ?? Brushes.Gray;
}
