using PowerPointClone.NoyauFichier.AutosaveRecuperation;
using PowerPointClone.NoyauFichier.FichierAccueilNouveau;
using PowerPointClone.NoyauFichier.FichierEnregistrer;
using PowerPointClone.NoyauFichier.FichierExporter;
using PowerPointClone.NoyauFichier.FichierImprimer;
using PowerPointClone.NoyauFichier.FichierInfosCompte;
using PowerPointClone.NoyauFichier.FichierOuvrir;
using PowerPointClone.NoyauFichier.ImportExportPptx;
using PowerPointClone.NoyauFichier.ModeleCore;
using Xunit;

namespace PowerPointClone.NoyauFichier.Tests;

public sealed class FichierTests
{
    private static Presentation CreerPresentation()
    {
        var presentation = new Presentation { Titre = "Rapport annuel" };
        var diapositive = presentation.AjouterDiapositive(diapositive: new Diapositive { Titre = "Introduction" });
        diapositive.Ajouter(new TexteDiapositive { Nom = "Titre", Texte = "Bienvenue", TaillePolice = 32, Gras = true, X = 40, Y = 30 });
        diapositive.Ajouter(new FormeDiapositive { Nom = "Bloc", Type = TypeForme.Ellipse, Largeur = 300, Hauteur = 150 });
        var tableau = diapositive.Ajouter(new TableauDiapositive(2, 2) { Nom = "Chiffres", Largeur = 400, Hauteur = 120 });
        tableau.DefinirCellule(0, 0, "Mois");
        tableau.DefinirCellule(0, 1, "Ventes");
        tableau.DefinirCellule(1, 0, "Janvier");
        tableau.DefinirCellule(1, 1, "1200");
        var seconde = presentation.AjouterDiapositive(diapositive: new Diapositive { Titre = "Conclusion" });
        seconde.Ajouter(new TexteDiapositive { Texte = "Merci" });
        return presentation;
    }

    [Fact]
    public void NouvellePresentation_Ajoute_Une_Diapositive()
    {
        var presentation = new ServiceNouvellePresentation().Creer();

        Assert.Equal(1, presentation.NombreDiapositives);
        Assert.Empty(presentation.Diapositives[0].Elements);
        Assert.False(presentation.EstModifiee);
    }

    [Fact]
    public void NouvellePresentation_ModeleTitreContenu_Ajoute_Deux_Diapositives()
    {
        var presentation = new ServiceNouvellePresentation().Creer(ModelesPresentation.Tous[1], "Soutenance");

        Assert.Equal(2, presentation.NombreDiapositives);
        Assert.Equal("Soutenance", presentation.Diapositives[0].Titre);
        Assert.NotEmpty(presentation.Diapositives[0].Elements);
    }

    [Fact]
    public void EnregistrerPuisOuvrir_Conserve_Le_Contenu()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            var presentation = CreerPresentation();
            var chemin = Path.Combine(dossier, "rapport.pptx");
            var serviceEnregistrer = new ServiceEnregistrer();
            serviceEnregistrer.EnregistrerSous(presentation, chemin);
            Assert.True(File.Exists(chemin));
            Assert.False(presentation.EstModifiee);

            var relue = new ServiceOuvrir().Ouvrir(chemin);

            Assert.Equal("Rapport annuel", relue.Titre);
            Assert.Equal(2, relue.NombreDiapositives);
            Assert.Equal("Introduction", relue.Diapositives[0].Titre);
            Assert.Equal(3, relue.Diapositives[0].Elements.Count);

            var texte = Assert.IsType<TexteDiapositive>(relue.Diapositives[0].Elements.First(e => e is TexteDiapositive));
            Assert.Equal("Bienvenue", texte.Texte);
            Assert.Equal(32, texte.TaillePolice);
            Assert.True(texte.Gras);

            var forme = Assert.IsType<FormeDiapositive>(relue.Diapositives[0].Elements.First(e => e is FormeDiapositive));
            Assert.Equal(TypeForme.Ellipse, forme.Type);
            Assert.Equal(300, forme.Largeur);

