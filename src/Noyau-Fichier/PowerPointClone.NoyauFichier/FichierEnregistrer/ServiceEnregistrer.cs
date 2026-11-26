using PowerPointClone.NoyauFichier.ImportExportPptx;
using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.FichierEnregistrer;

public sealed class ServiceEnregistrer
{
    public const string Extension = ".pptx";

    public string? DernierChemin { get; private set; }

    public event Action<string>? EnregistrementTermine;

    public string Enregistrer(Presentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        if (string.IsNullOrWhiteSpace(presentation.CheminFichier))
            throw new InvalidOperationException("La présentation n'a jamais été enregistrée : utilisez EnregistrerSous.");
        return EnregistrerSous(presentation, presentation.CheminFichier);
    }

    public string EnregistrerSous(Presentation presentation, string chemin)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        var complet = NormaliserChemin(chemin);
        var dossier = Path.GetDirectoryName(complet);
        if (!string.IsNullOrEmpty(dossier) && !Directory.Exists(dossier))
            throw new DirectoryNotFoundException($"Le dossier « {dossier} » n'existe pas.");

        using (var flux = File.Create(complet))
            EcrivainPptx.Ecrire(presentation, flux);

        presentation.CheminFichier = complet;
        presentation.MarquerEnregistree();
        DernierChemin = complet;
        EnregistrementTermine?.Invoke(complet);
        return complet;
    }

    public string EnregistrerUneCopie(Presentation presentation, string chemin)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        var complet = NormaliserChemin(chemin);
        EcrivainPptx.Enregistrer(presentation, complet);
        return complet;
    }

    public static string NormaliserChemin(string chemin)
    {
        if (string.IsNullOrWhiteSpace(chemin))
            throw new ArgumentException("Le chemin du fichier est obligatoire.", nameof(chemin));

        var complet = Path.GetFullPath(chemin);
        var extension = Path.GetExtension(complet);
        if (string.IsNullOrEmpty(extension))
            return complet + Extension;
        if (!string.Equals(extension, Extension, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Le fichier doit avoir l'extension .pptx.", nameof(chemin));
        return complet;
    }
}
