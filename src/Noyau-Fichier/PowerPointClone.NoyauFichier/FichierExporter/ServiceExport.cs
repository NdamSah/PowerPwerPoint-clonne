using System.Globalization;
using System.Net;
using System.Text;
using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.FichierExporter;

public sealed class ServiceExport
{
    public IReadOnlyList<string> ExporterEnSvg(Presentation presentation, string dossier)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        ArgumentException.ThrowIfNullOrWhiteSpace(dossier);

        Directory.CreateDirectory(dossier);
        var fichiers = new List<string>();
        for (var index = 0; index < presentation.NombreDiapositives; index++)
        {
            var chemin = Path.Combine(dossier, $"diapositive-{index + 1}.svg");
            File.WriteAllText(chemin, DessinerSvg(presentation, presentation.Diapositives[index]));
            fichiers.Add(chemin);
        }
        return fichiers;
    }

    public string ExporterEnPlanTexte(Presentation presentation)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        var plan = new StringBuilder();
        plan.AppendLine($"# {presentation.Titre}");

        for (var index = 0; index < presentation.NombreDiapositives; index++)
        {
            var diapositive = presentation.Diapositives[index];
            plan.AppendLine();
            plan.AppendLine($"## Diapositive {index + 1} : {diapositive.Titre}");

            foreach (var element in diapositive.Elements)
            {
                switch (element)
                {
                    case TexteDiapositive texte:
                        plan.AppendLine($"- Texte : {texte.Texte.Replace("\n", " ")}");
                        break;
                    case FormeDiapositive forme:
                        plan.AppendLine($"- Forme : {forme.Type}");
                        break;
                    case TableauDiapositive tableau:
                        plan.AppendLine($"- Tableau {tableau.Lignes}×{tableau.Colonnes}");
                        for (var ligne = 0; ligne < tableau.Lignes; ligne++)
                            plan.AppendLine("  | " + string.Join(" | ", Enumerable.Range(0, tableau.Colonnes).Select(colonne => tableau.LireCellule(ligne, colonne))) + " |");
                        break;
                    case ImageDiapositive image:
                        plan.AppendLine($"- Image : {image.TexteAlternatif}");
                        break;
                }
            }
        }

        return plan.ToString();
    }

    private static string DessinerSvg(Presentation presentation, Diapositive diapositive)
    {
        var largeur = presentation.Format.Largeur;
        var hauteur = presentation.Format.Hauteur;
        var svg = new StringBuilder();
        svg.AppendLine($"<svg xmlns=\"http://www.w3.org/2000/svg\" width=\"{N(largeur)}\" height=\"{N(hauteur)}\" viewBox=\"0 0 {N(largeur)} {N(hauteur)}\">");
        svg.AppendLine("  <rect width=\"100%\" height=\"100%\" fill=\"#FFFFFF\"/>");

        foreach (var element in diapositive.Elements)
        {
            switch (element)
            {
                case FormeDiapositive forme:
                    svg.AppendLine(DessinerForme(forme));
                    break;
                case TexteDiapositive texte:
                    svg.AppendLine(DessinerTexte(texte));
                    break;
                case TableauDiapositive tableau:
                    svg.AppendLine(DessinerTableau(tableau));
                    break;
                case ImageDiapositive image:
                    svg.AppendLine(DessinerImage(image));
                    break;
            }
        }

        svg.AppendLine("</svg>");
        return svg.ToString();
    }

    private static string DessinerForme(FormeDiapositive forme)
    {
        var remplissage = "#" + forme.CouleurRemplissage;
        var contour = "#" + forme.CouleurContour;
        var epaisseur = N(forme.EpaisseurContour);
        return forme.Type switch
        {
            TypeForme.Ellipse =>
                $"  <ellipse cx=\"{N(forme.X + forme.Largeur / 2)}\" cy=\"{N(forme.Y + forme.Hauteur / 2)}\" rx=\"{N(forme.Largeur / 2)}\" ry=\"{N(forme.Hauteur / 2)}\" fill=\"{remplissage}\" stroke=\"{contour}\" stroke-width=\"{epaisseur}\"/>",
            TypeForme.Losange =>
                $"  <polygon points=\"{N(forme.X + forme.Largeur / 2)},{N(forme.Y)} {N(forme.X + forme.Largeur)},{N(forme.Y + forme.Hauteur / 2)} {N(forme.X + forme.Largeur / 2)},{N(forme.Y + forme.Hauteur)} {N(forme.X)},{N(forme.Y + forme.Hauteur / 2)}\" fill=\"{remplissage}\" stroke=\"{contour}\" stroke-width=\"{epaisseur}\"/>",
            TypeForme.FlecheDroite =>
                $"  <polygon points=\"{N(forme.X)},{N(forme.Y + forme.Hauteur * 0.3)} {N(forme.X + forme.Largeur * 0.7)},{N(forme.Y + forme.Hauteur * 0.3)} {N(forme.X + forme.Largeur * 0.7)},{N(forme.Y)} {N(forme.X + forme.Largeur)},{N(forme.Y + forme.Hauteur / 2)} {N(forme.X + forme.Largeur * 0.7)},{N(forme.Y + forme.Hauteur)} {N(forme.X + forme.Largeur * 0.7)},{N(forme.Y + forme.Hauteur * 0.7)} {N(forme.X)},{N(forme.Y + forme.Hauteur * 0.7)}\" fill=\"{remplissage}\" stroke=\"{contour}\" stroke-width=\"{epaisseur}\"/>",
            _ =>
                $"  <rect x=\"{N(forme.X)}\" y=\"{N(forme.Y)}\" width=\"{N(forme.Largeur)}\" height=\"{N(forme.Hauteur)}\" fill=\"{remplissage}\" stroke=\"{contour}\" stroke-width=\"{epaisseur}\"/>"
        };
    }

    private static string DessinerTexte(TexteDiapositive texte)
    {
        var ancre = texte.Alignement switch
        {
            AlignementTexte.Centre => "middle",
            AlignementTexte.Droite => "end",
            _ => "start"
        };
        var x = texte.Alignement switch
        {
            AlignementTexte.Centre => texte.X + texte.Largeur / 2,
            AlignementTexte.Droite => texte.X + texte.Largeur,
            _ => texte.X
        };
        var lignes = texte.Texte.Replace("\r", string.Empty).Split('\n');
        var contenu = new StringBuilder();
        for (var index = 0; index < lignes.Length; index++)
        {
            var y = texte.Y + texte.TaillePolice * (index + 1);
            contenu.Append($"  <text x=\"{N(x)}\" y=\"{N(y)}\" font-family=\"{WebUtility.HtmlEncode(texte.Police)}\" font-size=\"{N(texte.TaillePolice)}\" font-weight=\"{(texte.Gras ? "bold" : "normal")}\" font-style=\"{(texte.Italique ? "italic" : "normal")}\" fill=\"#{texte.CouleurTexte}\" text-anchor=\"{ancre}\">{WebUtility.HtmlEncode(lignes[index])}</text>");
            if (index < lignes.Length - 1)
                contenu.AppendLine();
        }
        return contenu.ToString();
    }

    private static string DessinerTableau(TableauDiapositive tableau)
    {
        var largeurCellule = tableau.Largeur / tableau.Colonnes;
        var hauteurCellule = tableau.Hauteur / tableau.Lignes;
        var contenu = new StringBuilder();
        contenu.AppendLine($"  <g stroke=\"#808080\" stroke-width=\"0.5\" fill=\"none\">");
        contenu.AppendLine($"    <rect x=\"{N(tableau.X)}\" y=\"{N(tableau.Y)}\" width=\"{N(tableau.Largeur)}\" height=\"{N(tableau.Hauteur)}\"/>");
        for (var colonne = 1; colonne < tableau.Colonnes; colonne++)
            contenu.AppendLine($"    <line x1=\"{N(tableau.X + colonne * largeurCellule)}\" y1=\"{N(tableau.Y)}\" x2=\"{N(tableau.X + colonne * largeurCellule)}\" y2=\"{N(tableau.Y + tableau.Hauteur)}\"/>");
        for (var ligne = 1; ligne < tableau.Lignes; ligne++)
            contenu.AppendLine($"    <line x1=\"{N(tableau.X)}\" y1=\"{N(tableau.Y + ligne * hauteurCellule)}\" x2=\"{N(tableau.X + tableau.Largeur)}\" y2=\"{N(tableau.Y + ligne * hauteurCellule)}\"/>");
        contenu.AppendLine("  </g>");
        for (var ligne = 0; ligne < tableau.Lignes; ligne++)
            for (var colonne = 0; colonne < tableau.Colonnes; colonne++)
                contenu.AppendLine($"  <text x=\"{N(tableau.X + colonne * largeurCellule + 6)}\" y=\"{N(tableau.Y + (ligne + 1) * hauteurCellule - 6)}\" font-family=\"Calibri\" font-size=\"12\" fill=\"#000000\">{WebUtility.HtmlEncode(tableau.LireCellule(ligne, colonne))}</text>");
        return contenu.ToString();
    }

    private static string DessinerImage(ImageDiapositive image)
    {
        byte[]? octets = image.DonneesImage;
        if ((octets is null || octets.Length == 0) && !string.IsNullOrWhiteSpace(image.CheminImage) && File.Exists(image.CheminImage))
            octets = File.ReadAllBytes(image.CheminImage);

        if (octets is not { Length: > 0 })
            return $"  <rect x=\"{N(image.X)}\" y=\"{N(image.Y)}\" width=\"{N(image.Largeur)}\" height=\"{N(image.Hauteur)}\" fill=\"#D9D9D9\" stroke=\"#808080\"/>\n  <text x=\"{N(image.X + 6)}\" y=\"{N(image.Y + 18)}\" font-family=\"Calibri\" font-size=\"11\" fill=\"#404040\">{WebUtility.HtmlEncode(image.TexteAlternatif)}</text>";

        var extension = ImportExportPptx.PptxConstantes.ExtensionImage(octets);
        var type = extension switch
        {
            "jpg" => "image/jpeg",
            "gif" => "image/gif",
            "bmp" => "image/bmp",
            _ => "image/png"
        };
        return $"  <image x=\"{N(image.X)}\" y=\"{N(image.Y)}\" width=\"{N(image.Largeur)}\" height=\"{N(image.Hauteur)}\" href=\"data:{type};base64,{Convert.ToBase64String(octets)}\"/>";
    }

    private static string N(double valeur) => valeur.ToString("0.###", CultureInfo.InvariantCulture);
}
