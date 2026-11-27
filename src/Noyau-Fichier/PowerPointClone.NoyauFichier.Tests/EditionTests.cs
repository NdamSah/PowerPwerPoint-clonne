using PowerPointClone.NoyauFichier.ModeleCore;
using PowerPointClone.NoyauFichier.PressePapiers;
using PowerPointClone.NoyauFichier.Selection;
using PowerPointClone.NoyauFichier.UndoRedo;
using Xunit;

namespace PowerPointClone.NoyauFichier.Tests;

public sealed class EditionTests
{
    [Fact]
    public void Historique_Annule_Et_Retablit_Un_Ajout()
    {
        var presentation = new Presentation();
        var historique = new GestionnaireAnnulation();
        Diapositive? diapositive = null;

        var commande = new ActionAnnulable(
            "Ajouter une diapositive",
            () => diapositive = presentation.AjouterDiapositive(),
            () => presentation.SupprimerDiapositive(diapositive!));

        historique.Executer(commande);
        Assert.Equal(1, presentation.NombreDiapositives);
        Assert.True(historique.EstAnnulable);
        Assert.Equal("Ajouter une diapositive", historique.LibelleAnnuler);

        Assert.True(historique.Annuler());
        Assert.Equal(0, presentation.NombreDiapositives);
        Assert.True(historique.EstRetablissable);

        Assert.True(historique.Retablir());
        Assert.Equal(1, presentation.NombreDiapositives);
    }

    [Fact]
    public void Historique_Vide_La_Pile_De_Retablissement()
    {
        var historique = new GestionnaireAnnulation();
        var compteur = 0;

        historique.Executer(new ActionAnnulable("Un", () => compteur++, () => compteur--));
        historique.Annuler();
        Assert.True(historique.EstRetablissable);

        historique.Executer(new ActionAnnulable("Deux", () => compteur += 2, () => compteur -= 2));
        Assert.False(historique.EstRetablissable);
        Assert.Equal(2, compteur);
    }

    [Fact]
    public void Historique_Respecte_La_Capacite()
    {
        var historique = new GestionnaireAnnulation { Capacite = 3 };
        for (var index = 0; index < 5; index++)
        {
            var libelle = index.ToString();
            historique.Enregistrer(new ActionAnnulable(libelle, () => { }, () => { }));
        }

        Assert.Equal("4", historique.LibelleAnnuler);
        historique.Annuler();
        historique.Annuler();
        historique.Annuler();
        Assert.False(historique.EstAnnulable);
    }

    [Fact]
    public void Selection_Ajoute_Bascule_Et_Vide()
    {
        var selection = new ServiceSelection();
        var premier = new TexteDiapositive();
        var second = new FormeDiapositive();

        selection.Selectionner(premier);
        Assert.True(selection.Ajouter(second));
        Assert.Equal(2, selection.Compte);
        Assert.False(selection.Ajouter(second));

        Assert.True(selection.Basculer(premier));
        Assert.False(selection.EstSelectionne(premier));

        selection.Vider();
        Assert.True(selection.EstVide);
    }

    [Fact]
    public void PressePapiers_Copie_Et_Colle_Avec_Decalage()
    {
        var pressePapiers = new ServicePressePapiers();
        var source = new TexteDiapositive { Texte = "Bonjour", X = 100, Y = 50 };
        var destination = new Diapositive();

        pressePapiers.Copier(new[] { source });
        var colles = pressePapiers.Coller(destination);

        var copie = Assert.IsType<TexteDiapositive>(Assert.Single(colles));
        Assert.Equal("Bonjour", copie.Texte);
        Assert.NotEqual(source.Id, copie.Id);
        Assert.Equal(112, copie.X);
        Assert.Equal(62, copie.Y);
        Assert.Single(destination.Elements);
    }

    [Fact]
    public void PressePapiers_Coupe_Retire_Les_Elements()
    {
        var pressePapiers = new ServicePressePapiers();
        var diapositive = new Diapositive();
        var forme = diapositive.Ajouter(new FormeDiapositive());
        var texte = diapositive.Ajouter(new TexteDiapositive());

        var nombre = pressePapiers.Couper(new ElementDiapositive[] { forme, texte }, diapositive);

        Assert.Equal(2, nombre);
        Assert.Empty(diapositive.Elements);
        Assert.Equal(2, pressePapiers.Contenu.Count);
    }
}
