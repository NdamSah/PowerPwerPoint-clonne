using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.ImportExportPptx;

/// <summary>Relit une présentation enregistrée au format .pptx.</summary>
public static class LecteurPptx
{
    private static readonly XNamespace P = PptxConstantes.NsPresentation;
    private static readonly XNamespace A = PptxConstantes.NsDrawing;
    private static readonly XNamespace R = PptxConstantes.NsRelations;
    private static readonly XNamespace Rp = PptxConstantes.NsPackageRelations;
    private static readonly XNamespace Cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";

    public static Presentation Lire(string chemin)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chemin);
        using var flux = File.OpenRead(chemin);
        var presentation = Lire(flux);
        presentation.CheminFichier = Path.GetFullPath(chemin);
        return presentation;
    }

    public static Presentation Lire(Stream flux)
    {
        ArgumentNullException.ThrowIfNull(flux);
        try
        {
            using var archive = new ZipArchive(flux, ZipArchiveMode.Read, leaveOpen: true);
            var documentPresentation = LireDocument(archive, "ppt/presentation.xml")
                ?? throw new FormatPptxException("Le fichier ne contient pas de partie « ppt/presentation.xml ».");

            var presentation = new Presentation();
            LireFormat(documentPresentation, presentation);
            LireProprietes(archive, presentation);

            var relations = LireRelations(archive, "ppt/_rels/presentation.xml.rels");
            var identifiants = documentPresentation.Root?
                .Element(P + "sldIdLst")?
                .Elements(P + "sldId")
                .ToList() ?? new List<XElement>();

            foreach (var identifiant in identifiants)
            {
                var relationId = (string?)identifiant.Attribute(R + "id");
                if (relationId is null || !relations.TryGetValue(relationId, out var cible))
                    continue;
                var chemin = PptxConstantes.ResoudreChemin("ppt/presentation.xml", cible);
                presentation.AjouterDiapositive(diapositive: LireDiapositive(archive, chemin));
            }

            if (presentation.NombreDiapositives == 0)
                presentation.AjouterDiapositive();

            presentation.IndexDiapositiveCourante = 0;
            presentation.MarquerEnregistree();
            return presentation;
        }
        catch (InvalidDataException ex)
        {
            throw new FormatPptxException("Le fichier .pptx est endommagé.", ex);
        }
    }

    private static void LireFormat(XDocument documentPresentation, Presentation presentation)
    {
        var taille = documentPresentation.Root?.Element(P + "sldSz");
        if (taille is null)
            return;
        var largeur = LireEmu((string?)taille.Attribute("cx"));
        var hauteur = LireEmu((string?)taille.Attribute("cy"));
        if (largeur is > 0 && hauteur is > 0)
            presentation.Format.Definir(largeur.Value, hauteur.Value);
    }

    private static void LireProprietes(ZipArchive archive, Presentation presentation)
    {
        var document = LireDocument(archive, "docProps/core.xml");
        if (document?.Root is null)
            return;
        var titre = (string?)document.Root.Element(Dc + "title");
        if (!string.IsNullOrWhiteSpace(titre))
            presentation.Titre = titre;
        var auteur = (string?)document.Root.Element(Dc + "creator");
        if (!string.IsNullOrWhiteSpace(auteur))
            presentation.Proprietes.Auteur = auteur;
        presentation.Proprietes.Sujet = (string?)document.Root.Element(Dc + "subject") ?? presentation.Proprietes.Sujet;
        presentation.Proprietes.MotsCles = (string?)document.Root.Element(Cp + "keywords") ?? presentation.Proprietes.MotsCles;
    }

    private static Diapositive LireDiapositive(ZipArchive archive, string chemin)
    {
        var document = LireDocument(archive, chemin)
            ?? throw new FormatPptxException($"La diapositive « {chemin} » est introuvable.");

        var contenu = document.Root?.Element(P + "cSld");
        var diapositive = new Diapositive { Titre = (string?)contenu?.Attribute("name") ?? string.Empty };
        var arbre = contenu?.Element(P + "spTree");
        if (arbre is null)
            return diapositive;

        var relations = LireRelations(archive, CheminRelations(chemin));

        foreach (var noeud in arbre.Elements())
        {
            switch (noeud.Name.LocalName)
            {
                case "sp":
                    LireFormeOuTexte(noeud, diapositive);
                    break;
                case "pic":
                    LireImage(archive, chemin, noeud, diapositive, relations);
                    break;
                case "graphicFrame":
                    LireTableau(noeud, diapositive);
                    break;
            }
        }

        return diapositive;
    }

    private static void LireFormeOuTexte(XElement noeud, Diapositive diapositive)
    {
        var nom = (string?)noeud.Element(P + "nvSpPr")?.Element(P + "cNvPr")?.Attribute("name") ?? string.Empty;
        var zoneDeTexte = (string?)noeud.Element(P + "nvSpPr")?.Element(P + "cNvSpPr")?.Attribute("txBox") == "1";
        var txBody = noeud.Element(P + "txBody");
        var texte = LireTexte(txBody);

        if (zoneDeTexte)
        {
            var rPr = txBody?.Descendants(A + "rPr").FirstOrDefault();
            var alignement = (string?)txBody?.Element(A + "p")?.Element(A + "pPr")?.Attribute("algn");
            var element = new TexteDiapositive
            {
                Nom = nom,
                Texte = texte,
                Gras = LireBooleen((string?)rPr?.Attribute("b")),
                Italique = LireBooleen((string?)rPr?.Attribute("i")),
                TaillePolice = LireTaille((string?)rPr?.Attribute("sz")),
                CouleurTexte = (string?)rPr?.Element(A + "solidFill")?.Element(A + "srgbClr")?.Attribute("val") ?? "000000",
                Police = (string?)rPr?.Element(A + "latin")?.Attribute("typeface") ?? "Calibri",
                Alignement = TexteDiapositive.AlignementDepuisPptx(alignement)
            };
            AppliquerGeometrie(element, noeud.Element(P + "spPr")?.Element(A + "xfrm"));
            diapositive.Ajouter(element);
            return;
        }

        var prst = (string?)noeud.Element(P + "spPr")?.Element(A + "prstGeom")?.Attribute("prst");
        var forme = new FormeDiapositive
        {
            Nom = nom,
            Type = FormeDiapositive.TypeDepuisPptx(prst),
            CouleurRemplissage = (string?)noeud.Element(P + "spPr")?.Element(A + "solidFill")?.Element(A + "srgbClr")?.Attribute("val") ?? "4472C4",
            CouleurContour = (string?)noeud.Element(P + "spPr")?.Element(A + "ln")?.Element(A + "solidFill")?.Element(A + "srgbClr")?.Attribute("val") ?? "1F3864"
        };
        var epaisseur = (string?)noeud.Element(P + "spPr")?.Element(A + "ln")?.Attribute("w");
        if (epaisseur is not null && long.TryParse(epaisseur, NumberStyles.Integer, CultureInfo.InvariantCulture, out var emuEpaisseur))
            forme.EpaisseurContour = emuEpaisseur / PptxConstantes.EmuParPoint;
        AppliquerGeometrie(forme, noeud.Element(P + "spPr")?.Element(A + "xfrm"));
        diapositive.Ajouter(forme);
    }

    private static void LireImage(ZipArchive archive, string cheminDiapositive, XElement noeud, Diapositive diapositive, IReadOnlyDictionary<string, string> relations)
    {
        var relationId = (string?)noeud.Element(P + "blipFill")?.Element(A + "blip")?.Attribute(R + "embed");
        if (relationId is null || !relations.TryGetValue(relationId, out var cible))
            return;

        var cheminMedia = PptxConstantes.ResoudreChemin(cheminDiapositive, cible);
        var octets = LireOctets(archive, cheminMedia);
        if (octets is null)
            return;

        var image = new ImageDiapositive
        {
            Nom = (string?)noeud.Element(P + "nvPicPr")?.Element(P + "cNvPr")?.Attribute("name") ?? string.Empty,
            TexteAlternatif = (string?)noeud.Element(P + "nvPicPr")?.Element(P + "cNvPr")?.Attribute("descr") ?? string.Empty,
            DonneesImage = octets
        };
        AppliquerGeometrie(image, noeud.Element(P + "spPr")?.Element(A + "xfrm"));
        diapositive.Ajouter(image);
    }

    private static void LireTableau(XElement noeud, Diapositive diapositive)
    {
        var tbl = noeud.Descendants(A + "tbl").FirstOrDefault();
        if (tbl is null)
            return;

        var lignes = tbl.Elements(A + "tr").ToList();
        var colonnesGrille = tbl.Element(A + "tblGrid")?.Elements(A + "gridCol").Count() ?? 0;
        var colonnesLigne = lignes.FirstOrDefault()?.Elements(A + "tc").Count() ?? 0;
        var colonnes = Math.Max(1, Math.Max(colonnesGrille, colonnesLigne));
        if (lignes.Count == 0)
            return;

        var tableau = new TableauDiapositive(lignes.Count, colonnes)
        {
            Nom = (string?)noeud.Element(P + "nvGraphicFramePr")?.Element(P + "cNvPr")?.Attribute("name") ?? string.Empty
        };

        for (var indexLigne = 0; indexLigne < lignes.Count; indexLigne++)
        {
            var cellules = lignes[indexLigne].Elements(A + "tc").ToList();
            for (var indexColonne = 0; indexColonne < Math.Min(cellules.Count, colonnes); indexColonne++)
                tableau.DefinirCellule(indexLigne, indexColonne, LireTexte(cellules[indexColonne].Element(A + "txBody")));
        }

        AppliquerGeometrie(tableau, noeud.Element(P + "xfrm"));
        diapositive.Ajouter(tableau);
    }

    private static void AppliquerGeometrie(ElementDiapositive element, XElement? xfrm)
    {
        if (xfrm is null)
            return;
        var position = xfrm.Element(A + "off");
        var taille = xfrm.Element(A + "ext");
        var x = LireEmu((string?)position?.Attribute("x"));
        var y = LireEmu((string?)position?.Attribute("y"));
        var largeur = LireEmu((string?)taille?.Attribute("cx"));
        var hauteur = LireEmu((string?)taille?.Attribute("cy"));
        element.DefinirPosition(x ?? 0, y ?? 0);
        if (largeur is > 0 && hauteur is > 0)
            element.DefinirTaille(largeur.Value, hauteur.Value);
    }

    private static string LireTexte(XElement? txBody)
    {
        if (txBody is null)
            return string.Empty;
        return string.Join("\n", txBody.Elements(A + "p")
            .Select(paragraphe => string.Concat(paragraphe.Descendants(A + "t").Select(run => run.Value))));
    }

    private static bool LireBooleen(string? valeur) => valeur is "1" or "true";

    private static double LireTaille(string? valeur) =>
        int.TryParse(valeur, NumberStyles.Integer, CultureInfo.InvariantCulture, out var centiemes) && centiemes > 0
            ? centiemes / 100d
            : 18;

    private static double? LireEmu(string? valeur) =>
        long.TryParse(valeur, NumberStyles.Integer, CultureInfo.InvariantCulture, out var emu)
            ? emu / PptxConstantes.EmuParPoint
            : null;

    private static XDocument? LireDocument(ZipArchive archive, string chemin)
    {
        var entree = archive.GetEntry(chemin);
        if (entree is null)
            return null;
        using var flux = entree.Open();
        try
        {
            return XDocument.Load(flux);
        }
        catch (System.Xml.XmlException ex)
        {
            throw new FormatPptxException($"La partie « {chemin} » contient un XML invalide.", ex);
        }
    }

    private static Dictionary<string, string> LireRelations(ZipArchive archive, string chemin)
    {
        var relations = new Dictionary<string, string>(StringComparer.Ordinal);
        var document = LireDocument(archive, chemin);
        if (document?.Root is null)
            return relations;
        foreach (var relation in document.Root.Elements(Rp + "Relationship"))
        {
            var identifiant = (string?)relation.Attribute("Id");
            var cible = (string?)relation.Attribute("Target");
            if (identifiant is not null && cible is not null)
                relations[identifiant] = cible;
        }
        return relations;
    }

    private static byte[]? LireOctets(ZipArchive archive, string chemin)
    {
        var entree = archive.GetEntry(chemin);
        if (entree is null)
            return null;
        using var flux = entree.Open();
        using var memoire = new MemoryStream();
        flux.CopyTo(memoire);
        return memoire.ToArray();
    }

    private static string CheminRelations(string cheminPartie)
    {
        var dossier = Path.GetDirectoryName(cheminPartie)?.Replace('\\', '/') ?? string.Empty;
        var nom = Path.GetFileName(cheminPartie);
        return string.IsNullOrEmpty(dossier) ? $"_rels/{nom}.rels" : $"{dossier}/_rels/{nom}.rels";
    }
}
