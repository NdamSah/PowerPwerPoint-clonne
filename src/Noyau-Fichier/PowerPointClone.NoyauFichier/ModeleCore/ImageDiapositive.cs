namespace PowerPointClone.NoyauFichier.ModeleCore;

public sealed class ImageDiapositive : ElementDiapositive
{
    public string CheminImage { get; set; } = string.Empty;
    public byte[]? DonneesImage { get; set; }
    public string TexteAlternatif { get; set; } = string.Empty;

    public bool ContientDesDonnees => DonneesImage is { Length: > 0 };

    public byte[] ObtenirOctets()
    {
        if (ContientDesDonnees)
            return DonneesImage!;
        if (string.IsNullOrWhiteSpace(CheminImage) || !File.Exists(CheminImage))
            throw new FileNotFoundException("L'image de la diapositive est introuvable.", CheminImage);
        return File.ReadAllBytes(CheminImage);
    }

    public override ElementDiapositive Cloner() => CopierCommun(new ImageDiapositive
    {
        CheminImage = CheminImage,
        DonneesImage = DonneesImage,
        TexteAlternatif = TexteAlternatif
    });
}
