using PowerPointClone.NoyauFichier.ImportExportPptx;
using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.FichierOuvrir;

public sealed class ServiceOuvrir
{
    public const int NombreRecentsMaximum = 10;

    private readonly List<string> _recents = new();

    public IReadOnlyList<string> Recents => _recents;

    public event Action<Presentation>? PresentationOuverte;

    public Presentation Ouvrir(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
            throw new ArgumentException("Le chemin du fichier est obligatoire.", nameof(chemin));

        var complet = Path.GetFullPath(chemin);
        if (!File.Exists(complet))
            throw new FileNotFoundException("La présentation est introuvable.", complet);
        if (!string.Equals(Path.GetExtension(complet), ".pptx", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Seuls les fichiers .pptx sont pris en charge.", nameof(chemin));

        Presentation presentation;
        using (var flux = File.OpenRead(complet))
            presentation = LecteurPptx.Lire(flux);

        presentation.CheminFichier = complet;
        if (string.IsNullOrWhiteSpace(presentation.Titre) || presentation.Titre == Presentation.TitreParDefaut)
            presentation.Titre = Path.GetFileNameWithoutExtension(complet);
        presentation.MarquerEnregistree();

        AjouterRecent(complet);
        PresentationOuverte?.Invoke(presentation);
        return presentation;
    }

    public void AjouterRecent(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
            return;
        var complet = Path.GetFullPath(chemin);
        _recents.RemoveAll(c => string.Equals(c, complet, StringComparison.OrdinalIgnoreCase));
        _recents.Insert(0, complet);
        while (_recents.Count > NombreRecentsMaximum)
            _recents.RemoveAt(_recents.Count - 1);
    }

    public void ViderRecents() => _recents.Clear();
}
