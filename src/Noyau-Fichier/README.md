# Noyau + onglet Fichier (Moustapha)

Branche : `moustapha-noyau-fichier`

## Projets

- `PowerPointClone.NoyauFichier` : bibliothèque `.NET 8` / WPF (MVVM) qui contient le modèle de présentation, l'historique, la sélection, le presse-papiers, l'import/export `.pptx`, l'export, l'impression, la sauvegarde automatique et le ruban Fichier.
- `PowerPointClone.NoyauFichier.Tests` : tests `xUnit` du noyau et de l'onglet Fichier.

## Compiler et tester

```bash
dotnet build src/Noyau-Fichier/PowerPointClone.NoyauFichier/PowerPointClone.NoyauFichier.csproj
dotnet test src/Noyau-Fichier/PowerPointClone.NoyauFichier.Tests/PowerPointClone.NoyauFichier.Tests.csproj
```

## Contenu par dossier

| Dossier | Rôle |
| --- | --- |
| `ModeleCore` | `Presentation`, `Diapositive`, éléments (texte, forme, tableau, image), format, propriétés. |
| `UndoRedo` | `ICommandeAnnulable`, `ActionAnnulable`, `GestionnaireAnnulation` (annuler/rétablir, capacité). |
| `Selection` | `ServiceSelection` (sélection simple, multiple, bascule, tout sélectionner). |
| `PressePapiers` | `ServicePressePapiers` (copier, couper, coller avec décalage et nouveaux identifiants). |
| `ImportExportPptx` | `EcrivainPptx` / `LecteurPptx` : écriture et relecture `.pptx` (OPC + Open XML) sans dépendance externe. |
| `FichierAccueilNouveau` | Modèles de présentation et création d'une nouvelle présentation. |
| `FichierOuvrir` | Ouverture d'un `.pptx`, liste des récents, erreurs explicites. |
| `FichierEnregistrer` | Enregistrer / Enregistrer sous, extension `.pptx` normalisée. |
| `FichierExporter` | Export SVG (une diapositive par fichier) et plan texte. |
| `FichierImprimer` | Plages (`1-3,5`), diapositives par page, aperçu (`PageImpression`) et interface `IImprimanteDiapositives`. |
| `FichierInfosCompte` | Compte local, informations du document, propriétés (titre, auteur, sujet, mots-clés). |
| `AutosaveRecuperation` | Sauvegarde automatique horodatée, liste des sauvegardes récupérables, récupération, nettoyage. |
| `RubanFichier` | `FichierViewModel` (commandes), `RubanFichier.xaml` et raccourcis clavier `Ctrl+N/O/S/P/W/Z/Y/C/X/V`. |

## Limites connues

- Les notes du présentateur ne sont pas encore écrites dans le `.pptx` (elles restent dans le modèle).
- Un texte porté par une forme PowerPoint importée est rattaché à la forme et non relu comme zone de texte.
- L'impression construit l'aperçu (pages, plages, nombre par page) ; le rendu papier est branché par la coque WPF via `IImprimanteDiapositives`.
