using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.Core.Infrastructure;

namespace PhantonBoost.App.ViewModels;

/// <summary>Uma sub-aba do Debloat.</summary>
public sealed class DebloatTab(string title, string subtitle, ObservableObject page)
{
    public string Title { get; } = title;

    /// <summary>Uma linha dizendo o que a sub-aba faz, exibida sob o titulo da pagina.</summary>
    public string Subtitle { get; } = subtitle;

    public ObservableObject Page { get; } = page;

    /// <summary>
    /// Carregada sob demanda. Listar os aplicativos da Store leva alguns segundos e
    /// passa pelo PowerShell; fazer isso ao abrir o Debloat cobraria esse preco de quem
    /// so queria limpar arquivo temporario.
    /// </summary>
    public bool Loaded { get; set; }
}

/// <summary>
/// Aba Debloat. Hospeda tres frentes que compartilham o mesmo objetivo - tirar do caminho
/// o que o Windows carrega sem ser pedido - mas que mexem em coisas bem diferentes:
/// arquivo em disco, programas que sobem no boot e aplicativos da Store.
/// </summary>
public sealed partial class DebloatViewModel : ObservableObject, INavigablePage
{
    public DebloatViewModel()
    {
        Tabs =
        [
            new DebloatTab("Limpeza", "Libera espaco em disco apagando arquivos temporarios.",
                new SystemCleanerViewModel()),

            new DebloatTab("Inicializacao", "Controla o que sobe junto com o Windows.",
                new AutorunsViewModel()),

            new DebloatTab("Aplicativos", "Remove aplicativos que vieram com o Windows.",
                new AppUninstallViewModel())
        ];

        CurrentTab = Tabs[0];
    }

    public IReadOnlyList<DebloatTab> Tabs { get; }

    [ObservableProperty]
    private DebloatTab _currentTab;

    public ObservableObject CurrentPage => CurrentTab.Page;

    public string CurrentSubtitle => CurrentTab.Subtitle;

    public Task LoadAsync() => CarregarAsync(CurrentTab);

    [RelayCommand]
    private async Task SelectAsync(DebloatTab tab)
    {
        CurrentTab = tab;
        await CarregarAsync(tab);
    }

    private static async Task CarregarAsync(DebloatTab tab)
    {
        if (tab.Page is not INavigablePage pagina)
        {
            return;
        }

        // Relê ao voltar para a aba: o sistema muda por fora do painel, e mostrar o
        // retrato antigo seria pior que demorar um instante.
        try
        {
            await pagina.LoadAsync();
            tab.Loaded = true;
        }
        catch (Exception ex)
        {
            AppLog.Error($"Falha ao carregar a sub-aba {tab.Title}.", ex);
        }
    }

    partial void OnCurrentTabChanged(DebloatTab? oldValue, DebloatTab newValue)
    {
        OnPropertyChanged(nameof(CurrentPage));
        OnPropertyChanged(nameof(CurrentSubtitle));
    }
}
