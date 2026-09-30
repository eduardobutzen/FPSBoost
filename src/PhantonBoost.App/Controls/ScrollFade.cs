using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PhantonBoost.App.Controls;

/// <summary>
/// Degrade no rodape de uma area rolavel, avisando que ha mais conteudo abaixo.
/// <para>
/// So aparece quando ha de fato o que rolar, e some ao chegar no fim. Um degrade fixo
/// seria enfeite: ele estaria la tanto no meio da lista quanto no ultimo item, e nao
/// diria nada ao usuario - que e justamente o problema que ele existe para resolver.
/// </para>
/// <para>
/// Desenhado como Adorner, e nao como elemento irmao dentro de um Grid. Adorner fica numa
/// camada propria, acima do conteudo, sem entrar na conta do layout: da para ligar o
/// efeito em qualquer ScrollViewer ja existente com um atributo, sem reorganizar a
/// marcacao de nenhuma tela.
/// </para>
/// </summary>
public static class ScrollFade
{
    /// <summary>Liga o degrade num ScrollViewer.</summary>
    public static readonly DependencyProperty EnabledProperty =
        DependencyProperty.RegisterAttached(
            "Enabled", typeof(bool), typeof(ScrollFade), new PropertyMetadata(false, AoLigar));

    /// <summary>
    /// Cor para onde o degrade caminha. Precisa ser a do fundo que esta atras da lista,
    /// senao aparece uma faixa cinza em vez de um desvanecimento. Transparente significa
    /// "use o fundo da janela".
    /// </summary>
    public static readonly DependencyProperty ColorProperty =
        DependencyProperty.RegisterAttached(
            "Color", typeof(Color), typeof(ScrollFade), new PropertyMetadata(Colors.Transparent));

    public static void SetEnabled(DependencyObject alvo, bool valor) => alvo.SetValue(EnabledProperty, valor);

    public static bool GetEnabled(DependencyObject alvo) => (bool)alvo.GetValue(EnabledProperty);

    public static void SetColor(DependencyObject alvo, Color valor) => alvo.SetValue(ColorProperty, valor);

    public static Color GetColor(DependencyObject alvo) => (Color)alvo.GetValue(ColorProperty);

    private static void AoLigar(DependencyObject alvo, DependencyPropertyChangedEventArgs e)
    {
        if (alvo is not ScrollViewer rolagem || !Equals(e.NewValue, true))
        {
            return;
        }

        if (rolagem.IsLoaded)
        {
            Prender(rolagem);
        }

        rolagem.Loaded += (s, _) => Prender((ScrollViewer)s);
    }

    private static void Prender(ScrollViewer rolagem)
    {
        var camada = AdornerLayer.GetAdornerLayer(rolagem);

        if (camada is null || camada.GetAdorners(rolagem)?.OfType<Desvanecimento>().Any() == true)
        {
            return;
        }

        camada.Add(new Desvanecimento(rolagem));
    }

    private sealed class Desvanecimento : Adorner
    {
        private const double Altura = 56;

        /// <summary>Curta: o aviso tem de acompanhar a rolagem, nao vir atrasado.</summary>
        private static readonly Duration Tempo = new(TimeSpan.FromSeconds(0.15));

        private readonly ScrollViewer _rolagem;

        private bool _visivel;

        public Desvanecimento(ScrollViewer rolagem) : base(rolagem)
        {
            _rolagem = rolagem;

            // Sem isto o degrade roubaria os cliques dos ultimos itens da lista.
            IsHitTestVisible = false;
            Opacity = 0;

            _rolagem.ScrollChanged += (_, _) => Reavaliar();
            _rolagem.SizeChanged += (_, _) =>
            {
                InvalidateVisual();
                Reavaliar();
            };

            Reavaliar();
        }

        protected override void OnRender(DrawingContext contexto)
        {
            var largura = _rolagem.ActualWidth - LarguraDaBarra();
            var altura = _rolagem.ActualHeight;

            if (largura <= 0 || altura <= 0)
            {
                return;
            }

            var cor = CorDeFundo();

            var pincel = new LinearGradientBrush(
                Color.FromArgb(0, cor.R, cor.G, cor.B),
                cor,
                new Point(0, 0),
                new Point(0, 1));

            pincel.Freeze();

            contexto.DrawRectangle(pincel, null, new Rect(0, altura - Altura, largura, Altura));
        }

        /// <summary>
        /// A barra de rolagem fica de fora: passar o degrade por cima dela daria a
        /// impressao de que a propria barra esta sumindo.
        /// </summary>
        private double LarguraDaBarra()
        {
            if (_rolagem.ComputedVerticalScrollBarVisibility != Visibility.Visible)
            {
                return 0;
            }

            // Lido da arvore em vez de fixado em codigo: a largura mora no tema, e um dia
            // pode mudar la.
            return Barra(_rolagem)?.ActualWidth ?? 0;
        }

        private static ScrollBar? Barra(DependencyObject raiz)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(raiz); i++)
            {
                var filho = VisualTreeHelper.GetChild(raiz, i);

                if (filho is ScrollBar { Orientation: Orientation.Vertical } barra)
                {
                    return barra;
                }

                if (Barra(filho) is { } achada)
                {
                    return achada;
                }
            }

            return null;
        }

        private Color CorDeFundo()
        {
            var escolhida = GetColor(_rolagem);

            if (escolhida.A != 0)
            {
                return escolhida;
            }

            return Application.Current?.TryFindResource("BgColor") is Color padrao
                ? padrao
                : Color.FromRgb(0x14, 0x14, 0x14);
        }

        private void Reavaliar()
        {
            // Uma margem de um pixel evita o degrade piscando no fim da lista por causa
            // de arredondamento de subpixel.
            var temMaisAbaixo = _rolagem.ScrollableHeight - _rolagem.VerticalOffset > 1;

            if (temMaisAbaixo == _visivel)
            {
                return;
            }

            _visivel = temMaisAbaixo;

            BeginAnimation(OpacityProperty, new DoubleAnimation(temMaisAbaixo ? 1 : 0, Tempo)
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }
    }
}
