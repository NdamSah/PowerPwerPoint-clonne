using System.Windows.Controls;

namespace PowerPointClone.NoyauFichier.RubanFichier;

public partial class RubanFichier : UserControl
{
    public RubanFichier() : this(new FichierViewModel()) { }

    public RubanFichier(FichierViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }

    public FichierViewModel ViewModel => (FichierViewModel)DataContext;
}
