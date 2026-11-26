namespace PowerPointClone.NoyauFichier.ImportExportPptx;

internal static class PptxConstantes
{
    public const string NsPresentation = "http://schemas.openxmlformats.org/presentationml/2006/main";
    public const string NsDrawing = "http://schemas.openxmlformats.org/drawingml/2006/main";
    public const string NsRelations = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    public const string NsPackageRelations = "http://schemas.openxmlformats.org/package/2006/relationships";

    public const string TypeRelationOfficeDocument = NsRelations + "/officeDocument";
    public const string TypeRelationDiapositive = NsRelations + "/slide";
    public const string TypeRelationMaitre = NsRelations + "/slideMaster";
    public const string TypeRelationModele = NsRelations + "/slideLayout";
    public const string TypeRelationTheme = NsRelations + "/theme";
    public const string TypeRelationImage = NsRelations + "/image";

    public const string TypeContenuPresentation = "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml";
    public const string TypeContenuMaitre = "application/vnd.openxmlformats-officedocument.presentationml.slideMaster+xml";
    public const string TypeContenuModele = "application/vnd.openxmlformats-officedocument.presentationml.slideLayout+xml";
    public const string TypeContenuDiapositive = "application/vnd.openxmlformats-officedocument.presentationml.slide+xml";
    public const string TypeContenuTheme = "application/vnd.openxmlformats-officedocument.theme+xml";
    public const string TypeContenuProprietes = "application/vnd.openxmlformats-package.core-properties+xml";

    public const double EmuParPoint = 12700d;

    /// <summary>Résout la cible d'une relation par rapport au dossier de la partie qui la déclare.</summary>
    public static string ResoudreChemin(string cheminPartie, string cible)
    {
        var cibleNormalisee = cible.Replace('\\', '/');
        if (cibleNormalisee.StartsWith('/'))
            return Uri.UnescapeDataString(cibleNormalisee.TrimStart('/'));
        var baseUri = new Uri("http://package/" + cheminPartie.Replace('\\', '/'));
        var uri = new Uri(baseUri, cibleNormalisee);
        return Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/'));
    }

    public static string ContentTypeImage(string extension) => extension.ToLowerInvariant() switch
    {
        "jpg" or "jpeg" => "image/jpeg",
        "gif" => "image/gif",
        "bmp" => "image/bmp",
        _ => "image/png"
    };

    public static string ExtensionImage(byte[] octets)
    {
        if (octets.Length >= 8 && octets[0] == 0x89 && octets[1] == 0x50)
            return "png";
        if (octets.Length >= 3 && octets[0] == 0xFF && octets[1] == 0xD8)
            return "jpg";
        if (octets.Length >= 4 && octets[0] == 0x47 && octets[1] == 0x49)
            return "gif";
        if (octets.Length >= 2 && octets[0] == 0x42 && octets[1] == 0x4D)
            return "bmp";
        return "png";
    }
}

public sealed class FormatPptxException : Exception
{
    public FormatPptxException(string message) : base(message) { }

    public FormatPptxException(string message, Exception inner) : base(message, inner) { }
}
