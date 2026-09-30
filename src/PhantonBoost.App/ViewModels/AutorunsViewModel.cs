using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using PhantonBoost.Core.Infrastructure;
using PhantonBoost.Core.Startup;

namespace PhantonBoost.App.ViewModels;

/// <summary>Um programa que sobe com o Windows.</summary>
public sealed partial class StartupItemViewModel : ObservableObject
{
    private bool _aplicando;

    public StartupItemViewModel(StartupItem item)
    {
        Item = item;
        _isEnabled = item.IsEnabled;
    }

    public StartupItem Item { get; private set; }

    public string Name => Path.GetFileNameWithoutExtension(Item.Name);

    public string Command => Item.Command;

    public string SourceLabel => Item.SourceLabel;

    public bool IsProtected => Item.Protected;

    public string? Note => Item.Note;

    public bool HasNote => Item.Note is not null;

    [ObservableProperty]
    private bool _isEnabled;

    [ObservableProperty]
    private string? _failure;

    public bool HasFailure => Failure is not null;

    partial void OnIsEnabledChanged(bool value)
    {
        // Sem a trava, desfazer um toggle que falhou dispararia uma segunda escrita.
        if (_aplicando)
        {
            return;
        }

        Failure = null;

        if (StartupInventory.SetEnabled(Item, value))
        {
            Item = Item with { IsEnabled = value };
            return;
        }

        _aplicando = true;
        IsEnabled = !value;
        _aplicando = false;

        Failure = IsProtected
            ? "Protegido pelo painel."
            : "O Windows recusou a alteracao.";
    }

    partial void OnFailureChanged(string? value) => OnPropertyChanged(nameof(HasFailure));
}

/// <summary>
/// Sub-aba Inicializacao: o que sobe junto com o Windows.
/// <para>
/// Desligar aqui e <b>reversivel</b>. O painel escreve em StartupApproved, o mesmo lugar
/// que o Gerenciador de Tarefas usa: a entrada original continua no registro e volta a
/// valer assim que o interruptor for religado. Em nenhum momento uma entrada e apagada.
/// </para>
/// </summary>
public sealed partial class AutorunsViewModel : ObservableObject, INavigablePage
{
    public ObservableCollection<StartupItemViewModel> Items { get; } = [];

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private string _summary = string.Empty;

    public Task LoadAsync()
    {
        IsLoading = true;

        try
        {
            // Dezenas de leituras de registro e duas pastas: rapido o bastante para nao
            // precisar sair da thread, mas medido antes de decidir isso.
            var itens = StartupInventory.Read();

            Items.Clear();

            foreach (var item in itens)
            {
                var vm = new StartupItemViewModel(item);
                vm.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(StartupItemViewModel.IsEnabled))
                    {
                        AtualizarResumo();
                    }
                };

                Items.Add(vm);
            }

            AtualizarResumo();
        }
        catch (Exception ex)
        {
            AppLog.Error("Falha ao ler a lista de inicializacao.", ex);
            Summary = "Nao foi possivel ler a lista de inicializacao.";
        }
        finally
        {
            IsLoading = false;
        }

        return Task.CompletedTask;
    }

    [RelayCommand]
    private Task RefreshAsync() => LoadAsync();

    private void AtualizarResumo()
    {
        var ligados = Items.Count(i => i.IsEnabled);

        Summary = Items.Count == 0
            ? "Nenhum programa sobe com o Windows."
            : $"{ligados} de {Items.Count} sobem com o Windows.";
    }
}
