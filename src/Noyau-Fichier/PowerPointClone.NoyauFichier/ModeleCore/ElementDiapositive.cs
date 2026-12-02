namespace PowerPointClone.NoyauFichier.ModeleCore;

/// <summary>Élément positionné sur une diapositive (forme, texte, tableau ou image).</summary>
public abstract class ElementDiapositive
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Nom { get; set; } = string.Empty;
    public double X { get; set; }
    public double Y { get; set; }
    public double Largeur { get; set; } = 160;
    public double Hauteur { get; set; } = 90;

    public void DefinirPosition(double x, double y)
    {
        X = x;
        Y = y;
    }

    public void DefinirTaille(double largeur, double hauteur)
    {
        if (largeur <= 0 || hauteur <= 0)
            throw new ArgumentOutOfRangeException(nameof(largeur), "La taille d'un élément doit être positive.");
        Largeur = largeur;
        Hauteur = hauteur;
    }

    public abstract ElementDiapositive Cloner();

    protected TElement CopierCommun<TElement>(TElement cible) where TElement : ElementDiapositive
    {
        cible.Nom = Nom;
        cible.X = X;
        cible.Y = Y;
        cible.Largeur = Largeur;
        cible.Hauteur = Hauteur;
        return cible;
    }
}
