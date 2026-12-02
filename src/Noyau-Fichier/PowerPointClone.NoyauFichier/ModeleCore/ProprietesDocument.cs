namespace PowerPointClone.NoyauFichier.ModeleCore;

public sealed class ProprietesDocument
{
    public string Auteur { get; set; } = Environment.UserName;
    public string Sujet { get; set; } = string.Empty;
    public string MotsCles { get; set; } = string.Empty;
    public string Entreprise { get; set; } = string.Empty;
    public DateTime CreeLe { get; set; } = DateTime.Now;
    public DateTime ModifieLe { get; set; } = DateTime.Now;

    public ProprietesDocument Cloner() => (ProprietesDocument)MemberwiseClone();
}
