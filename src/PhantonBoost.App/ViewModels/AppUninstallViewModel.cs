using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.App.Services;
using PhantonBoost.App.Views;
using PhantonBoost.Core.Apps;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Tweaks.Apps;

namespace PhantonBoost.App.ViewModels;

/// <summary>Um aplicativo da Store que esta instalado e pode ser removido.</summary>
public sealed partial class AppItemViewModel(RemovableApp catalogo, InstalledApp instalado) : ObservableObject
{
    public RemovableApp Catalog { get; } = catalogo;

    public InstalledApp Installed { get; } = instalado;

    public string Name => Catalog.Name;

    public string Description => Catalog.Description;

    public string? Warning => Catalog.Warning;

    public bool HasWarning => Catalog.Warning is not null;

    public bool Recommended => Catalog.Recommended;

    /// <summary>
    /// Icone do proprio pacote. Nulo quando o manifesto nao traz arte utilizavel; a tela
    /// mostra a inicial do nome no lugar, para a coluna nao ficar desalinhada.
    /// </summary>
    public ImageSource? Icon { get; init; }

    public bool HasIcon => Icon is not null;

    /// <summary>Letra de reserva quando nao ha icone.</summary>
    public string Initial => Name.Length > 0 ? Name[..1].ToUpperInvariant() : "?";

    [ObservableProperty]
    private bool _isSelected;

    [ObservableProperty]
    private string? _result;

    public bool HasResult => Result is not null;

    partial void OnResultChanged(string? value) => OnPropertyChanged(nameof(HasResult));
}

/// <summary>
/// Sub-aba Aplicativos: remove o que veio junto com o Windows.
/// <para>
/// A lista e montada cruzando o que esta instalado com um catalogo fixo de aplicativos
/// que o painel se dispoe a remover. Perguntar ao Windows "o que e removivel?" traria
/// tambem a Microsoft Store, o Edge, os codecs de video e tudo que o usuario instalou
/// por conta propria - por isso a decisao nao e do Windows, e do catalogo.
/// </para>
/// <para>
/// Remove so para o usuario atual, e tudo que sai daqui pode ser reinstalado pela Store.
/// E o unico ponto do Debloat com volta; a limpeza de arquivos nao tem.
/// </para>
/// </summary>
public sealed partial class AppUninstallViewModel : ObservableObject, INavigablePage
{
    public ObservableCollection<AppItemViewModel> Items { get; } = [];

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _isRemoving;

    [ObservableProperty]
    private string _summary = string.Empty;

    [ObservableProperty]
    private string? _resultMessage;

    public bool HasResult => ResultMessage is not null;

    public bool CanRemove => !IsRemoving && Items.Any(i => i.IsSelected);

    public async Task LoadAsync()
    {
        IsLoading = true;

        try
        {
            var instalados = await AppxInventory.ListAsync();
            var porNome = instalados.ToDictionary(a => a.Name, StringComparer.OrdinalIgnoreCase);

            Items.Clear();

            foreach (var doCatalogo in RemovableApps.All)
            {
                if (!porNome.TryGetValue(doCatalogo.Package, out var instalado))
                {
                    // Nao esta na maquina: nao ha o que oferecer.
                    continue;
                }

                // O icone e resolvido aqui, ainda fora da thread da interface: ler o
                // manifesto e varrer a pasta de assets custa disco, e sao dezenas deles.
                var item = new AppItemViewModel(doCatalogo, instalado)
                {
                    Icon = await Task.Run(() => AppIcons.Resolve(instalado))
                };
                item.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(AppItemViewModel.IsSelected))
                    {
                        AtualizarResumo();
                    }
                };

                Items.Add(item);
            }

            AtualizarResumo();
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao listar os aplicativos.", ex);
            Summary = "Nao foi possivel listar os aplicativos.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    /// <summary>Marca os que nao servem para jogar, deixando de fora os que tem aviso.</summary>
    [RelayCommand]
    private void SelectRecommended()
    {
        var recomendados = Items.Where(i => i.Recommended).ToList();
        var marcar = recomendados.Any(i => !i.IsSelected);

        foreach (var item in recomendados)
        {
            item.IsSelected = marcar;
        }
    }

    [RelayCommand(CanExecute = nameof(CanRemove))]
    private async Task RemoveAsync()
    {
        var escolhidos = Items.Where(i => i.IsSelected).ToList();

        if (escolhidos.Count == 0 || !Confirmar(escolhidos))
        {
            return;
        }

        IsRemoving = true;
        ResultMessage = null;

        try
        {
            var removidos = 0;
            var falharam = 0;

            foreach (var item in escolhidos)
            {
                if (await AppxInventory.RemoveAsync(item.Installed))
                {
                    item.Result = "Removido";
                    removidos++;
                }
                else
                {
                    item.Result = "Falhou";
                    falharam++;
                }

                item.IsSelected = false;
            }

            ResultMessage = falharam == 0
                ? $"{removidos} aplicativo(s) removido(s)."
                : $"{removidos} removido(s), {falharam} falhou(aram). Veja o log para o motivo.";
        }
        finally
        {
            IsRemoving = false;
        }

        await LoadAsync();
    }

    private static bool Confirmar(IReadOnlyList<AppItemViewModel> escolhidos)
    {
        var linhas = escolhidos.Select(i =>
            i.HasWarning ? $"- {i.Name}\n  {i.Warning}" : $"- {i.Name}");

        var mensagem = string.Join("\n\n", linhas)
                       + "\n\nA remocao vale so para o seu usuario do Windows. Qualquer um "
                       + "destes pode ser instalado de novo pela Microsoft Store.";

        return ConfirmDialog.Show(
            Application.Current.MainWindow,
            escolhidos.Count == 1 ? "Remover aplicativo" : $"Remover {escolhidos.Count} aplicativos",
            mensagem,
            confirmText: "Remover");
    }

    private void AtualizarResumo()
    {
        var marcados = Items.Count(i => i.IsSelected);

        Summary = Items.Count == 0
            ? "Nenhum aplicativo do catalogo esta instalado."
            : marcados == 0
                ? $"{Items.Count} aplicativo(s) podem ser removidos."
                : $"{marcados} de {Items.Count} selecionado(s).";

        OnPropertyChanged(nameof(CanRemove));
        RemoveCommand.NotifyCanExecuteChanged();
    }

    partial void OnIsRemovingChanged(bool value)
    {
        OnPropertyChanged(nameof(CanRemove));
        RemoveCommand.NotifyCanExecuteChanged();
    }

    partial void OnResultMessageChanged(string? value) => OnPropertyChanged(nameof(HasResult));
}
