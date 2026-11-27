namespace PowerPointClone.NoyauFichier.RubanFichier;

public sealed record RaccourciClavier(string Touches, string Action);

public static class RaccourcisFichier
{
    public const string Nouveau = "Ctrl+N";
    public const string Ouvrir = "Ctrl+O";
    public const string Enregistrer = "Ctrl+S";
    public const string EnregistrerSous = "Ctrl+Maj+S";
    public const string Imprimer = "Ctrl+P";
    public const string Fermer = "Ctrl+W";
    public const string Annuler = "Ctrl+Z";
    public const string Retablir = "Ctrl+Y";
    public const string Copier = "Ctrl+C";
    public const string Couper = "Ctrl+X";
    public const string Coller = "Ctrl+V";

    public static IReadOnlyList<RaccourciClavier> Tous { get; } = new[]
    {
        new RaccourciClavier(Nouveau, "Nouvelle présentation"),
        new RaccourciClavier(Ouvrir, "Ouvrir une présentation"),
        new RaccourciClavier(Enregistrer, "Enregistrer"),
        new RaccourciClavier(EnregistrerSous, "Enregistrer sous"),
        new RaccourciClavier(Imprimer, "Imprimer"),
        new RaccourciClavier(Fermer, "Fermer la présentation"),
        new RaccourciClavier(Annuler, "Annuler"),
        new RaccourciClavier(Retablir, "Rétablir"),
        new RaccourciClavier(Copier, "Copier"),
        new RaccourciClavier(Couper, "Couper"),
        new RaccourciClavier(Coller, "Coller")
    };
}
