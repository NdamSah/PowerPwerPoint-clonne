using System.Globalization;
using System.Text;

namespace PowerPointClone.NoyauFichier.FichierImprimer;

public sealed class OptionsImpression
{
    public const int MaximumParPage = 9;
    public const string PlageToutes = "Toutes";

    private int _parPage = 1;

    public string Plage { get; set; } = PlageToutes;

    public int ParPage
    {
        get => _parPage;
        set
        {
            if (value < 1 || value > MaximumParPage)
                throw new ArgumentOutOfRangeException(nameof(value), $"Le nombre de diapositives par page doit être compris entre 1 et {MaximumParPage}.");
            _parPage = value;
        }
    }

    public bool InclureNumero { get; set; } = true;
    public bool InclureNotes { get; set; }
    public bool EnCouleur { get; set; } = true;

    public IReadOnlyList<int> ResoudrePlage(int nombreDiapositives)
    {
        if (nombreDiapositives <= 0)
            return Array.Empty<int>();

        var plage = string.IsNullOrWhiteSpace(Plage) ? PlageToutes : Plage.Trim();
        if (plage.Equals(PlageToutes, StringComparison.OrdinalIgnoreCase))
            return Enumerable.Range(1, nombreDiapositives).ToList();

        var numeros = new SortedSet<int>();
        foreach (var morceau in plage.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var bornes = morceau.Split('-', StringSplitOptions.TrimEntries);
            if (bornes.Length == 1)
            {
                var numero = LireNumero(bornes[0]);
                VerifierNumero(numero, nombreDiapositives);
                numeros.Add(numero);
            }
            else if (bornes.Length == 2)
            {
                var debut = LireNumero(bornes[0]);
                var fin = LireNumero(bornes[1]);
                VerifierNumero(debut, nombreDiapositives);
                VerifierNumero(fin, nombreDiapositives);
                if (debut > fin)
                    throw new ArgumentException("La plage d'impression est inversée.", nameof(Plage));
                for (var numero = debut; numero <= fin; numero++)
                    numeros.Add(numero);
            }
            else
            {
                throw new ArgumentException($"La plage d'impression « {morceau} » est invalide.", nameof(Plage));
            }
        }

        return numeros.ToList();
    }

    public string Decrire(int nombreDiapositives)
    {
        var numeros = ResoudrePlage(nombreDiapositives);
        var description = new StringBuilder($"{numeros.Count} diapositive(s) sur {nombreDiapositives}");
        if (ParPage > 1)
            description.Append($", {ParPage} par page");
        if (InclureNotes)
            description.Append(", avec notes");
        return description.ToString();
    }

    private static int LireNumero(string valeur) =>
        int.TryParse(valeur, NumberStyles.Integer, CultureInfo.InvariantCulture, out var numero) && numero > 0
            ? numero
            : throw new ArgumentException($"Le numéro « {valeur} » est invalide.", "Plage");

    private static void VerifierNumero(int numero, int nombreDiapositives)
    {
        if (numero > nombreDiapositives)
            throw new ArgumentException($"La diapositive {numero} dépasse les {nombreDiapositives} diapositives de la présentation.", "Plage");
    }
}
