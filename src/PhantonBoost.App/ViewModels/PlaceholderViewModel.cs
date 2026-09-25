using CommunityToolkit.Mvvm.ComponentModel;

namespace PhantonBoost.App.ViewModels;

/// <summary>
/// Secao ainda nao implementada. Mostra o que vai existir ali e em qual fase,
/// em vez de uma tela vazia ou de um botao que nao faz nada.
/// </summary>
public sealed class PlaceholderViewModel(string title, string purpose, string phase) : ObservableObject
{
    public string Title { get; } = title;

    public string Purpose { get; } = purpose;

    public string Phase { get; } = phase;
}
