using System.Windows.Input;

namespace PowerPointClone.NoyauFichier.RubanFichier;

public sealed class RelayCommande : ICommand
{
    private readonly Action _executer;
    private readonly Func<bool>? _peutExecuter;

    public RelayCommande(Action executer, Func<bool>? peutExecuter = null)
    {
        _executer = executer ?? throw new ArgumentNullException(nameof(executer));
        _peutExecuter = peutExecuter;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _peutExecuter?.Invoke() ?? true;

    public void Execute(object? parameter) => _executer();

    public void Actualiser() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
