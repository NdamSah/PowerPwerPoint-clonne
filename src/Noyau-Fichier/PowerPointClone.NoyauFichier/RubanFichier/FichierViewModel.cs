using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using PowerPointClone.NoyauFichier.AutosaveRecuperation;
using PowerPointClone.NoyauFichier.FichierAccueilNouveau;
using PowerPointClone.NoyauFichier.FichierEnregistrer;
using PowerPointClone.NoyauFichier.FichierExporter;
using PowerPointClone.NoyauFichier.FichierImprimer;
using PowerPointClone.NoyauFichier.FichierInfosCompte;
using PowerPointClone.NoyauFichier.FichierOuvrir;
using PowerPointClone.NoyauFichier.ImportExportPptx;
using PowerPointClone.NoyauFichier.ModeleCore;
using PowerPointClone.NoyauFichier.PressePapiers;
using PowerPointClone.NoyauFichier.Selection;
using PowerPointClone.NoyauFichier.UndoRedo;

namespace PowerPointClone.NoyauFichier.RubanFichier;

public sealed class FichierViewModel : INotifyPropertyChanged
{
    private readonly ServiceNouvellePresentation _nouvellePresentation = new();
    private readonly ServiceOuvrir _ouvrir = new();
    private readonly ServiceEnregistrer _enregistrer = new();
    private readonly ServiceExport _export = new();
    private readonly ServiceImpression _impression = new();
    private readonly ServiceSauvegardeAutomatique _sauvegardeAutomatique;
    private Presentation? _presentation;
    private string? _message;
    private IReadOnlyList<PageImpression> _apercuImpression = Array.Empty<PageImpression>();

    public FichierViewModel() : this(new ServiceSauvegardeAutomatique()) { }

    public FichierViewModel(ServiceSauvegardeAutomatique sauvegardeAutomatique)
    {
        _sauvegardeAutomatique = sauvegardeAutomatique ?? throw new ArgumentNullException(nameof(sauvegardeAutomatique));
        Historique = new GestionnaireAnnulation();
        Selection = new ServiceSelection();
        PressePapiers = new ServicePressePapiers();
        InfosCompte = new ServiceInfosCompte();

        NouvellePresentationCommande = new RelayCommande(() => NouvellePresentation());
        OuvrirCommande = new RelayCommande(Ouvrir);
        EnregistrerCommande = new RelayCommande(Enregistrer, () => AUnePresentation);
        EnregistrerSousCommande = new RelayCommande(EnregistrerSous, () => AUnePresentation);
        ExporterCommande = new RelayCommande(Exporter, () => AUnePresentation);
        ImprimerCommande = new RelayCommande(PreparerImpression, () => AUnePresentation);
        FermerCommande = new RelayCommande(Fermer, () => AUnePresentation);
        AnnulerCommande = new RelayCommande(() => Annuler(), () => Historique.EstAnnulable);
        RetablirCommande = new RelayCommande(() => Retablir(), () => Historique.EstRetablissable);
        CopierCommande = new RelayCommande(() => Copier(), () => AUnePresentation && !Selection.EstVide);
        CouperCommande = new RelayCommande(() => Couper(), () => AUnePresentation && !Selection.EstVide);
        CollerCommande = new RelayCommande(() => Coller(), () => AUnePresentation && !PressePapiers.EstVide);
        SauvegardeAutomatiqueCommande = new RelayCommande(() => SauvegarderAutomatiquement(), () => AUnePresentation);
        RecupererSauvegardeCommande = new RelayCommande(() => RecupererDerniereSauvegarde());

        Historique.HistoriqueModifie += (_, _) => ActualiserCommandes();
        Selection.SelectionModifiee += (_, _) => ActualiserCommandes();
    }

    public GestionnaireAnnulation Historique { get; }
    public ServiceSelection Selection { get; }
    public ServicePressePapiers PressePapiers { get; }
    public ServiceInfosCompte InfosCompte { get; }
    public ServiceOuvrir ServiceOuvrir => _ouvrir;
    public ServiceEnregistrer ServiceEnregistrer => _enregistrer;
    public ServiceSauvegardeAutomatique ServiceSauvegardeAutomatique => _sauvegardeAutomatique;

    public Presentation? Presentation
    {
        get => _presentation;
        private set
        {
            if (ReferenceEquals(_presentation, value))
                return;
            _presentation = value;
            ProprieteModifiee(nameof(Presentation));
            ProprieteModifiee(nameof(AUnePresentation));
            ProprieteModifiee(nameof(Titre));
            ActualiserCommandes();
        }
    }

    public bool AUnePresentation => _presentation is not null;

    public string Titre => _presentation?.Titre ?? "Aucune présentation ouverte";

