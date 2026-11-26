using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.FichierAccueilNouveau;

public sealed class ServiceNouvellePresentation
{
    public Presentation Creer(ModelePresentation? modele = null, string titre = Presentation.TitreParDefaut)
    {
        var choix = modele ?? ModelesPresentation.Vide;
        var presentation = new Presentation { Titre = string.IsNullOrWhiteSpace(titre) ? Presentation.TitreParDefaut : titre };

        if (choix.AjouteDiapositiveTitre)
        {
            var diapositiveTitre = presentation.AjouterDiapositive(diapositive: new Diapositive { Titre = presentation.Titre });
            diapositiveTitre.Ajouter(new TexteDiapositive
            {
                Nom = "Titre",
                Texte = presentation.Titre,
                TaillePolice = 40,
                Gras = true,
                X = 60,
                Y = 180,
                Largeur = 840,
                Hauteur = 90
            });

            if (choix.AjouteContenu)
            {
                var diapositiveContenu = presentation.AjouterDiapositive(diapositive: new Diapositive { Titre = "Contenu" });
                diapositiveContenu.Ajouter(new TexteDiapositive
                {
                    Nom = "Contenu",
                    Texte = "Cliquez pour ajouter du texte",
                    TaillePolice = 22,
                    X = 60,
                    Y = 120,
                    Largeur = 840,
                    Hauteur = 120
                });
            }
        }
        else
        {
            presentation.AjouterDiapositive(diapositive: new Diapositive { Titre = "Diapositive 1" });
        }

        presentation.IndexDiapositiveCourante = 0;
        presentation.MarquerEnregistree();
        return presentation;
    }
}
