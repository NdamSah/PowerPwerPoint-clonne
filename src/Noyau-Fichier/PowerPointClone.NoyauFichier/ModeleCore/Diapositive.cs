namespace PowerPointClone.NoyauFichier.ModeleCore;

public sealed class Diapositive
{
    private readonly List<ElementDiapositive> _elements = new();

    public Guid Id { get; init; } = Guid.NewGuid();
    public string Titre { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public IReadOnlyList<ElementDiapositive> Elements => _elements;
    public bool EstVide => _elements.Count == 0;

    public TElement Ajouter<TElement>(TElement element) where TElement : ElementDiapositive
    {
        ArgumentNullException.ThrowIfNull(element);
        if (_elements.Any(e => e.Id == element.Id))
            throw new ArgumentException("Cet élément appartient déjà à la diapositive.", nameof(element));
        _elements.Add(element);
        return element;
    }

    public bool Supprimer(ElementDiapositive element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return _elements.Remove(element);
    }

    public ElementDiapositive? Trouver(Guid id) => _elements.FirstOrDefault(e => e.Id == id);

    public void Vider() => _elements.Clear();

    public Diapositive Cloner()
    {
        var copie = new Diapositive { Titre = Titre, Notes = Notes };
        foreach (var element in _elements)
            copie._elements.Add(element.Cloner());
        return copie;
    }
}
