using BiosferaHub.Models;

namespace BiosferaHub.Services;

/// <summary>
/// Produces explainable, read-only observations. These are heuristics, not a benchmark or repair engine.
/// </summary>
public sealed class SystemDiagnosticService
{
    public IReadOnlyList<SystemFinding> Analyze(
        SystemSnapshot? snapshot,
        int enabledStartupCount,
        int browserProfileCount,
        bool startupSupported)
    {
        var findings = new List<SystemFinding>();

        if (snapshot?.CpuPercent is { } cpu)
        {
            var high = cpu >= 85;
            findings.Add(new SystemFinding(
                "Procesador",
                high ? "Muestra elevada" : "Lectura disponible",
                high
                    ? $"El uso fue {cpu:0}% en esta lectura. Espera unos segundos y comprueba Administrador de tareas antes de atribuirlo a una aplicación."
                    : $"Uso observado: {cpu:0}%. Es una muestra del momento, no una prueba de rendimiento.",
                "",
                null));
        }

        if (snapshot?.MemoryPercent is { } memory)
        {
            var high = memory >= 85;
            findings.Add(new SystemFinding(
                "Memoria",
                high ? "Muestra elevada" : "Lectura disponible",
                high
                    ? $"Uso observado: {memory:0}%. Biosfera no cerrará procesos; revisa cuáles necesitas antes de liberar memoria."
                    : $"Uso observado: {memory:0}%. La lectura se queda en este equipo.",
                "",
                null));
        }

        if (snapshot is { SystemDriveFreeBytes: { } free, SystemDriveTotalBytes: > 0 } disk)
        {
            var freePercent = 100d * free / disk.SystemDriveTotalBytes.Value;
            var status = freePercent < 10 ? "Espacio limitado" : freePercent < 20 ? "Conviene revisar" : "Espacio observado";
            var detail = freePercent < 10
                ? $"Queda {freePercent:0}% libre en {disk.SystemDriveLabel}. Abre la herramienta de Windows y revisa sus categorías antes de borrar."
                : freePercent < 20
                    ? $"Queda {freePercent:0}% libre en {disk.SystemDriveLabel}. Puedes revisar las recomendaciones del sistema; Biosfera no elimina archivos."
                    : $"Queda {freePercent:0}% libre en {disk.SystemDriveLabel}. No se han escaneado ni cambiado tus archivos.";
            findings.Add(new SystemFinding("Almacenamiento", status, detail, "Abrir almacenamiento", "storage"));
        }

        findings.Add(startupSupported
            ? new SystemFinding(
                "Aplicaciones de inicio",
                $"{enabledStartupCount} activa{(enabledStartupCount == 1 ? string.Empty : "s")}",
                "El recuento cubre solo las ubicaciones de la cuenta actual que revisa Biosfera. Que una aplicación esté activada no significa por sí mismo que sea innecesaria.",
                "Revisar inicio",
                "startup")
            : new SystemFinding(
                "Aplicaciones de inicio",
                "Solo disponible en Windows",
                "La vista de diagnóstico funciona localmente, pero Biosfera no administra el inicio de este sistema.",
                "",
                null));

        findings.Add(new SystemFinding(
            "Perfiles de navegador",
            $"{browserProfileCount} encontrado{(browserProfileCount == 1 ? string.Empty : "s")}",
            "Biosfera detecta perfiles locales de Chrome, Edge y Firefox. No cambia cachés, historial, contraseñas ni preferencias.",
            "Ver navegadores",
            "browsers"));

        return findings;
    }
}
