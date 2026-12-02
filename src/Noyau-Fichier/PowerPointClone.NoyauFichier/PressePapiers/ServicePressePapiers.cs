using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.PressePapiers;

public sealed class ServicePressePapiers
{
    public const double DecalageParDefaut = 12;

    private readonly List<ElementDiapositive> _contenu = new();

    public IReadOnlyList<ElementDiapositive> Contenu => _contenu;
    public bool EstVide => _contenu.Count == 0;

    public void Copier(IEnumerable<ElementDiapositive> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        _contenu.Clear();
        _contenu.AddRange(elements.Select(element => element.Cloner()));
    }

    public int Couper(IEnumerable<ElementDiapositive> elements, Diapositive diapositive)
    {
        ArgumentNullException.ThrowIfNull(elements);
        ArgumentNullException.ThrowIfNull(diapositive);
        var liste = elements.ToList();
        if (liste.Count == 0)
            return 0;
        Copier(liste);
        return liste.Count(element => diapositive.Supprimer(element));
    }

    public IReadOnlyList<ElementDiapositive> Coller(Diapositive diapositive, double decalage = DecalageParDefaut)
    {
        ArgumentNullException.ThrowIfNull(diapositive);
        if (EstVide)
            return Array.Empty<ElementDiapositive>();

        var colles = new List<ElementDiapositive>();
        foreach (var modele in _contenu)
        {
            var copie = modele.Cloner();
            copie.DefinirPosition(modele.X + decalage, modele.Y + decalage);
            diapositive.Ajouter(copie);
            colles.Add(copie);
        }

        Copier(colles);
        return colles;
    }

    public void Vider() => _contenu.Clear();
}
