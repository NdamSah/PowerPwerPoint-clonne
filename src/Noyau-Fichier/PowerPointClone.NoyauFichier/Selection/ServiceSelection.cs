using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.Selection;

public sealed class ServiceSelection
{
    private readonly List<ElementDiapositive> _elements = new();

    public IReadOnlyList<ElementDiapositive> Elements => _elements;
    public int Compte => _elements.Count;
    public bool EstVide => _elements.Count == 0;

    public event EventHandler? SelectionModifiee;

    public void Selectionner(ElementDiapositive element)
    {
        ArgumentNullException.ThrowIfNull(element);
        _elements.Clear();
        _elements.Add(element);
        SelectionModifiee?.Invoke(this, EventArgs.Empty);
    }

    public bool Ajouter(ElementDiapositive element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (EstSelectionne(element))
            return false;
        _elements.Add(element);
        SelectionModifiee?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool Retirer(ElementDiapositive element)
    {
        ArgumentNullException.ThrowIfNull(element);
        if (!_elements.Remove(element))
            return false;
        SelectionModifiee?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public bool Basculer(ElementDiapositive element) =>
        EstSelectionne(element) ? Retirer(element) : Ajouter(element);

    public void ToutSelectionner(IEnumerable<ElementDiapositive> elements)
    {
        ArgumentNullException.ThrowIfNull(elements);
        _elements.Clear();
        _elements.AddRange(elements.Distinct());
        SelectionModifiee?.Invoke(this, EventArgs.Empty);
    }

    public bool EstSelectionne(ElementDiapositive element) => _elements.Contains(element);

    public void Vider()
    {
        if (_elements.Count == 0)
            return;
        _elements.Clear();
        SelectionModifiee?.Invoke(this, EventArgs.Empty);
    }
}
