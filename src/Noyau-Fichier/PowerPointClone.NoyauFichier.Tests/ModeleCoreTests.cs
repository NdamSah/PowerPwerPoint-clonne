using PowerPointClone.NoyauFichier.ModeleCore;
using Xunit;

namespace PowerPointClone.NoyauFichier.Tests;

public sealed class ModeleCoreTests
{
    [Fact]
    public void Presentation_Ajoute_Et_Supprime_Des_Diapositives()
    {
        var presentation = new Presentation();
        var diapositive = presentation.AjouterDiapositive();

        Assert.Equal(1, presentation.NombreDiapositives);
        Assert.Same(diapositive, presentation.DiapositiveCourante);
        Assert.True(presentation.SupprimerDiapositive(diapositive));
        Assert.Equal(0, presentation.NombreDiapositives);
        Assert.Null(presentation.DiapositiveCourante);
    }

    [Fact]
    public void Diapositive_Clone_Genere_De_Nouveaux_Identifiants()
    {
        var diapositive = new Diapositive { Titre = "Plan" };
        diapositive.Ajouter(new TexteDiapositive { Texte = "Bonjour" });
        diapositive.Ajouter(new FormeDiapositive { Largeur = 200, Hauteur = 80 });

        var copie = diapositive.Cloner();

        Assert.Equal("Plan", copie.Titre);
        Assert.Equal(2, copie.Elements.Count);
        Assert.NotEqual(diapositive.Id, copie.Id);
        Assert.All(copie.Elements, element => Assert.DoesNotContain(diapositive.Elements, original => original.Id == element.Id));
    }

    [Fact]
    public void Tableau_Refuse_Les_Indices_Hors_Limites()
    {
        var tableau = new TableauDiapositive(2, 3);
        tableau.DefinirCellule(0, 0, "Titre");

        Assert.Equal("Titre", tableau.LireCellule(0, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => tableau.LireCellule(2, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => tableau.DefinirCellule(0, 3, "x"));
    }

    [Fact]
    public void Tableau_Ajoute_Lignes_Et_Colonnes()
    {
        var tableau = new TableauDiapositive(2, 2);
        tableau.AjouterLigne();
        tableau.AjouterColonne();

        Assert.Equal(3, tableau.Lignes);
        Assert.Equal(3, tableau.Colonnes);
    }

    [Fact]
    public void Format_Refuse_Les_Dimensions_Negatives()
    {
        var format = new FormatDiapositive();
        Assert.Throws<ArgumentOutOfRangeException>(() => format.Definir(-1, 540));
        Assert.True(format.EstSeizeNeuvieme);
    }

    [Fact]
    public void Element_Definit_Position_Et_Taille()
    {
        var forme = new FormeDiapositive();
        forme.DefinirPosition(40, 60);
        forme.DefinirTaille(300, 120);

        Assert.Equal(40, forme.X);
        Assert.Equal(60, forme.Y);
        Assert.Equal(300, forme.Largeur);
        Assert.Equal(120, forme.Hauteur);
        Assert.Throws<ArgumentOutOfRangeException>(() => forme.DefinirTaille(0, 10));
    }

    [Fact]
    public void Presentation_Signale_Les_Modifications()
    {
        var presentation = new Presentation();
        var notifications = 0;
        presentation.Modifiee += (_, _) => notifications++;
        presentation.AjouterDiapositive();

        Assert.True(presentation.EstModifiee);
        Assert.Equal(1, notifications);

        presentation.MarquerEnregistree();
        Assert.False(presentation.EstModifiee);
    }

    [Fact]
    public void Diapositive_Refuse_Un_Element_Deja_Present()
    {
        var diapositive = new Diapositive();
        var texte = new TexteDiapositive();
        diapositive.Ajouter(texte);

        Assert.Throws<ArgumentException>(() => diapositive.Ajouter(texte));
    }
}
