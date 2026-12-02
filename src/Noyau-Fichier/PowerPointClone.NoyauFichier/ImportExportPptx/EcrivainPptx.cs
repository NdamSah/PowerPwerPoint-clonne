using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Xml.Linq;
using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.ImportExportPptx;

/// <summary>Écrit une présentation au format .pptx (Open Packaging Conventions).</summary>
public static class EcrivainPptx
{
    private static readonly XNamespace P = PptxConstantes.NsPresentation;
    private static readonly XNamespace A = PptxConstantes.NsDrawing;
    private static readonly XNamespace R = PptxConstantes.NsRelations;
    private static readonly XNamespace Rp = PptxConstantes.NsPackageRelations;
    private static readonly XNamespace Ct = "http://schemas.openxmlformats.org/package/2006/content-types";
    private static readonly XNamespace Cp = "http://schemas.openxmlformats.org/package/2006/metadata/core-properties";
    private static readonly XNamespace Dc = "http://purl.org/dc/elements/1.1/";
    private static readonly XNamespace Dcterms = "http://purl.org/dc/terms/";
    private static readonly XNamespace Xsi = "http://www.w3.org/2001/XMLSchema-instance";

    private sealed record MediaPptx(string Nom, string Extension, byte[] Octets);

    public static void Enregistrer(Presentation presentation, string chemin)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(chemin);
        using var flux = File.Create(chemin);
        Ecrire(presentation, flux);
    }

    public static void Ecrire(Presentation presentation, Stream flux)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        ArgumentNullException.ThrowIfNull(flux);
        if (flux.CanSeek)
            flux.SetLength(0);

        using var archive = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true);

        var medias = new Dictionary<ImageDiapositive, MediaPptx>();
        foreach (var element in presentation.Diapositives.SelectMany(d => d.Elements))
        {
            if (element is not ImageDiapositive image || medias.ContainsKey(image))
                continue;
            var octets = image.ObtenirOctets();
            var extension = PptxConstantes.ExtensionImage(octets);
            medias[image] = new MediaPptx($"image{medias.Count + 1}.{extension}", extension, octets);
        }

        var diapositives = presentation.Diapositives;
        var relationsPresentation = new List<(string Id, string Type, string Cible)>
        {
            ("rId1", PptxConstantes.TypeRelationMaitre, "slideMasters/slideMaster1.xml")
        };
        var listeDiapositives = new XElement(P + "sldIdLst");
        for (var index = 0; index < diapositives.Count; index++)
        {
            var relationId = $"rId{index + 2}";
            relationsPresentation.Add((relationId, PptxConstantes.TypeRelationDiapositive, $"slides/slide{index + 1}.xml"));
            listeDiapositives.Add(new XElement(P + "sldId", new XAttribute("id", 256 + index), new XAttribute(R + "id", relationId)));
        }

        var documentPresentation = new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(P + "presentation", Declarations(),
                new XElement(P + "sldMasterIdLst",
                    new XElement(P + "sldMasterId", new XAttribute("id", "2147483648"), new XAttribute(R + "id", "rId1"))),
                listeDiapositives,
                new XElement(P + "sldSz",
                    new XAttribute("cx", Emu(presentation.Format.Largeur)),
                    new XAttribute("cy", Emu(presentation.Format.Hauteur)),
                    new XAttribute("type", presentation.Format.EstSeizeNeuvieme ? "screen16x9" : "screen4x3")),
                new XElement(P + "notesSz", new XAttribute("cx", "6858000"), new XAttribute("cy", "9144000"))));

        EcrireDocument(archive, "ppt/presentation.xml", documentPresentation);
        EcrireDocument(archive, "ppt/_rels/presentation.xml.rels", DocumentRelations(relationsPresentation));

        EcrireDocument(archive, "ppt/slideMasters/slideMaster1.xml", DocumentMaitre());
        EcrireDocument(archive, "ppt/slideMasters/_rels/slideMaster1.xml.rels", DocumentRelations(new List<(string, string, string)>
        {
            ("rId1", PptxConstantes.TypeRelationModele, "../slideLayouts/slideLayout1.xml"),
            ("rId2", PptxConstantes.TypeRelationTheme, "../theme/theme1.xml")
        }));

        EcrireDocument(archive, "ppt/slideLayouts/slideLayout1.xml", DocumentModele());
        EcrireDocument(archive, "ppt/slideLayouts/_rels/slideLayout1.xml.rels", DocumentRelations(new List<(string, string, string)>
        {
            ("rId1", PptxConstantes.TypeRelationMaitre, "../slideMasters/slideMaster1.xml")
        }));

        EcrireDocument(archive, "ppt/theme/theme1.xml", DocumentTheme());

        for (var index = 0; index < diapositives.Count; index++)
        {
            var diapositive = diapositives[index];
            var relationsDiapositive = new List<(string Id, string Type, string Cible)>();
            var elements = new List<XElement>();
            var identifiant = 2;
            var numeroRelation = 1;

            foreach (var element in diapositive.Elements)
            {
                switch (element)
                {
                    case TexteDiapositive texte:
                        elements.Add(TexteXml(texte, identifiant++));
                        break;
                    case FormeDiapositive forme:
                        elements.Add(FormeXml(forme, identifiant++));
                        break;
                    case TableauDiapositive tableau:
                        elements.Add(TableauXml(tableau, identifiant++));
                        break;
                    case ImageDiapositive image:
                        var media = medias[image];
                        var relationId = $"rId{numeroRelation++}";
                        relationsDiapositive.Add((relationId, PptxConstantes.TypeRelationImage, $"../media/{media.Nom}"));
                        elements.Add(ImageXml(image, identifiant++, relationId));
                        break;
                }
            }

            var documentDiapositive = new XDocument(
                new XDeclaration("1.0", "UTF-8", "yes"),
                new XElement(P + "sld", Declarations(),
                    new XElement(P + "cSld", new XAttribute("name", diapositive.Titre ?? string.Empty),
                        ArbreVide(elements.ToArray())),
                    new XElement(P + "clrMapOvr", new XElement(A + "masterClrMapping"))));

            EcrireDocument(archive, $"ppt/slides/slide{index + 1}.xml", documentDiapositive);
            EcrireDocument(archive, $"ppt/slides/_rels/slide{index + 1}.xml.rels", DocumentRelations(relationsDiapositive));
        }

        foreach (var media in medias.Values)
        {
            var entree = archive.CreateEntry($"ppt/media/{media.Nom}", CompressionLevel.Optimal);
            using var fluxMedia = entree.Open();
            fluxMedia.Write(media.Octets, 0, media.Octets.Length);
        }

        EcrireDocument(archive, "docProps/core.xml", DocumentProprietes(presentation));
        EcrireDocument(archive, "[Content_Types].xml", DocumentTypes(diapositives.Count, medias.Values.Select(m => m.Extension).Distinct()));
        EcrireDocument(archive, "_rels/.rels", DocumentRelations(new List<(string, string, string)>
        {
            ("rId1", PptxConstantes.TypeRelationOfficeDocument, "ppt/presentation.xml"),
            ("rId2", "http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties", "docProps/core.xml")
        }));
    }

    private static XAttribute[] Declarations() => new[]
    {
        new XAttribute(XNamespace.Xmlns + "a", PptxConstantes.NsDrawing),
        new XAttribute(XNamespace.Xmlns + "r", PptxConstantes.NsRelations),
        new XAttribute(XNamespace.Xmlns + "p", PptxConstantes.NsPresentation)
    };

    private static void EcrireDocument(ZipArchive archive, string chemin, XDocument document)
    {
        var entree = archive.CreateEntry(chemin, CompressionLevel.Optimal);
        using var flux = entree.Open();
        using var ecrivain = new StreamWriter(flux, new UTF8Encoding(false));
        document.Save(ecrivain, SaveOptions.DisableFormatting);
    }

    private static XDocument DocumentRelations(IReadOnlyList<(string Id, string Type, string Cible)> relations) =>
        new(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(Rp + "Relationships",
                relations.Select(relation => new XElement(Rp + "Relationship",
                    new XAttribute("Id", relation.Id),
                    new XAttribute("Type", relation.Type),
                    new XAttribute("Target", relation.Cible)))));

    private static XDocument DocumentMaitre() =>
        new(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(P + "sldMaster", Declarations(),
                new XElement(P + "cSld", ArbreVide()),
                new XElement(P + "clrMap",
                    new XAttribute("bg1", "lt1"), new XAttribute("tx1", "dk1"),
                    new XAttribute("bg2", "lt2"), new XAttribute("tx2", "dk2"),
                    new XAttribute("accent1", "accent1"), new XAttribute("accent2", "accent2"),
                    new XAttribute("accent3", "accent3"), new XAttribute("accent4", "accent4"),
                    new XAttribute("accent5", "accent5"), new XAttribute("accent6", "accent6"),
                    new XAttribute("hlink", "hlink"), new XAttribute("folHlink", "folHlink")),
                new XElement(P + "sldLayoutIdLst",
                    new XElement(P + "sldLayoutId", new XAttribute("id", "2147483649"), new XAttribute(R + "id", "rId1")))));

    private static XDocument DocumentModele() =>
        new(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(P + "sldLayout", Declarations(),
                new XAttribute("type", "blank"),
                new XAttribute("preserve", "1"),
                new XElement(P + "cSld", new XAttribute("name", "Diapositive vierge"), ArbreVide()),
                new XElement(P + "clrMapOvr", new XElement(A + "masterClrMapping"))));

    private static XElement ArbreVide(params XElement[] enfants) =>
        new(P + "spTree",
            new XElement(P + "nvGrpSpPr",
                new XElement(P + "cNvPr", new XAttribute("id", "1"), new XAttribute("name", string.Empty)),
                new XElement(P + "cNvGrpSpPr"),
                new XElement(P + "nvPr")),
            new XElement(P + "grpSpPr",
                new XElement(A + "xfrm",
                    new XElement(A + "off", new XAttribute("x", "0"), new XAttribute("y", "0")),
                    new XElement(A + "ext", new XAttribute("cx", "0"), new XAttribute("cy", "0")),
                    new XElement(A + "chOff", new XAttribute("x", "0"), new XAttribute("y", "0")),
                    new XElement(A + "chExt", new XAttribute("cx", "0"), new XAttribute("cy", "0")))),
            enfants);

    private static XElement Xfrm(ElementDiapositive element) =>
        new(A + "xfrm",
            new XElement(A + "off", new XAttribute("x", Emu(element.X)), new XAttribute("y", Emu(element.Y))),
            new XElement(A + "ext", new XAttribute("cx", Emu(element.Largeur)), new XAttribute("cy", Emu(element.Hauteur))));

    private static XElement FormeXml(FormeDiapositive forme, int identifiant) =>
        new(P + "sp",
            new XElement(P + "nvSpPr",
                new XElement(P + "cNvPr", new XAttribute("id", identifiant), new XAttribute("name", NomElement(forme, "Forme"))),
                new XElement(P + "cNvSpPr"),
                new XElement(P + "nvPr")),
            new XElement(P + "spPr",
                Xfrm(forme),
                new XElement(A + "prstGeom", new XAttribute("prst", forme.FormePptx), new XElement(A + "avLst")),
                new XElement(A + "solidFill", new XElement(A + "srgbClr", new XAttribute("val", forme.CouleurRemplissage))),
                new XElement(A + "ln",
                    new XAttribute("w", Emu(Math.Max(0, forme.EpaisseurContour))),
                    new XElement(A + "solidFill", new XElement(A + "srgbClr", new XAttribute("val", forme.CouleurContour))))),
            new XElement(P + "txBody",
                new XElement(A + "bodyPr"),
                new XElement(A + "lstStyle"),
                new XElement(A + "p")));

    private static XElement TexteXml(TexteDiapositive texte, int identifiant) =>
        new(P + "sp",
            new XElement(P + "nvSpPr",
                new XElement(P + "cNvPr", new XAttribute("id", identifiant), new XAttribute("name", NomElement(texte, "Zone de texte"))),
                new XElement(P + "cNvSpPr", new XAttribute("txBox", "1")),
                new XElement(P + "nvPr")),
            new XElement(P + "spPr",
                Xfrm(texte),
                new XElement(A + "prstGeom", new XAttribute("prst", "rect"), new XElement(A + "avLst")),
                new XElement(A + "noFill"),
                new XElement(A + "ln", new XElement(A + "noFill"))),
            new XElement(P + "txBody",
                new XElement(A + "bodyPr", new XAttribute("wrap", "square")),
                new XElement(A + "lstStyle"),
                new XElement(A + "p",
                    new XElement(A + "pPr", new XAttribute("algn", texte.AlignementPptx)),
                    new XElement(A + "r",
                        new XElement(A + "rPr",
                            new XAttribute("lang", "fr-FR"),
                            new XAttribute("sz", (int)Math.Round(Math.Clamp(texte.TaillePolice, 1, 4000) * 100)),
                            new XAttribute("b", texte.Gras ? "1" : "0"),
                            new XAttribute("i", texte.Italique ? "1" : "0"),
                            new XAttribute("dirty", "0"),
                            new XElement(A + "solidFill", new XElement(A + "srgbClr", new XAttribute("val", texte.CouleurTexte))),
                            new XElement(A + "latin", new XAttribute("typeface", texte.Police))),
                        new XElement(A + "t", texte.Texte)))));

    private static XElement TableauXml(TableauDiapositive tableau, int identifiant)
    {
        var largeurColonne = Emu(tableau.Largeur / tableau.Colonnes);
        var hauteurLigne = Emu(tableau.Hauteur / tableau.Lignes);

        var grille = new XElement(A + "tblGrid");
        for (var colonne = 0; colonne < tableau.Colonnes; colonne++)
            grille.Add(new XElement(A + "gridCol", new XAttribute("w", largeurColonne)));

        var lignes = new XElement?[tableau.Lignes];
        for (var ligne = 0; ligne < tableau.Lignes; ligne++)
        {
            var contenu = new List<XElement>();
            for (var colonne = 0; colonne < tableau.Colonnes; colonne++)
                contenu.Add(new XElement(A + "tc",
                    CelluleTexte(tableau.LireCellule(ligne, colonne)),
                    new XElement(A + "tcPr")));
            lignes[ligne] = new XElement(A + "tr", new XAttribute("h", hauteurLigne), contenu);
        }

        return new XElement(P + "graphicFrame",
            new XElement(P + "nvGraphicFramePr",
                new XElement(P + "cNvPr", new XAttribute("id", identifiant), new XAttribute("name", NomElement(tableau, "Tableau"))),
                new XElement(P + "cNvGraphicFramePr"),
                new XElement(P + "nvPr")),
            new XElement(P + "xfrm",
                new XElement(A + "off", new XAttribute("x", Emu(tableau.X)), new XAttribute("y", Emu(tableau.Y))),
                new XElement(A + "ext", new XAttribute("cx", Emu(tableau.Largeur)), new XAttribute("cy", Emu(tableau.Hauteur)))),
            new XElement(A + "graphic",
                new XElement(A + "graphicData", new XAttribute("uri", "http://schemas.openxmlformats.org/drawingml/2006/table"),
                    new XElement(A + "tbl",
                        new XElement(A + "tblPr", new XAttribute("firstRow", "1"), new XAttribute("bandRow", "1")),
                        grille,
                        lignes))));
    }

    private static XElement CelluleTexte(string valeur) =>
        new(A + "txBody",
            new XElement(A + "bodyPr"),
            new XElement(A + "lstStyle"),
            new XElement(A + "p",
                new XElement(A + "r",
                    new XElement(A + "rPr", new XAttribute("lang", "fr-FR")),
                    new XElement(A + "t", valeur))));

    private static XElement ImageXml(ImageDiapositive image, int identifiant, string relationId) =>
        new(P + "pic",
            new XElement(P + "nvPicPr",
                new XElement(P + "cNvPr",
                    new XAttribute("id", identifiant),
                    new XAttribute("name", NomElement(image, "Image")),
                    new XAttribute("descr", image.TexteAlternatif)),
                new XElement(P + "cNvPicPr", new XElement(A + "picLocks", new XAttribute("noChangeAspect", "1"))),
                new XElement(P + "nvPr")),
            new XElement(P + "blipFill",
                new XElement(A + "blip", new XAttribute(R + "embed", relationId)),
                new XElement(A + "stretch", new XElement(A + "fillRect"))),
            new XElement(P + "spPr",
                Xfrm(image),
                new XElement(A + "prstGeom", new XAttribute("prst", "rect"), new XElement(A + "avLst"))));

    private static XDocument DocumentProprietes(Presentation presentation)
    {
        var cree = presentation.Proprietes.CreeLe.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        var modifie = presentation.DerniereModification.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(Cp + "coreProperties",
                new XAttribute(XNamespace.Xmlns + "cp", Cp),
                new XAttribute(XNamespace.Xmlns + "dc", Dc),
                new XAttribute(XNamespace.Xmlns + "dcterms", Dcterms),
                new XAttribute(XNamespace.Xmlns + "xsi", Xsi),
                new XElement(Dc + "title", presentation.Titre),
                new XElement(Dc + "creator", presentation.Proprietes.Auteur),
                new XElement(Cp + "lastModifiedBy", presentation.Proprietes.Auteur),
                new XElement(Dc + "subject", presentation.Proprietes.Sujet),
                new XElement(Cp + "keywords", presentation.Proprietes.MotsCles),
                new XElement(Dcterms + "created", new XAttribute(Xsi + "type", "dcterms:W3CDTF"), cree),
                new XElement(Dcterms + "modified", new XAttribute(Xsi + "type", "dcterms:W3CDTF"), modifie)));
    }

    private static XDocument DocumentTypes(int nombreDiapositives, IEnumerable<string> extensions)
    {
        var racine = new XElement(Ct + "Types",
            new XElement(Ct + "Default", new XAttribute("Extension", "rels"), new XAttribute("ContentType", "application/vnd.openxmlformats-package.relationships+xml")),
            new XElement(Ct + "Default", new XAttribute("Extension", "xml"), new XAttribute("ContentType", "application/xml")));

        foreach (var extension in extensions)
            racine.Add(new XElement(Ct + "Default",
                new XAttribute("Extension", extension),
                new XAttribute("ContentType", PptxConstantes.ContentTypeImage(extension))));

        racine.Add(
            new XElement(Ct + "Override", new XAttribute("PartName", "/ppt/presentation.xml"), new XAttribute("ContentType", PptxConstantes.TypeContenuPresentation)),
            new XElement(Ct + "Override", new XAttribute("PartName", "/ppt/slideMasters/slideMaster1.xml"), new XAttribute("ContentType", PptxConstantes.TypeContenuMaitre)),
            new XElement(Ct + "Override", new XAttribute("PartName", "/ppt/slideLayouts/slideLayout1.xml"), new XAttribute("ContentType", PptxConstantes.TypeContenuModele)),
            new XElement(Ct + "Override", new XAttribute("PartName", "/ppt/theme/theme1.xml"), new XAttribute("ContentType", PptxConstantes.TypeContenuTheme)),
            new XElement(Ct + "Override", new XAttribute("PartName", "/docProps/core.xml"), new XAttribute("ContentType", PptxConstantes.TypeContenuProprietes)));

        for (var index = 1; index <= nombreDiapositives; index++)
            racine.Add(new XElement(Ct + "Override",
                new XAttribute("PartName", $"/ppt/slides/slide{index}.xml"),
                new XAttribute("ContentType", PptxConstantes.TypeContenuDiapositive)));

        return new XDocument(new XDeclaration("1.0", "UTF-8", "yes"), racine);
    }

    private static XDocument DocumentTheme()
    {
        static XElement Couleur(string nom, string valeur) =>
            new(A + nom, new XElement(A + "srgbClr", new XAttribute("val", valeur)));

        static XElement Ligne(string largeur) =>
            new(A + "ln",
                new XAttribute("w", largeur), new XAttribute("cap", "flat"), new XAttribute("cmpd", "sng"), new XAttribute("algn", "ctr"),
                new XElement(A + "solidFill", new XElement(A + "schemeClr", new XAttribute("val", "phClr"))),
                new XElement(A + "prstDash", new XAttribute("val", "solid")));

        static XElement Remplissage() =>
            new(A + "solidFill", new XElement(A + "schemeClr", new XAttribute("val", "phClr")));

        return new XDocument(
            new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(A + "theme",
                new XAttribute(XNamespace.Xmlns + "a", PptxConstantes.NsDrawing),
                new XAttribute("name", "PowerPointClone"),
                new XElement(A + "themeElements",
                    new XElement(A + "clrScheme", new XAttribute("name", "PowerPointClone"),
                        new XElement(A + "dk1", new XElement(A + "sysClr", new XAttribute("val", "windowText"), new XAttribute("lastClr", "000000"))),
                        new XElement(A + "lt1", new XElement(A + "sysClr", new XAttribute("val", "window"), new XAttribute("lastClr", "FFFFFF"))),
                        Couleur("dk2", "44546A"), Couleur("lt2", "E7E6E6"),
                        Couleur("accent1", "4472C4"), Couleur("accent2", "ED7D31"),
                        Couleur("accent3", "A5A5A5"), Couleur("accent4", "FFC000"),
                        Couleur("accent5", "5B9BD5"), Couleur("accent6", "70AD47"),
                        Couleur("hlink", "0563C1"), Couleur("folHlink", "954F72")),
                    new XElement(A + "fontScheme", new XAttribute("name", "PowerPointClone"),
                        new XElement(A + "majorFont",
                            new XElement(A + "latin", new XAttribute("typeface", "Calibri Light")),
                            new XElement(A + "ea", new XAttribute("typeface", string.Empty)),
                            new XElement(A + "cs", new XAttribute("typeface", string.Empty))),
                        new XElement(A + "minorFont",
                            new XElement(A + "latin", new XAttribute("typeface", "Calibri")),
                            new XElement(A + "ea", new XAttribute("typeface", string.Empty)),
                            new XElement(A + "cs", new XAttribute("typeface", string.Empty)))),
                    new XElement(A + "fmtScheme", new XAttribute("name", "PowerPointClone"),
                        new XElement(A + "fillStyleLst", Remplissage(), Remplissage(), Remplissage()),
                        new XElement(A + "lnStyleLst", Ligne("9525"), Ligne("25400"), Ligne("38100")),
                        new XElement(A + "effectStyleLst",
                            new XElement(A + "effectStyle", new XElement(A + "effectLst")),
                            new XElement(A + "effectStyle", new XElement(A + "effectLst")),
                            new XElement(A + "effectStyle", new XElement(A + "effectLst"))),
                        new XElement(A + "bgFillStyleLst", Remplissage(), Remplissage(), Remplissage())))));
    }

    private static long Emu(double points) => (long)Math.Round(points * PptxConstantes.EmuParPoint, MidpointRounding.AwayFromZero);

    private static string NomElement(ElementDiapositive element, string prefixe) =>
        string.IsNullOrWhiteSpace(element.Nom) ? prefixe : element.Nom;
}
