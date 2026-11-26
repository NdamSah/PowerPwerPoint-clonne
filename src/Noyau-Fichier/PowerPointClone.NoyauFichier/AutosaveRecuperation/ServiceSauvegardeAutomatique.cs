using System.Globalization;
using PowerPointClone.NoyauFichier.ImportExportPptx;
using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.AutosaveRecuperation;

public sealed record SauvegardeAutomatique(string Chemin, string Titre, DateTime Date, long TailleOctets);

public sealed class ServiceSauvegardeAutomatique
{
    public const string Prefixe = "autosave_";
    public const string FormatHorodatage = "yyyyMMdd-HHmmss";

    public ServiceSauvegardeAutomatique(string? dossier = null)
    {
        Dossier = dossier ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PowerPointClone",
            "Recuperation");
    }

    public string Dossier { get; }
    public TimeSpan Intervalle { get; set; } = TimeSpan.FromMinutes(5);
    public DateTime? DerniereSauvegarde { get; private set; }
    public int NombreConserve { get; set; } = 10;

    public bool SauvegardeNecessaire(DateTime maintenant) =>
        DerniereSauvegarde is null || maintenant - DerniereSauvegarde.Value >= Intervalle;

    public SauvegardeAutomatique Sauvegarder(Presentation presentation, DateTime? maintenant = null)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        var instant = maintenant ?? DateTime.Now;
        Directory.CreateDirectory(Dossier);

        var titre = string.IsNullOrWhiteSpace(presentation.Titre) ? "sans-titre" : presentation.Titre.Trim();
        var nom = $"{Prefixe}{Uri.EscapeDataString(titre)}_{instant.ToString(FormatHorodatage, CultureInfo.InvariantCulture)}.pptx";
        var chemin = Path.Combine(Dossier, nom);

        EcrivainPptx.Enregistrer(presentation, chemin);
        DerniereSauvegarde = instant;
        Nettoyer();
        return new SauvegardeAutomatique(chemin, titre, instant, new FileInfo(chemin).Length);
    }

    public SauvegardeAutomatique? SauvegarderSiNecessaire(Presentation presentation, DateTime? maintenant = null)
    {
        var instant = maintenant ?? DateTime.Now;
        return SauvegardeNecessaire(instant) ? Sauvegarder(presentation, instant) : null;
    }

    public IReadOnlyList<SauvegardeAutomatique> ListerRecuperables()
    {
        if (!Directory.Exists(Dossier))
            return Array.Empty<SauvegardeAutomatique>();

        return Directory.EnumerateFiles(Dossier, Prefixe + "*.pptx")
            .Select(Decrire)
            .Where(sauvegarde => sauvegarde is not null)
            .Select(sauvegarde => sauvegarde!)
            .OrderByDescending(sauvegarde => sauvegarde.Date)
            .ToList();
    }

    public Presentation Recuperer(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin) || !File.Exists(chemin))
            throw new FileNotFoundException("La sauvegarde automatique est introuvable.", chemin);

        var presentation = LecteurPptx.Lire(chemin);
        presentation.CheminFichier = null;
        presentation.MarquerEnregistree();
        return presentation;
    }

    public Presentation Recuperer(SauvegardeAutomatique sauvegarde)
    {
        ArgumentNullException.ThrowIfNull(sauvegarde);
        return Recuperer(sauvegarde.Chemin);
    }

    public bool Supprimer(SauvegardeAutomatique sauvegarde)
    {
        ArgumentNullException.ThrowIfNull(sauvegarde);
        if (!File.Exists(sauvegarde.Chemin))
            return false;
        File.Delete(sauvegarde.Chemin);
        return true;
    }

    public void Nettoyer()
    {
        var sauvegardes = ListerRecuperables();
        foreach (var ancienne in sauvegardes.Skip(Math.Max(1, NombreConserve)))
            Supprimer(ancienne);
    }

    private static SauvegardeAutomatique? Decrire(string chemin)
    {
        var nom = Path.GetFileNameWithoutExtension(chemin);
        if (!nom.StartsWith(Prefixe, StringComparison.Ordinal))
            return null;

        var reste = nom[Prefixe.Length..];
        var separateur = reste.LastIndexOf('_');
        if (separateur <= 0)
            return null;

        var titre = Uri.UnescapeDataString(reste[..separateur]);
        var horodatage = reste[(separateur + 1)..];
        if (!DateTime.TryParseExact(horodatage, FormatHorodatage, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            return null;

        return new SauvegardeAutomatique(chemin, titre, date, new FileInfo(chemin).Length);
    }
}
