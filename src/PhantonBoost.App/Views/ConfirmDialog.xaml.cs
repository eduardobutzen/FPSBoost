using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace PhantonBoost.App.Views;

/// <summary>Uma linha da lista: o nome do que vai mudar e o porque, quando ha um.</summary>
/// <param name="Titulo">O que vai acontecer. E o que se le correndo o olho.</param>
/// <param name="Detalhe">A contrapartida, ou o ganho esperado. Pode faltar.</param>
public sealed record ItemDeConfirmacao(string Titulo, string? Detalhe)
{
    public bool TemDetalhe => !string.IsNullOrWhiteSpace(Detalhe);
}

/// <summary>
/// Confirmacao de acoes que tem contrapartida real. A caixa "Eu entendi" existe de
/// proposito: se o usuario vai trocar seguranca por FPS, a decisao precisa ser dele, e de
/// forma consciente, nao um clique no automatico.
/// <para>
/// A janela tem teto de altura. Sem ele, <c>SizeToContent="Height"</c> crescia ate
/// passar da area de trabalho - catorze contrapartidas bastavam - e empurrava a caixa
/// de aceite e os botoes para fora da tela. Sem barra de titulo e sem redimensionar,
/// "Aplicar" ficava inalcancavel e so o Alt+F4 saia dali.
/// </para>
/// </summary>
public partial class ConfirmDialog : Window
{
    /// <summary>
    /// Quanto da area de trabalho a janela pode ocupar.
    /// <para>
    /// Nao e a altura inteira porque uma caixa colada nas duas bordas da tela nao parece
    /// uma caixa: parece que o programa travou em tela cheia. A folga tambem deixa ver
    /// que ha a janela do painel atras, que e o que situa quem esta decidindo.
    /// </para>
    /// </summary>
    private const double FatiaDaTela = 0.82;

    private ConfirmDialog(string title, string confirmText, bool requireAcknowledge)
    {
        InitializeComponent();

        TitleText.Text = title;
        ConfirmButton.Content = confirmText;

        Acknowledge.Visibility = requireAcknowledge ? Visibility.Visible : Visibility.Collapsed;
        ConfirmButton.IsEnabled = !requireAcknowledge;

        MaxHeight = SystemParameters.WorkArea.Height * FatiaDaTela;
    }

    /// <summary>
    /// Arrasta pela faixa do titulo.
    /// <para>
    /// Mover esta janela importa mais que mover as outras: a lista fala de otimizacoes
    /// que estao marcadas na tela de tras, e conferir uma contra a outra exige poder
    /// sair da frente. Mas so o titulo arrasta - com o gesto na janela inteira,
    /// qualquer clique fora de um controle virava arrasto, inclusive o do rotulo do
    /// aceite.
    /// </para>
    /// </summary>
    private void OnArrastar(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
        }
    }

    /// <summary>
    /// A linha inteira marca a caixa, e nao so o quadrado de 20 pixels.
    /// <para>
    /// E a caixa que destrava o botao: errar o alvo aqui e ficar olhando para um
    /// "Aplicar" apagado sem entender o porque. O proprio <c>CheckBox</c> esta fora do
    /// teste de clique para nao alternar duas vezes quando o clique cai bem nele.
    /// </para>
    /// </summary>
    private void OnAlternarAceite(object sender, MouseButtonEventArgs e)
    {
        Acknowledge.IsChecked = Acknowledge.IsChecked != true;
        e.Handled = true;
    }

    /// <summary>Confirmacao de um texto corrido. O caso das telas que mandam uma frase.</summary>
    public static bool Show(
        Window? owner,
        string title,
        string message,
        string confirmText = "Aplicar",
        bool requireAcknowledge = true)
    {
        var dialog = Criar(owner, title, confirmText, requireAcknowledge);

        dialog.MessageText.Text = message;
        dialog.ItemList.Visibility = Visibility.Collapsed;
        dialog.NoteText.Visibility = Visibility.Collapsed;

        return dialog.ShowDialog() == true;
    }

    /// <summary>
    /// Confirmacao de uma lista, com um recado final fixo.
    /// <para>
    /// As telas que mandam varios itens montavam uma string unica com quebras de linha.
    /// No meio de catorze avisos, o nome da otimizacao e a explicacao dela tinham o
    /// mesmo peso, e nada se achava. Aqui cada item e um item, e a <paramref name="nota"/>
    /// fica fora da rolagem: dizer "tudo isto pode ser desfeito" e o que tira o medo de
    /// clicar, e enterrado no fim da lista ela nunca chegava a quem precisava dela.
    /// </para>
    /// </summary>
    public static bool Show(
        Window? owner,
        string title,
        IReadOnlyList<ItemDeConfirmacao> itens,
        string? nota = null,
        string confirmText = "Aplicar",
        bool requireAcknowledge = true)
    {
        var dialog = Criar(owner, title, confirmText, requireAcknowledge);

        dialog.MessageText.Visibility = Visibility.Collapsed;
        dialog.ItemList.ItemsSource = itens;

        dialog.NoteText.Text = nota ?? string.Empty;
        dialog.NoteText.Visibility = string.IsNullOrWhiteSpace(nota)
            ? Visibility.Collapsed
            : Visibility.Visible;

        return dialog.ShowDialog() == true;
    }

    private static ConfirmDialog Criar(
        Window? owner,
        string title,
        string confirmText,
        bool requireAcknowledge) =>
        new(title, confirmText, requireAcknowledge)
        {
            Owner = owner ?? Application.Current.MainWindow,
        };

    private void OnAcknowledgeChanged(object sender, RoutedEventArgs e) =>
        ConfirmButton.IsEnabled = Acknowledge.IsChecked == true;

    private void OnConfirm(object sender, RoutedEventArgs e) => DialogResult = true;

    private void OnCancel(object sender, RoutedEventArgs e) => DialogResult = false;
}
