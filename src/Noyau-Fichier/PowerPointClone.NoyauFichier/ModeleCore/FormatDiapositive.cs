namespace PowerPointClone.NoyauFichier.ModeleCore;

/// <summary>Dimensions d'une diapositive, exprimées en points (1 point = 1/72 pouce).</summary>
public sealed class FormatDiapositive
{
    public const double LargeurSeizeNeuvieme = 960;
    public const double HauteurSeizeNeuvieme = 540;
    public const double LargeurQuatreTrois = 720;
    public const double HauteurQuatreTrois = 540;

    public double Largeur { get; private set; } = LargeurSeizeNeuvieme;
    public double Hauteur { get; private set; } = HauteurSeizeNeuvieme;

    public FormatDiapositive() { }

    public FormatDiapositive(double largeur, double hauteur) => Definir(largeur, hauteur);

    public static FormatDiapositive SeizeNeuvieme => new(LargeurSeizeNeuvieme, HauteurSeizeNeuvieme);
    public static FormatDiapositive QuatreTrois => new(LargeurQuatreTrois, HauteurQuatreTrois);

    public bool EstSeizeNeuvieme => Math.Abs(Largeur / Hauteur - 16d / 9d) < 0.01;

    public void Definir(double largeur, double hauteur)
    {
        if (largeur <= 0 || hauteur <= 0)
            throw new ArgumentOutOfRangeException(nameof(largeur), "Les dimensions d'une diapositive doivent être positives.");
        Largeur = largeur;
        Hauteur = hauteur;
    }

    public FormatDiapositive Cloner() => new(Largeur, Hauteur);
}
