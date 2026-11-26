using System.Globalization;
using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.FichierInfosCompte;

public sealed record CompteUtilisateur(string Nom, string Courriel, string Licence)
{
    public static CompteUtilisateur Local => new(Environment.UserName, string.Empty, "Locale");
}

public sealed record InfosPresentation(
    string Titre,
    int NombreDiapositives,
    int NombreElements,
    string? CheminFichier,
    long TailleOctets,
    DateTime DerniereModification,
    bool EstModifiee);

public sealed class ServiceInfosCompte
{
    public ServiceInfosCompte(CompteUtilisateur? compte = null) => Compte = compte ?? CompteUtilisateur.Local;

    public CompteUtilisateur Compte { get; }

    public InfosPresentation ObtenirInfos(Presentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        long taille = 0;
        if (!string.IsNullOrWhiteSpace(presentation.CheminFichier) && File.Exists(presentation.CheminFichier))
            taille = new FileInfo(presentation.CheminFichier).Length;

        return new InfosPresentation(
            presentation.Titre,
            presentation.NombreDiapositives,
            presentation.NombreElements,
            presentation.CheminFichier,
            taille,
            presentation.DerniereModification,
            presentation.EstModifiee);
    }

    public IReadOnlyDictionary<string, string> ObtenirProprietes(Presentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["Titre"] = presentation.Titre,
            ["Auteur"] = presentation.Proprietes.Auteur,
            ["Sujet"] = presentation.Proprietes.Sujet,
            ["Mots-clés"] = presentation.Proprietes.MotsCles,
            ["Entreprise"] = presentation.Proprietes.Entreprise,
            ["Format"] = $"{presentation.Format.Largeur.ToString("0", CultureInfo.InvariantCulture)} × {presentation.Format.Hauteur.ToString("0", CultureInfo.InvariantCulture)} points",
            ["Diapositives"] = presentation.NombreDiapositives.ToString(CultureInfo.InvariantCulture)
        };
    }

    public void AppliquerProprietes(Presentation presentation, IReadOnlyDictionary<string, string> proprietes)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        ArgumentNullException.ThrowIfNull(proprietes);

        var modifie = false;
        foreach (var (cle, valeur) in proprietes)
        {
            switch (cle.ToLowerInvariant())
            {
                case "titre":
                    presentation.Titre = valeur;
                    modifie = true;
                    break;
                case "auteur":
                    presentation.Proprietes.Auteur = valeur;
                    modifie = true;
                    break;
                case "sujet":
                    presentation.Proprietes.Sujet = valeur;
                    modifie = true;
                    break;
                case "mots-clés" or "mots-cles" or "mots clés":
                    presentation.Proprietes.MotsCles = valeur;
                    modifie = true;
                    break;
                case "entreprise":
                    presentation.Proprietes.Entreprise = valeur;
                    modifie = true;
                    break;
            }
        }

        if (modifie)
            presentation.NotifierModification();
    }
}
