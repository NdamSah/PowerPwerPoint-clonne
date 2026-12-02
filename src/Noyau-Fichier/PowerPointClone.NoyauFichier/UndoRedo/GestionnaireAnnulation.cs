namespace PowerPointClone.NoyauFichier.UndoRedo;

public sealed class GestionnaireAnnulation
{
    private readonly Stack<ICommandeAnnulable> _aAnnuler = new();
    private readonly Stack<ICommandeAnnulable> _aRetablir = new();
    private int _capacite = 100;

    public int Capacite
    {
        get => _capacite;
        set => _capacite = Math.Max(1, value);
    }

    public bool EstAnnulable => _aAnnuler.Count > 0;
    public bool EstRetablissable => _aRetablir.Count > 0;
    public string? LibelleAnnuler => EstAnnulable ? _aAnnuler.Peek().Libelle : null;
    public string? LibelleRetablir => EstRetablissable ? _aRetablir.Peek().Libelle : null;

    public event EventHandler? HistoriqueModifie;

    public void Executer(ICommandeAnnulable commande)
    {
        ArgumentNullException.ThrowIfNull(commande);
        commande.Executer();
        Enregistrer(commande);
    }

    public void Enregistrer(ICommandeAnnulable commande)
    {
        ArgumentNullException.ThrowIfNull(commande);
        _aAnnuler.Push(commande);
        _aRetablir.Clear();
        Tronquer();
        HistoriqueModifie?.Invoke(this, EventArgs.Empty);
    }

    public bool Annuler()
    {
        if (!EstAnnulable)
            return false;
        var commande = _aAnnuler.Pop();
        commande.Annuler();
        _aRetablir.Push(commande);
        HistoriqueModifie?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool Retablir()
    {
        if (!EstRetablissable)
            return false;
        var commande = _aRetablir.Pop();
        commande.Executer();
        _aAnnuler.Push(commande);
        HistoriqueModifie?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void Vider()
    {
        _aAnnuler.Clear();
        _aRetablir.Clear();
        HistoriqueModifie?.Invoke(this, EventArgs.Empty);
    }

    private void Tronquer()
    {
        if (_aAnnuler.Count <= _capacite)
            return;
        var conservees = _aAnnuler.Take(_capacite).Reverse().ToArray();
        _aAnnuler.Clear();
        foreach (var commande in conservees)
            _aAnnuler.Push(commande);
    }
}
