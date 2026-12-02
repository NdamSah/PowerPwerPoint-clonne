namespace PowerPointClone.NoyauFichier.ModeleCore;

public enum TypeForme
{
    Rectangle,
    Ellipse,
    Losange,
    FlecheDroite
}

public sealed class FormeDiapositive : ElementDiapositive
{
    public TypeForme Type { get; set; } = TypeForme.Rectangle;
    public string CouleurRemplissage { get; set; } = "4472C4";
    public string CouleurContour { get; set; } = "1F3864";
    public double EpaisseurContour { get; set; } = 1.5;

    public string FormePptx => Type switch
    {
        TypeForme.Ellipse => "ellipse",
        TypeForme.Losange => "diamond",
        TypeForme.FlecheDroite => "rightArrow",
        _ => "rect"
    };

    public static TypeForme TypeDepuisPptx(string? prst) => prst switch
    {
        "ellipse" => TypeForme.Ellipse,
        "diamond" => TypeForme.Losange,
        "rightArrow" => TypeForme.FlecheDroite,
        _ => TypeForme.Rectangle
    };

    public override ElementDiapositive Cloner() => CopierCommun(new FormeDiapositive
    {
        Type = Type,
        CouleurRemplissage = CouleurRemplissage,
        CouleurContour = CouleurContour,
        EpaisseurContour = EpaisseurContour
    });
}
