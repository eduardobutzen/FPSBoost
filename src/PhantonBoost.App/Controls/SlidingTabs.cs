using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PhantonBoost.App.Controls;

/// <summary>
/// Abas em texto puro, com um realce que segue o mouse e um sublinhado que desliza ate a
/// aba escolhida. Nenhum dos dois aparece de repente: os dois animam posicao e largura ao
/// mesmo tempo, que e o que da a impressao de um unico objeto se movendo pela faixa.
/// <para>
/// Montado inteiro em codigo, sem XAML. Alem de o controle ser pequeno demais para
/// justificar um arquivo de marcacao, isso elimina a possibilidade de o par
/// .xaml/.xaml.cs sair de sincronia - defeito que ja custou uma tela inteira em branco
/// neste projeto, porque compila sem aviso nenhum.
/// </para>
/// </summary>
public sealed class SlidingTabs : UserControl
{
    /// <summary>Mesma duracao e curva nos dois indicadores: eles precisam parecer um so.</summary>
    private static readonly Duration Tempo = new(TimeSpan.FromSeconds(0.3));

    private const double AlturaAba = 30;

    /// <summary>Distancia entre o texto e o sublinhado.</summary>
    private const double FolgaSublinhado = 8;

    public static readonly DependencyProperty ItemsSourceProperty =
        DependencyProperty.Register(nameof(ItemsSource), typeof(IEnumerable), typeof(SlidingTabs),
            new PropertyMetadata(null, (d, _) => ((SlidingTabs)d).Reconstruir()));

    public static readonly DependencyProperty SelectedItemProperty =
        DependencyProperty.Register(nameof(SelectedItem), typeof(object), typeof(SlidingTabs),
            new PropertyMetadata(null, (d, _) => ((SlidingTabs)d).AtualizarSelecao(animar: true)));

    /// <summary>Executado com a aba clicada. Quem manda na selecao continua sendo o ViewModel.</summary>
    public static readonly DependencyProperty CommandProperty =
        DependencyProperty.Register(nameof(Command), typeof(ICommand), typeof(SlidingTabs),
            new PropertyMetadata(null));

    /// <summary>Propriedade de onde sai o texto de cada aba.</summary>
    public static readonly DependencyProperty DisplayMemberPathProperty =
        DependencyProperty.Register(nameof(DisplayMemberPath), typeof(string), typeof(SlidingTabs),
            new PropertyMetadata("Title", (d, _) => ((SlidingTabs)d).Reconstruir()));

    private readonly StackPanel _faixa = new() { Orientation = Orientation.Horizontal };
    private readonly Border _realce = new();
    private readonly Border _sublinhado = new();
    private readonly TranslateTransform _realceX = new();
    private readonly TranslateTransform _sublinhadoX = new();
    private readonly List<Border> _abas = [];

    private bool _primeiraVez = true;

    public SlidingTabs()
    {
        _realce.Height = AlturaAba;
        _realce.CornerRadius = new CornerRadius(6);
        _realce.HorizontalAlignment = HorizontalAlignment.Left;
        _realce.VerticalAlignment = VerticalAlignment.Top;
        _realce.Opacity = 0;
        _realce.Width = 0;
        _realce.IsHitTestVisible = false;
        _realce.RenderTransform = _realceX;

        _sublinhado.Height = 2;
        _sublinhado.HorizontalAlignment = HorizontalAlignment.Left;
        _sublinhado.VerticalAlignment = VerticalAlignment.Bottom;
        _sublinhado.Width = 0;
        _sublinhado.IsHitTestVisible = false;
        _sublinhado.RenderTransform = _sublinhadoX;

        _faixa.Margin = new Thickness(0, 0, 0, FolgaSublinhado);

        var raiz = new Grid { HorizontalAlignment = HorizontalAlignment.Left };
        raiz.Children.Add(_realce);
        raiz.Children.Add(_faixa);
        raiz.Children.Add(_sublinhado);

        Content = raiz;
        HorizontalAlignment = HorizontalAlignment.Left;

        Loaded += (_, _) =>
        {
            Pintar();
            AtualizarSelecao(animar: false);
        };

        // O texto so tem largura depois de medido; sem isso o sublinhado nasceria com
        // largura zero e so acertaria no primeiro clique.
        _faixa.SizeChanged += (_, _) => AtualizarSelecao(animar: !_primeiraVez);
    }

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    public object? SelectedItem
    {
        get => GetValue(SelectedItemProperty);
        set => SetValue(SelectedItemProperty, value);
    }

