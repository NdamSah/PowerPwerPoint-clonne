namespace PowerPointClone.NoyauFichier.UndoRedo;

public sealed class ActionAnnulable : ICommandeAnnulable
{
    private readonly Action _executer;
    private readonly Action _annuler;

    public ActionAnnulable(string libelle, Action executer, Action annuler)
    {
        Libelle = string.IsNullOrWhiteSpace(libelle) ? "Action" : libelle;
        _executer = executer ?? throw new ArgumentNullException(nameof(executer));
        _annuler = annuler ?? throw new ArgumentNullException(nameof(annuler));
    }

    public string Libelle { get; }

    public void Executer() => _executer();

    public void Annuler() => _annuler();
}
