namespace PowerPointClone.NoyauFichier.ModeleCore;

public sealed class TableauDiapositive : ElementDiapositive
{
    private readonly List<List<string>> _cellules = new();

    public TableauDiapositive(int lignes = 3, int colonnes = 3)
    {
        if (lignes < 1)
            throw new ArgumentOutOfRangeException(nameof(lignes), "Un tableau doit contenir au moins une ligne.");
        if (colonnes < 1)
            throw new ArgumentOutOfRangeException(nameof(colonnes), "Un tableau doit contenir au moins une colonne.");
        for (var ligne = 0; ligne < lignes; ligne++)
            _cellules.Add(Enumerable.Repeat(string.Empty, colonnes).ToList());
    }

    public int Lignes => _cellules.Count;

    public int Colonnes => _cellules[0].Count;

    public string LireCellule(int ligne, int colonne)
    {
        VerifierIndices(ligne, colonne);
        return _cellules[ligne][colonne];
    }

    public void DefinirCellule(int ligne, int colonne, string valeur)
    {
        VerifierIndices(ligne, colonne);
        _cellules[ligne][colonne] = valeur ?? string.Empty;
    }

    public void AjouterLigne() => _cellules.Add(Enumerable.Repeat(string.Empty, Colonnes).ToList());

    public void AjouterColonne()
    {
        foreach (var ligne in _cellules)
            ligne.Add(string.Empty);
    }

    public override ElementDiapositive Cloner()
    {
        var copie = new TableauDiapositive(Lignes, Colonnes);
        for (var ligne = 0; ligne < Lignes; ligne++)
            for (var colonne = 0; colonne < Colonnes; colonne++)
                copie._cellules[ligne][colonne] = _cellules[ligne][colonne];
        return CopierCommun(copie);
    }

    private void VerifierIndices(int ligne, int colonne)
    {
        if (ligne < 0 || ligne >= Lignes)
            throw new ArgumentOutOfRangeException(nameof(ligne), "La ligne demandée est hors limites.");
        if (colonne < 0 || colonne >= Colonnes)
            throw new ArgumentOutOfRangeException(nameof(colonne), "La colonne demandée est hors limites.");
    }
}
