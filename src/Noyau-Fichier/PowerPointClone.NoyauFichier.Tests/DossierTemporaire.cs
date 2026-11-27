namespace PowerPointClone.NoyauFichier.Tests;

internal static class DossierTemporaire
{
    public static string Creer()
    {
        var chemin = Path.Combine(Path.GetTempPath(), "powerpointclone-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(chemin);
        return chemin;
    }

    public static void Supprimer(string chemin)
    {
        try
        {
            if (Directory.Exists(chemin))
                Directory.Delete(chemin, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
