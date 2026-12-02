namespace PowerPointClone.NoyauFichier.ModeleCore;

public enum AlignementTexte
{
    Gauche,
    Centre,
    Droite
}

public sealed class TexteDiapositive : ElementDiapositive
{
    public string Texte { get; set; } = string.Empty;
    public double TaillePolice { get; set; } = 18;
    public bool Gras { get; set; }
    public bool Italique { get; set; }
    public string CouleurTexte { get; set; } = "000000";
    public string Police { get; set; } = "Calibri";
    public AlignementTexte Alignement { get; set; } = AlignementTexte.Gauche;

    public string AlignementPptx => Alignement switch
    {
        AlignementTexte.Centre => "ctr",
        AlignementTexte.Droite => "r",
        _ => "l"
    };

    public static AlignementTexte AlignementDepuisPptx(string? algn) => algn switch
    {
        "ctr" => AlignementTexte.Centre,
        "r" => AlignementTexte.Droite,
        _ => AlignementTexte.Gauche
    };

    public override ElementDiapositive Cloner() => CopierCommun(new TexteDiapositive
    {
        Texte = Texte,
        TaillePolice = TaillePolice,
        Gras = Gras,
        Italique = Italique,
        CouleurTexte = CouleurTexte,
        Police = Police,
        Alignement = Alignement
    });
}
