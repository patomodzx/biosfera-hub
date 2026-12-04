namespace BiosferaHub.Models;

public sealed record BrowserProfile(
    string Name,
    string Description,
    bool IsInstalled,
    bool IsRunning,
    string ProfilePath,
    bool HasProfile)
{
    public string Status => !IsInstalled ? "No detectado" : IsRunning ? "En ejecución" : "Instalado";
    public string ProfileStatus => HasProfile ? "Perfil local detectado" : "Sin perfil detectado";
    public string ActionLabel => HasProfile ? "Abrir carpeta del perfil" : "Carpeta no encontrada";
}
