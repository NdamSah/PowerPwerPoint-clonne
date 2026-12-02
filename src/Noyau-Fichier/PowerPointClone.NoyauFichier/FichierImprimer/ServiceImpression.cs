using PowerPointClone.NoyauFichier.ModeleCore;

namespace PowerPointClone.NoyauFichier.FichierImprimer;

public sealed record DiapositiveImprimee(int Numero, Diapositive Diapositive, double Largeur, double Hauteur);

public sealed record PageImpression(int Numero, IReadOnlyList<DiapositiveImprimee> Diapositives);

public interface IImprimanteDiapositives
{
    void Imprimer(IReadOnlyList<PageImpression> pages);
}

public sealed class ServiceImpression
{
    public IReadOnlyList<PageImpression> ConstruirePages(Presentation presentation, OptionsImpression? options = null)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        var choix = options ?? new OptionsImpression();
        var numeros = choix.ResoudrePlage(presentation.NombreDiapositives);
        var parPage = Math.Clamp(choix.ParPage, 1, OptionsImpression.MaximumParPage);
        var pages = new List<PageImpression>();

        for (var debut = 0; debut < numeros.Count; debut += parPage)
        {
            var diapositives = numeros
                .Skip(debut)
                .Take(parPage)
                .Select(numero => new DiapositiveImprimee(numero, presentation.Diapositives[numero - 1], presentation.Format.Largeur, presentation.Format.Hauteur))
                .ToList();
            pages.Add(new PageImpression(pages.Count + 1, diapositives));
        }

        return pages;
    }

    public IReadOnlyList<PageImpression> Imprimer(Presentation presentation, IImprimanteDiapositives imprimante, OptionsImpression? options = null)
    {
        ArgumentNullException.ThrowIfNull(imprimante);
        var pages = ConstruirePages(presentation, options);
        if (pages.Count > 0)
            imprimante.Imprimer(pages);
        return pages;
    }
}