    public ObservableCollection<string> Recents { get; } = new();

    public IReadOnlyList<PageImpression> ApercuImpression
    {
        get => _apercuImpression;
        private set
        {
            _apercuImpression = value;
            ProprieteModifiee(nameof(ApercuImpression));
            ProprieteModifiee(nameof(AApercuImpression));
        }
    }

    public bool AApercuImpression => _apercuImpression.Count > 0;

    public string? Message
    {
        get => _message;
        private set
        {
            _message = value;
            ProprieteModifiee(nameof(Message));
            ProprieteModifiee(nameof(AMessage));
        }
    }

    public bool AMessage => !string.IsNullOrWhiteSpace(_message);

    public RelayCommande NouvellePresentationCommande { get; }
    public RelayCommande OuvrirCommande { get; }
    public RelayCommande EnregistrerCommande { get; }
    public RelayCommande EnregistrerSousCommande { get; }
    public RelayCommande ExporterCommande { get; }
    public RelayCommande ImprimerCommande { get; }
    public RelayCommande FermerCommande { get; }
    public RelayCommande AnnulerCommande { get; }
    public RelayCommande RetablirCommande { get; }
    public RelayCommande CopierCommande { get; }
    public RelayCommande CouperCommande { get; }
    public RelayCommande CollerCommande { get; }
    public RelayCommande SauvegardeAutomatiqueCommande { get; }
    public RelayCommande RecupererSauvegardeCommande { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public Presentation NouvellePresentation(ModelePresentation? modele = null)
    {
        var presentation = _nouvellePresentation.Creer(modele ?? ModelesPresentation.Vide);
        Presentation = presentation;
        Historique.Vider();
        Selection.Vider();
        ApercuImpression = Array.Empty<PageImpression>();
        Message = $"Nouvelle présentation « {presentation.Titre} ».";
        ActualiserCommandes();
        return presentation;
    }

    public void Ouvrir()
    {
        var dialogue = new OpenFileDialog
        {
            Title = "Ouvrir une présentation",
            Filter = "Présentation PowerPoint (*.pptx)|*.pptx|Tous les fichiers (*.*)|*.*"
        };
        if (dialogue.ShowDialog() == true)
            ChargerDepuis(dialogue.FileName);
    }

    public Presentation? ChargerDepuis(string chemin)
    {
        try
        {
            Presentation = _ouvrir.Ouvrir(chemin);
            Historique.Vider();
            Selection.Vider();
            Message = $"Présentation ouverte : {chemin}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or FormatPptxException)
        {
            Message = $"Impossible d'ouvrir la présentation : {ex.Message}";
            return null;
        }

        ActualiserRecents();
        ActualiserCommandes();
        return Presentation;
    }

    public void Enregistrer()
    {
        if (Presentation is null)
            return;
        if (string.IsNullOrWhiteSpace(Presentation.CheminFichier))
        {
            EnregistrerSous();
            return;
        }

        try
        {
            EnregistrerVers(Presentation.CheminFichier);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Message = $"Enregistrement impossible : {ex.Message}";
        }
    }

    public void EnregistrerSous()
    {
        if (Presentation is null)
            return;

        var dialogue = new SaveFileDialog
        {
            Title = "Enregistrer la présentation",
            Filter = "Présentation PowerPoint (*.pptx)|*.pptx",
            DefaultExt = ".pptx",
            AddExtension = true,
            FileName = string.IsNullOrWhiteSpace(Presentation.Titre) ? "Sans titre.pptx" : Presentation.Titre + ".pptx"
        };
        if (dialogue.ShowDialog() != true)
            return;

        try
        {
            EnregistrerVers(dialogue.FileName);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Message = $"Enregistrement impossible : {ex.Message}";
        }
    }

    public string EnregistrerVers(string chemin)
    {
        if (Presentation is null)
            throw new InvalidOperationException("Aucune présentation n'est ouverte.");

        var complet = _enregistrer.EnregistrerSous(Presentation, chemin);
        _ouvrir.AjouterRecent(complet);
        ActualiserRecents();
        Message = $"Présentation enregistrée : {complet}";
        ActualiserCommandes();
        return complet;
    }

    public void Exporter()
    {
        if (Presentation is null)
            return;

        var dialogue = new OpenFolderDialog { Title = "Choisir le dossier d'export SVG" };
        if (dialogue.ShowDialog() == true)
            ExporterVers(dialogue.FolderName);
    }

    public IReadOnlyList<string> ExporterVers(string dossier)
    {
        if (Presentation is null)
            throw new InvalidOperationException("Aucune présentation n'est ouverte.");

        var fichiers = _export.ExporterEnSvg(Presentation, dossier);
        Message = $"{fichiers.Count} diapositive(s) exportée(s) en SVG dans {dossier}.";
        return fichiers;
    }

    public void PreparerImpression() => PreparerImpression(null);

    public IReadOnlyList<PageImpression> PreparerImpression(OptionsImpression? options)
    {
        if (Presentation is null)
            throw new InvalidOperationException("Aucune présentation n'est ouverte.");

        var pages = _impression.ConstruirePages(Presentation, options);
        ApercuImpression = pages;
        Message = $"Aperçu d'impression : {pages.Count} page(s).";
        return pages;
    }

    public IReadOnlyList<PageImpression> Imprimer(IImprimanteDiapositives imprimante, OptionsImpression? options = null)
    {
        if (Presentation is null)
            throw new InvalidOperationException("Aucune présentation n'est ouverte.");
        var pages = _impression.Imprimer(Presentation, imprimante, options);
        ApercuImpression = pages;
        Message = $"{pages.Count} page(s) envoyée(s) à l'impression.";
        return pages;
    }

    public void Fermer()
    {
        Presentation = null;
        Historique.Vider();
        Selection.Vider();
        ApercuImpression = Array.Empty<PageImpression>();
        Message = "Présentation fermée.";
    }

    public bool Annuler()
    {
        var annule = Historique.Annuler();
        Message = annule ? "Action annulée." : "Aucune action à annuler.";
        ActualiserCommandes();
        return annule;
    }

    public bool Retablir()
    {
        var retabli = Historique.Retablir();
        Message = retabli ? "Action rétablie." : "Aucune action à rétablir.";
        ActualiserCommandes();
        return retabli;
    }

    public int Copier()
    {
        PressePapiers.Copier(Selection.Elements);
        Message = $"{PressePapiers.Contenu.Count} élément(s) copié(s).";
        ActualiserCommandes();
        return PressePapiers.Contenu.Count;
    }

    public int Couper()
    {
        if (Presentation?.DiapositiveCourante is null)
            return 0;

        var nombre = PressePapiers.Couper(Selection.Elements, Presentation.DiapositiveCourante);
        Selection.Vider();
        if (nombre > 0)
            Presentation.NotifierModification();
        Message = $"{nombre} élément(s) coupé(s).";
        ActualiserCommandes();
        return nombre;
    }

    public IReadOnlyList<ElementDiapositive> Coller()
    {
        if (Presentation?.DiapositiveCourante is null)
            return Array.Empty<ElementDiapositive>();

        var colles = PressePapiers.Coller(Presentation.DiapositiveCourante);
        if (colles.Count > 0)
        {
            Selection.ToutSelectionner(colles);
            Presentation.NotifierModification();
        }
        Message = $"{colles.Count} élément(s) collé(s).";
        ActualiserCommandes();
        return colles;
    }

    public SauvegardeAutomatique? SauvegarderAutomatiquement()
    {
        if (Presentation is null)
            return null;
        var sauvegarde = _sauvegardeAutomatique.Sauvegarder(Presentation);
        Message = $"Sauvegarde automatique : {sauvegarde.Chemin}";
        return sauvegarde;
    }

    public bool RecupererDerniereSauvegarde()
    {
        var derniere = _sauvegardeAutomatique.ListerRecuperables().FirstOrDefault();
        if (derniere is null)
        {
            Message = "Aucune sauvegarde automatique disponible.";
            return false;
        }

        try
        {
            Presentation = _sauvegardeAutomatique.Recuperer(derniere);
            Historique.Vider();
            Selection.Vider();
            Message = $"Sauvegarde automatique récupérée ({derniere.Date:g}).";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or FormatPptxException)
        {
            Message = $"Récupération impossible : {ex.Message}";
            return false;
        }

        ActualiserCommandes();
        return true;
    }

    public void ActualiserRecents()
    {
        Recents.Clear();
        foreach (var chemin in _ouvrir.Recents)
            Recents.Add(chemin);
    }

    public void ActualiserCommandes()
    {
        NouvellePresentationCommande.Actualiser();
        OuvrirCommande.Actualiser();
        EnregistrerCommande.Actualiser();
        EnregistrerSousCommande.Actualiser();
        ExporterCommande.Actualiser();
        ImprimerCommande.Actualiser();
        FermerCommande.Actualiser();
        AnnulerCommande.Actualiser();
        RetablirCommande.Actualiser();
        CopierCommande.Actualiser();
        CouperCommande.Actualiser();
        CollerCommande.Actualiser();
        SauvegardeAutomatiqueCommande.Actualiser();
        RecupererSauvegardeCommande.Actualiser();
    }

    private void ProprieteModifiee([CallerMemberName] string? nom = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
