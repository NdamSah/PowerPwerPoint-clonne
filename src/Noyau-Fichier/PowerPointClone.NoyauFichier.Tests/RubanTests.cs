using PowerPointClone.NoyauFichier.AutosaveRecuperation;
using PowerPointClone.NoyauFichier.ModeleCore;
using PowerPointClone.NoyauFichier.RubanFichier;
using Xunit;

namespace PowerPointClone.NoyauFichier.Tests;

public sealed class RubanTests
{
    [Fact]
    public void RaccourcisFichier_Expose_Les_Raccourcis_Attendus()
    {
        var raccourcis = RaccourcisFichier.Tous.Select(r => r.Touches).ToList();

        Assert.Contains("Ctrl+N", raccourcis);
        Assert.Contains("Ctrl+O", raccourcis);
        Assert.Contains("Ctrl+S", raccourcis);
        Assert.Contains("Ctrl+Maj+S", raccourcis);
        Assert.Contains("Ctrl+P", raccourcis);
        Assert.Contains("Ctrl+Z", raccourcis);
        Assert.Contains("Ctrl+Y", raccourcis);
        Assert.Contains("Ctrl+C", raccourcis);
        Assert.Contains("Ctrl+X", raccourcis);
        Assert.Contains("Ctrl+V", raccourcis);
    }

    [Fact]
    public void FichierViewModel_Initialise_Les_Commandes()
    {
        var viewModel = new FichierViewModel();

        Assert.False(viewModel.AUnePresentation);
        Assert.False(viewModel.EnregistrerCommande.CanExecute(null));
        Assert.False(viewModel.AnnulerCommande.CanExecute(null));
        Assert.False(viewModel.CollerCommande.CanExecute(null));
        Assert.True(viewModel.NouvellePresentationCommande.CanExecute(null));
        Assert.True(viewModel.RecupererSauvegardeCommande.CanExecute(null));
    }

    [Fact]
    public void FichierViewModel_Cree_Et_Enregistre_Une_Presentation()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            var viewModel = new FichierViewModel(new ServiceSauvegardeAutomatique(Path.Combine(dossier, "recuperation")));
            viewModel.NouvellePresentationCommande.Execute(null);

            Assert.True(viewModel.AUnePresentation);
            Assert.True(viewModel.EnregistrerCommande.CanExecute(null));

            var chemin = viewModel.EnregistrerVers(Path.Combine(dossier, "essai"));

            Assert.EndsWith(".pptx", chemin);
            Assert.True(File.Exists(chemin));
            Assert.False(viewModel.Presentation!.EstModifiee);
            Assert.Contains(chemin, viewModel.Recents);
            Assert.True(viewModel.AMessage);
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }

    [Fact]
    public void FichierViewModel_Annule_Une_Action_De_L_Historique()
    {
        var viewModel = new FichierViewModel();
        var presentation = viewModel.NouvellePresentation();
        Diapositive? diapositive = null;
        viewModel.Historique.Executer(new UndoRedo.ActionAnnulable(
            "Ajouter",
            () => diapositive = presentation.AjouterDiapositive(),
            () => presentation.SupprimerDiapositive(diapositive!)));

        Assert.True(viewModel.AnnulerCommande.CanExecute(null));
        Assert.True(viewModel.Annuler());
        Assert.False(viewModel.Annuler());
    }

    [Fact]
    public void FichierViewModel_Recupere_La_Derniere_Sauvegarde()
    {
        var dossier = DossierTemporaire.Creer();
        try
        {
            var service = new ServiceSauvegardeAutomatique(Path.Combine(dossier, "recuperation"));
            var viewModel = new FichierViewModel(service);
            var presentation = viewModel.NouvellePresentation();
            presentation.AjouterDiapositive();
            service.Sauvegarder(presentation, new DateTime(2026, 12, 2, 9, 0, 0));

            Assert.True(viewModel.RecupererDerniereSauvegarde());
            Assert.Equal(2, viewModel.Presentation!.NombreDiapositives);
        }
        finally
        {
            DossierTemporaire.Supprimer(dossier);
        }
    }
}