            var tableau = Assert.IsType<TableauDiapositive>(relue.Diapositives[0].Elements.First(e => e is TableauDiapositive));
            Assert.Equal("Ventes", tableau.LireCellule(0, 1));
            Assert.Equal("1200", tableau.LireCellule(1, 1));

            Assert.Equal(960, relue.Format.Largeur);
            Assert.Equal(540, relue.Format.Hauteur);
            Assert.Empty(new ServiceOuvrir().Recents);
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }

    [Fact]
    public void Pptx_Conserve_Les_Images()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            byte[] png =
            {
                0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D,
                0x49, 0x48, 0x44, 0x52, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
                0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89
            };
            var presentation = new Presentation { Titre = "Images" };
            var diapositive = presentation.AjouterDiapositive();
            diapositive.Ajouter(new ImageDiapositive { DonneesImage = png, TexteAlternatif = "Logo" });

            var chemin = Path.Combine(dossier, "images.pptx");
            EcrivainPptx.Enregistrer(presentation, chemin);
            var relue = LecteurPptx.Lire(chemin);

            var image = Assert.IsType<ImageDiapositive>(Assert.Single(relue.Diapositives[0].Elements));
            Assert.Equal("Logo", image.TexteAlternatif);
            Assert.NotNull(image.DonneesImage);
            Assert.Equal(png, image.DonneesImage);
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }

    [Fact]
    public void EnregistrerSous_Ajoute_L_Extension_Et_Refuse_Les_Autres()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            var presentation = new Presentation();
            presentation.AjouterDiapositive();
            var chemin = new ServiceEnregistrer().EnregistrerSous(presentation, Path.Combine(dossier, "sans-extension"));

            Assert.EndsWith(".pptx", chemin);
            Assert.True(File.Exists(chemin));
            Assert.Throws<ArgumentException>(() => ServiceEnregistrer.NormaliserChemin(Path.Combine(dossier, "fichier.pdf")));
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }

    [Fact]
    public void Enregistrer_Sans_Chemin_Leve_Une_Exception()
    {
        var presentation = new Presentation();
        Assert.Throws<InvalidOperationException>(() => new ServiceEnregistrer().Enregistrer(presentation));
    }

    [Fact]
    public void Ouvrir_Un_Fichier_Introuvable_Leve_Une_Exception()
    {
        Assert.Throws<FileNotFoundException>(() => new ServiceOuvrir().Ouvrir(Path.Combine(Path.GetTempPath(), "absent-" + Guid.NewGuid() + ".pptx")));
    }

    [Fact]
    public void ExportSvg_Cree_Un_Fichier_Par_Diapositive()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            var presentation = CreerPresentation();
            var fichiers = new ServiceExport().ExporterEnSvg(presentation, dossier);

            Assert.Equal(2, fichiers.Count);
            Assert.All(fichiers, fichier => Assert.True(File.Exists(fichier)));
            var contenu = File.ReadAllText(fichiers[0]);
            Assert.Contains("<svg", contenu);
            Assert.Contains("Bienvenue", contenu);
            Assert.Contains("Janvier", contenu);
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }

    [Fact]
    public void ExportPlanTexte_Contient_Les_Titres()
    {
        var plan = new ServiceExport().ExporterEnPlanTexte(CreerPresentation());

        Assert.Contains("# Rapport annuel", plan);
        Assert.Contains("## Diapositive 1 : Introduction", plan);
        Assert.Contains("Bienvenue", plan);
        Assert.Contains("## Diapositive 2 : Conclusion", plan);
    }

    [Fact]
    public void Impression_Respecte_La_Plage_Et_Le_Nombre_Par_Page()
    {
        var presentation = CreerPresentation();
        presentation.AjouterDiapositive();
        presentation.AjouterDiapositive();

        var options = new OptionsImpression { Plage = "1-2,4", ParPage = 2 };
        var pages = new ServiceImpression().ConstruirePages(presentation, options);

        Assert.Equal(2, pages.Count);
        Assert.Equal(new[] { 1, 2 }, pages[0].Diapositives.Select(d => d.Numero));
        Assert.Equal(new[] { 4 }, pages[1].Diapositives.Select(d => d.Numero));
    }

    [Fact]
    public void Impression_Refuse_Une_Plage_Invalide()
    {
        var presentation = CreerPresentation();
        var options = new OptionsImpression { Plage = "1-9" };

        Assert.Throws<ArgumentException>(() => options.ResoudrePlage(presentation.NombreDiapositives));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.ParPage = 0);
    }

    [Fact]
    public void Impression_Envoie_Les_Pages_A_L_Imprimante()
    {
        var presentation = CreerPresentation();
        var imprimante = new ImprimanteEspion();

        var pages = new ServiceImpression().Imprimer(presentation, imprimante);

        Assert.Equal(2, pages.Count);
        Assert.NotNull(imprimante.DernieresPages);
        Assert.Equal(2, imprimante.DernieresPages!.Count);
    }

    [Fact]
    public void InfosCompte_Retourne_Les_Compteurs()
    {
        var presentation = CreerPresentation();
        var service = new ServiceInfosCompte(new CompteUtilisateur("Moustapha", "moustapha@exemple.cm", "Étudiante"));

        var infos = service.ObtenirInfos(presentation);
        Assert.Equal(2, infos.NombreDiapositives);
        Assert.Equal(4, infos.NombreElements);
        Assert.Equal("Moustapha", service.Compte.Nom);
        Assert.Equal("Rapport annuel", service.ObtenirProprietes(presentation)["Titre"]);

        service.AppliquerProprietes(presentation, new Dictionary<string, string> { ["Sujet"] = "Budget", ["Auteur"] = "Moustapha" });
        Assert.Equal("Budget", presentation.Proprietes.Sujet);
        Assert.Equal("Moustapha", presentation.Proprietes.Auteur);
    }

    [Fact]
    public void SauvegardeAutomatique_Est_Recuperable_Et_Supprimable()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            var service = new ServiceSauvegardeAutomatique(Path.Combine(dossier, "recuperation"));
            var presentation = CreerPresentation();
            var sauvegarde = service.Sauvegarder(presentation, new DateTime(2026, 12, 2, 10, 30, 0));

            var recuperables = service.ListerRecuperables();
            Assert.Single(recuperables);
            Assert.Equal(sauvegarde.Chemin, recuperables[0].Chemin);
            Assert.Equal("Rapport annuel", recuperables[0].Titre);

            var relue = service.Recuperer(sauvegarde);
            Assert.Equal(2, relue.NombreDiapositives);
            Assert.Null(relue.CheminFichier);

            Assert.True(service.Supprimer(sauvegarde));
            Assert.Empty(service.ListerRecuperables());
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }

    [Fact]
    public void SauvegardeAutomatique_Respecte_L_Intervalle()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            var service = new ServiceSauvegardeAutomatique(Path.Combine(dossier, "recuperation"))
            {
                Intervalle = TimeSpan.FromMinutes(5)
            };
            var presentation = CreerPresentation();
            var depart = new DateTime(2026, 12, 2, 10, 0, 0);

            Assert.True(service.SauvegardeNecessaire(depart));
            service.Sauvegarder(presentation, depart);
            Assert.False(service.SauvegardeNecessaire(depart.AddMinutes(1)));
            Assert.True(service.SauvegardeNecessaire(depart.AddMinutes(6)));
            Assert.Null(service.SauvegarderSiNecessaire(presentation, depart.AddMinutes(2)));
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }

    private sealed class ImprimanteEspion : IImprimanteDiapositives
    {
        public IReadOnlyList<PageImpression>? DernieresPages { get; private set; }

        public void Imprimer(IReadOnlyList<PageImpression> pages) => DernieresPages = pages;
    }
}
