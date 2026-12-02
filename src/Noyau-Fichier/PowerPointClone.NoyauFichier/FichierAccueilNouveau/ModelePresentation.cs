namespace PowerPointClone.NoyauFichier.FichierAccueilNouveau;

public sealed record ModelePresentation(string Nom, string Description, bool AjouteDiapositiveTitre, bool AjouteContenu);

public static class ModelesPresentation
{
    public static IReadOnlyList<ModelePresentation> Tous { get; } = new[]
    {
        new ModelePresentation("Vide", "Une présentation vierge avec une diapositive.", false, false),
        new ModelePresentation("Titre et contenu", "Une diapositive de titre puis une diapositive de contenu.", true, true),
        new ModelePresentation("Rapport", "Un plan de rapport prêt à remplir.", true, true)
    };

    public static ModelePresentation Vide => Tous[0];
}
