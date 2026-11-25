namespace PowerPointClone.NoyauFichier.ModeleCore;

public sealed class Presentation
{
    public const string TitreParDefaut = "Présentation sans titre";

    private readonly List<Diapositive> _diapositives = new();

    public Guid Id { get; init; } = Guid.NewGuid();
    public string Titre { get; set; } = TitreParDefaut;
    public FormatDiapositive Format { get; set; } = FormatDiapositive.SeizeNeuvieme;
    public ProprietesDocument Proprietes { get; } = new();
    public string? CheminFichier { get; set; }
    public bool EstModifiee { get; private set; }
    public DateTime DerniereModification { get; private set; } = DateTime.Now;
    public int IndexDiapositiveCourante { get; set; }
    public IReadOnlyList<Diapositive> Diapositives => _diapositives;
    public int NombreDiapositives => _diapositives.Count;
    public int NombreElements => _diapositives.Sum(d => d.Elements.Count);

    public Diapositive? DiapositiveCourante =>
        IndexDiapositiveCourante >= 0 && IndexDiapositiveCourante < _diapositives.Count
            ? _diapositives[IndexDiapositiveCourante]
            : null;

    public event EventHandler? Modifiee;

    public Diapositive AjouterDiapositive(int? index = null, Diapositive? diapositive = null)
    {
        var nouvelle = diapositive ?? new Diapositive();
        var position = index ?? _diapositives.Count;
        if (position < 0 || position > _diapositives.Count)
            throw new ArgumentOutOfRangeException(nameof(index), "L'index de la nouvelle diapositive est hors limites.");
        if (_diapositives.Any(d => d.Id == nouvelle.Id))
            throw new ArgumentException("Cette diapositive est déjà présente.", nameof(diapositive));
        _diapositives.Insert(position, nouvelle);
        IndexDiapositiveCourante = position;
        NotifierModification();
        return nouvelle;
    }

    public bool SupprimerDiapositive(Diapositive diapositive)
    {
        ArgumentNullException.ThrowIfNull(diapositive);
        var index = _diapositives.IndexOf(diapositive);
        if (index < 0)
            return false;
        _diapositives.RemoveAt(index);
        IndexDiapositiveCourante = _diapositives.Count == 0 ? -1 : Math.Min(IndexDiapositiveCourante, _diapositives.Count - 1);
        NotifierModification();
        return true;
    }

    public void DeplacerDiapositive(int indexSource, int indexDestination)
    {
        if (indexSource < 0 || indexSource >= _diapositives.Count)
            throw new ArgumentOutOfRangeException(nameof(indexSource), "La diapositive à déplacer est hors limites.");
        if (indexDestination < 0 || indexDestination >= _diapositives.Count)
            throw new ArgumentOutOfRangeException(nameof(indexDestination), "La destination est hors limites.");
        var diapositive = _diapositives[indexSource];
        _diapositives.RemoveAt(indexSource);
        _diapositives.Insert(indexDestination, diapositive);
        IndexDiapositiveCourante = indexDestination;
        NotifierModification();
    }

    public void NotifierModification()
    {
        EstModifiee = true;
        DerniereModification = DateTime.Now;
        Proprietes.ModifieLe = DerniereModification;
        Modifiee?.Invoke(this, EventArgs.Empty);
    }

    public void MarquerEnregistree() => EstModifiee = false;
}
