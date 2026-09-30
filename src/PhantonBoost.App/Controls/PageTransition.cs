using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PhantonBoost.App.Controls;

/// <summary>
/// Hospeda a pagina atual e faz a troca de aba acontecer com um movimento curto, em vez
/// de o conteudo simplesmente aparecer trocado no quadro seguinte.
/// <para>
/// So a pagina que entra e animada. Animar tambem a que sai exigiria manter dois visuais
/// vivos ao mesmo tempo e dobraria o custo de layout numa tela que acabou de ser
/// otimizada; e a espera antes de a nova aba aparecer e justamente o que deixa a
/// navegacao com cara de lenta.
/// </para>
/// <para>
/// A curva e a mesma que o resto do app usa (CubicEase). Ja a duracao e a distancia sao
/// 30% maiores que os 0,18s e 10px dos outros controles: o movimento curto que serve para
/// um toggle passava despercebido numa troca de pagina inteira. Os dois crescem juntos de
/// proposito - mexer so na duracao deixaria arrastado, so na distancia deixaria brusco.
/// </para>
/// </summary>
public sealed class PageTransition : ContentControl
{
    private static readonly Duration Tempo = new(TimeSpan.FromSeconds(0.234));

    /// <summary>
    /// Quanto a pagina sobe ao entrar: o suficiente para dar direcao ao movimento, pouco o
    /// bastante para nao parecer que a tela pulou.
    /// </summary>
    private const double Subida = 13;

    private readonly TranslateTransform _deslocamento = new();

    public PageTransition()
    {
        // Transform proprio e nao compartilhado: um transform vindo de recurso pode estar
        // congelado, e animar um Freezable congelado lanca em tempo de execucao.
        RenderTransform = _deslocamento;
    }

    protected override void OnContentChanged(object oldContent, object newContent)
    {
        base.OnContentChanged(oldContent, newContent);

        if (newContent is null)
        {
            return;
        }

        var curva = new CubicEase { EasingMode = EasingMode.EaseOut };

        BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Tempo) { EasingFunction = curva });

        _deslocamento.BeginAnimation(
            TranslateTransform.YProperty,
            new DoubleAnimation(Subida, 0, Tempo) { EasingFunction = curva });
    }
}
