namespace PowerPointClone.NoyauFichier.UndoRedo;

public interface ICommandeAnnulable
{
    string Libelle { get; }

    void Executer();

    void Annuler();
}