    public ICommand? Command
    {
        get => (ICommand?)GetValue(CommandProperty);
        set => SetValue(CommandProperty, value);
    }

    public string DisplayMemberPath
    {
        get => (string)GetValue(DisplayMemberPathProperty);
        set => SetValue(DisplayMemberPathProperty, value);
    }

    private void Reconstruir()
    {
        _faixa.Children.Clear();
        _abas.Clear();
        _primeiraVez = true;

        if (ItemsSource is null)
        {
            return;
        }

        foreach (var item in ItemsSource)
        {
            var texto = new TextBlock
            {
                Text = Rotulo(item),
                FontSize = 14,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            var aba = new Border
            {
                // Fundo transparente e nao nulo: sem ele a borda nao recebe o mouse e o
                // realce so apareceria em cima das letras.
                Background = Brushes.Transparent,
                Padding = new Thickness(12, 0, 12, 0),
                Height = AlturaAba,
                Cursor = Cursors.Hand,
                Margin = new Thickness(0, 0, 6, 0),
                Child = texto,
                Tag = item
            };

            aba.MouseEnter += (s, _) => MostrarRealce((Border)s);
            aba.MouseLeave += (_, _) => EsconderRealce();
            aba.MouseLeftButtonUp += (s, _) => Escolher(((Border)s).Tag);

            _faixa.Children.Add(aba);
            _abas.Add(aba);
        }

        if (IsLoaded)
        {
            Pintar();
            AtualizarSelecao(animar: false);
        }
    }

    private void Escolher(object? item)
    {
        if (item is null)
        {
            return;
        }

        if (Command is { } comando && comando.CanExecute(item))
        {
            comando.Execute(item);
        }

        // Tambem move o sublinhado na hora: se quem hospeda demorar para responder, a aba
        // nao pode ficar parecendo que ignorou o clique.
        SelectedItem = item;
    }

    private void MostrarRealce(Border aba)
    {
        var (esquerda, largura) = Medida(aba);

        Deslizar(_realceX, _realce, esquerda, largura, animar: true);
        _realce.BeginAnimation(OpacityProperty, new DoubleAnimation(1, Tempo) { EasingFunction = Curva() });
    }

    private void EsconderRealce() =>
        _realce.BeginAnimation(OpacityProperty, new DoubleAnimation(0, Tempo) { EasingFunction = Curva() });

    private void AtualizarSelecao(bool animar)
    {
        var escolhida = _abas.FirstOrDefault(a => Equals(a.Tag, SelectedItem)) ?? _abas.FirstOrDefault();

        if (escolhida is null || escolhida.ActualWidth <= 0)
        {
            return;
        }

        var (esquerda, largura) = Medida(escolhida);

        Deslizar(_sublinhadoX, _sublinhado, esquerda, largura, animar && !_primeiraVez);
        _primeiraVez = false;

        foreach (var aba in _abas)
        {
            if (aba.Child is TextBlock texto)
            {
                texto.Foreground = aba == escolhida ? Pincel("TextPrimaryBrush") : Pincel("TextSecondaryBrush");
            }
        }
    }

    private (double Esquerda, double Largura) Medida(Border aba) =>
        (aba.TranslatePoint(new Point(0, 0), _faixa).X, aba.ActualWidth);

    /// <summary>
    /// Move e redimensiona ao mesmo tempo. Animar so a posicao faria o indicador escorregar
    /// com o tamanho errado e corrigir a largura num salto no fim.
    /// </summary>
    private static void Deslizar(TranslateTransform transform, Border alvo, double esquerda, double largura, bool animar)
    {
        if (!animar)
        {
            transform.BeginAnimation(TranslateTransform.XProperty, null);
            alvo.BeginAnimation(WidthProperty, null);

            transform.X = esquerda;
            alvo.Width = largura;

            return;
        }

        transform.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(esquerda, Tempo) { EasingFunction = Curva() });

        alvo.BeginAnimation(WidthProperty,
            new DoubleAnimation(largura, Tempo) { EasingFunction = Curva() });
    }

    private void Pintar()
    {
        _realce.Background = Pincel("SurfaceHoverBrush");
        _sublinhado.Background = Pincel("AccentBrush");
    }

    private static CubicEase Curva() => new() { EasingMode = EasingMode.EaseOut };

    private string Rotulo(object item)
    {
        var propriedade = item.GetType().GetProperty(DisplayMemberPath);

        return propriedade?.GetValue(item)?.ToString() ?? item.ToString() ?? string.Empty;
    }

    private static Brush Pincel(string chave) =>
        Application.Current?.TryFindResource(chave) as Brush ?? Brushes.Gray;
}
