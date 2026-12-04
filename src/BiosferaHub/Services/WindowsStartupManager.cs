using System.Globalization;
using System.Runtime.Versioning;
using System.Text.Json;
using Microsoft.Win32;
using BiosferaHub.Models;

namespace BiosferaHub.Services;

[SupportedOSPlatform("windows")]
public sealed class WindowsStartupManager : IStartupManager
{
    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly LocalAuditLog _audit;
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public WindowsStartupManager(LocalAuditLog audit) => _audit = audit;

    public string CapabilityMessage => "Solo cuenta actual · No requiere administrador · Cambios reversibles";

    public async Task<IReadOnlyList<StartupEntry>> ReadEntriesAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var backups = await LoadBackupsAsync(cancellationToken).ConfigureAwait(false);
            var items = ReadActiveEntries(backups);
            items.AddRange(backups.Select(item => new StartupEntry(
                item.Id,
                item.Name,
                item.Kind == "registry" ? item.ValueData ?? string.Empty : item.OriginalPath ?? string.Empty,
                item.Kind == "registry" ? "Registro · desactivado por Biosfera" : "Carpeta Inicio · desactivado por Biosfera",
                false,
                "Restaurar")));
            return items.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        }
        finally { _gate.Release(); }
    }

    public async Task ToggleAsync(string entryId, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var backups = await LoadBackupsAsync(cancellationToken).ConfigureAwait(false);
            var saved = backups.FirstOrDefault(item => item.Id == entryId);
            if (saved is not null)
            {
                await RestoreAsync(saved, backups, cancellationToken).ConfigureAwait(false);
                return;
            }

            if (entryId.StartsWith("run:", StringComparison.Ordinal))
                await DisableRegistryEntryAsync(entryId[4..], backups, cancellationToken).ConfigureAwait(false);
            else if (entryId.StartsWith("folder:", StringComparison.Ordinal))
                await DisableStartupFileAsync(entryId, backups, cancellationToken).ConfigureAwait(false);
            else
                throw new InvalidOperationException("La entrada de inicio seleccionada ya no existe. Actualiza la lista e inténtalo otra vez.");
        }
        finally { _gate.Release(); }
    }

    private static List<StartupEntry> ReadActiveEntries(List<StartupBackup> backups)
    {
        var items = new List<StartupEntry>();
        using (var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false))
        {
            if (runKey is not null)
            {
                foreach (var valueName in runKey.GetValueNames())
                {
                    var id = "run:" + valueName;
                    if (backups.Any(item => item.Id == id))
                        continue;
                    var value = runKey.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames)?.ToString() ?? string.Empty;
                    items.Add(new StartupEntry(id, valueName, value, "Registro · usuario actual", true, "Desactivar"));
                }
            }
        }

        var startupFolder = Environment.GetFolderPath(Environment.SpecialFolder.Startup);
        if (Directory.Exists(startupFolder))
        {
            foreach (var file in Directory.EnumerateFiles(startupFolder, "*", SearchOption.TopDirectoryOnly))
            {
                var fullPath = Path.GetFullPath(file);
                var id = FolderId(fullPath);
                if (backups.Any(item => item.Id == id))
                    continue;
                items.Add(new StartupEntry(id, Path.GetFileNameWithoutExtension(file), fullPath, "Carpeta Inicio · usuario actual", true, "Desactivar"));
            }
        }
        return items;
    }

    private async Task DisableRegistryEntryAsync(string valueName, List<StartupBackup> backups, CancellationToken cancellationToken)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
            ?? throw new InvalidOperationException("Windows no permitió abrir la clave de inicio de la cuenta actual.");
        var rawValue = key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        if (rawValue is null)
            throw new InvalidOperationException("La entrada ya no existe. Actualiza la lista antes de continuar.");
        if (backups.Any(item => item.Id == "run:" + valueName))
            throw new InvalidOperationException("Ya existe una copia de seguridad para esta entrada; actualiza la lista antes de continuar.");

        var kind = key.GetValueKind(valueName);
        var backup = new StartupBackup("run:" + valueName, valueName, "registry", EncodeRegistryValue(rawValue, kind), (int)kind, null, null);
        backups.Add(backup);
        await SaveBackupsAsync(backups, cancellationToken).ConfigureAwait(false);
        try
        {
            key.DeleteValue(valueName, throwOnMissingValue: true);
        }
        catch
        {
            // Si la eliminación no ocurrió, intenta retirar el registro de respaldo. Si no se puede,
            // conservarlo es más seguro: al restaurar se detectará la entrada y no se sobrescribirá.
            if (key.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is not null)
                await TryRemoveBackupAsync(backup, backups, cancellationToken).ConfigureAwait(false);
            throw;
        }
        await TryAuditAsync("disable", valueName, "HKCU Run").ConfigureAwait(false);
    }

    private async Task DisableStartupFileAsync(string entryId, List<StartupBackup> backups, CancellationToken cancellationToken)
    {
        var startupFolder = Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.Startup));
        var entries = ReadActiveEntries(backups);
        var entry = entries.FirstOrDefault(item => item.Id == entryId && item.IsEnabled)
            ?? throw new InvalidOperationException("El acceso directo ya no está en la carpeta Inicio. Actualiza la lista.");
        var sourcePath = Path.GetFullPath(entry.Details);
        var expectedParent = Path.TrimEndingDirectorySeparator(startupFolder) + Path.DirectorySeparatorChar;
        if (!sourcePath.StartsWith(expectedParent, StringComparison.OrdinalIgnoreCase) || !File.Exists(sourcePath))
            throw new InvalidOperationException("Por seguridad, Biosfera solo puede mover archivos ubicados directamente en la carpeta Inicio de esta cuenta.");
        if (backups.Any(item => item.Id == entryId))
            throw new InvalidOperationException("Ya existe una copia de seguridad para esta entrada; actualiza la lista antes de continuar.");

        var backupDirectory = Path.Combine(AppStoragePaths.Root, "StartupBackup");
        Directory.CreateDirectory(backupDirectory);
        var backupPath = Path.Combine(backupDirectory, Guid.NewGuid().ToString("N") + Path.GetExtension(sourcePath));
        var backup = new StartupBackup(entryId, Path.GetFileNameWithoutExtension(sourcePath), "folder", null, null, sourcePath, backupPath);
        backups.Add(backup);
        await SaveBackupsAsync(backups, cancellationToken).ConfigureAwait(false);
        try
        {
            File.Move(sourcePath, backupPath);
        }
        catch
        {
            if (File.Exists(sourcePath))
                await TryRemoveBackupAsync(backup, backups, cancellationToken).ConfigureAwait(false);
            throw;
        }
        await TryAuditAsync("disable", backup.Name, "carpeta Inicio del usuario").ConfigureAwait(false);
    }

    private async Task RestoreAsync(StartupBackup backup, List<StartupBackup> backups, CancellationToken cancellationToken)
    {
        if (backup.Kind == "registry")
        {
            using var key = Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true)
                ?? throw new InvalidOperationException("Windows no permitió restaurar la entrada de inicio.");
            var currentValue = key.GetValue(backup.Name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            var currentKind = currentValue is null ? (RegistryValueKind?)null : key.GetValueKind(backup.Name);
            var savedKind = GetSavedRegistryKind(backup);
            var savedValue = DecodeRegistryValue(backup.ValueData ?? string.Empty, savedKind);
            if (currentValue is not null && (currentKind != savedKind || !RegistryValuesEqual(currentValue, savedValue, savedKind)))
                throw new InvalidOperationException("Ya existe otra entrada con ese nombre. Biosfera no la sobrescribió.");
            if (currentValue is null)
                key.SetValue(backup.Name, savedValue, savedKind);
        }
        else if (backup.Kind == "folder")
        {
            var startupFolder = Path.GetFullPath(Environment.GetFolderPath(Environment.SpecialFolder.Startup));
            var backupDirectory = Path.GetFullPath(Path.Combine(AppStoragePaths.Root, "StartupBackup"));
            if (string.IsNullOrWhiteSpace(backup.OriginalPath) || string.IsNullOrWhiteSpace(backup.BackupPath))
                throw new InvalidDataException("La copia no contiene rutas válidas; no se realizó ningún cambio.");
            var originalPath = Path.GetFullPath(backup.OriginalPath);
            var backupPath = Path.GetFullPath(backup.BackupPath);
            var startupPrefix = Path.TrimEndingDirectorySeparator(startupFolder) + Path.DirectorySeparatorChar;
            var backupPrefix = Path.TrimEndingDirectorySeparator(backupDirectory) + Path.DirectorySeparatorChar;
            if (!originalPath.StartsWith(startupPrefix, StringComparison.OrdinalIgnoreCase) ||
                !backupPath.StartsWith(backupPrefix, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Las rutas guardadas están fuera de las carpetas permitidas. Biosfera no movió archivos.");
            if (!File.Exists(backupPath))
                throw new FileNotFoundException("No se encontró la copia de seguridad del elemento de inicio.", backupPath);
            if (File.Exists(originalPath))
                throw new IOException("Ya hay un archivo con ese nombre en la carpeta Inicio. Biosfera no lo sobrescribió.");
            Directory.CreateDirectory(Path.GetDirectoryName(originalPath)!);
            File.Move(backupPath, originalPath);
        }
        else
        {
            throw new InvalidDataException("El tipo de copia de seguridad no es válido; no se realizó ningún cambio.");
        }

        backups.RemoveAll(item => item.Id == backup.Id);
        await SaveBackupsAsync(backups, cancellationToken).ConfigureAwait(false);
        await TryAuditAsync("restore", backup.Name, backup.Kind == "registry" ? "HKCU Run" : "carpeta Inicio del usuario").ConfigureAwait(false);
    }

    private async Task TryRemoveBackupAsync(StartupBackup backup, List<StartupBackup> backups, CancellationToken cancellationToken)
    {
        backups.RemoveAll(item => item.Id == backup.Id);
        try
        {
            await SaveBackupsAsync(backups, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            // Conserva el archivo de copia anterior si no se pudo actualizar el índice.
        }
    }

    private async Task TryAuditAsync(string action, string name, string scope)
    {
        try { await _audit.WriteAsync(action, name, scope, "success").ConfigureAwait(false); }
        catch { /* La bitácora es auxiliar; nunca debe perder ni revertir una copia de seguridad. */ }
    }

    private static string EncodeRegistryValue(object value, RegistryValueKind kind) => kind switch
    {
        RegistryValueKind.Binary when value is byte[] bytes => Convert.ToBase64String(bytes),
        RegistryValueKind.DWord => Convert.ToInt32(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
        RegistryValueKind.QWord => Convert.ToInt64(value, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture),
        RegistryValueKind.MultiString when value is string[] strings => JsonSerializer.Serialize(strings),
        RegistryValueKind.String or RegistryValueKind.ExpandString => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty,
        _ => throw new InvalidDataException($"Biosfera no puede respaldar de forma segura el tipo de Registro {kind}.")
    };

    private static object DecodeRegistryValue(string data, RegistryValueKind kind) => kind switch
    {
        RegistryValueKind.Binary => Convert.FromBase64String(data),
        RegistryValueKind.DWord => int.Parse(data, NumberStyles.Integer, CultureInfo.InvariantCulture),
        RegistryValueKind.QWord => long.Parse(data, NumberStyles.Integer, CultureInfo.InvariantCulture),
        RegistryValueKind.MultiString => JsonSerializer.Deserialize<string[]>(data) ?? [],
        RegistryValueKind.String or RegistryValueKind.ExpandString => data,
        _ => throw new InvalidDataException($"El tipo de Registro guardado ({kind}) no se admite.")
    };

    private static RegistryValueKind GetSavedRegistryKind(StartupBackup backup)
    {
        if (backup.RegistryKind is not { } raw || !Enum.IsDefined(typeof(RegistryValueKind), raw))
            throw new InvalidDataException("La copia no contiene un tipo de Registro válido.");
        var kind = (RegistryValueKind)raw;
        if (kind is not (RegistryValueKind.String or RegistryValueKind.ExpandString or RegistryValueKind.Binary or RegistryValueKind.DWord or RegistryValueKind.QWord or RegistryValueKind.MultiString))
            throw new InvalidDataException("El tipo de Registro de la copia no se admite.");
        return kind;
    }

    private static bool RegistryValuesEqual(object current, object saved, RegistryValueKind kind) => kind switch
    {
        RegistryValueKind.Binary => current is byte[] left && saved is byte[] right && left.AsSpan().SequenceEqual(right),
        RegistryValueKind.MultiString => current is string[] left && saved is string[] right && left.SequenceEqual(right, StringComparer.Ordinal),
        _ => Equals(current, saved)
    };

    private static string FolderId(string fullPath) => "folder:" + fullPath.ToUpperInvariant();

    private static async Task<List<StartupBackup>> LoadBackupsAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(AppStoragePaths.StartupBackupFile))
            return new List<StartupBackup>();
        await using var stream = File.OpenRead(AppStoragePaths.StartupBackupFile);
        return await JsonSerializer.DeserializeAsync<List<StartupBackup>>(stream, JsonOptions, cancellationToken).ConfigureAwait(false) ?? new List<StartupBackup>();
    }

    private static async Task SaveBackupsAsync(List<StartupBackup> backups, CancellationToken cancellationToken)
    {
        AppStoragePaths.EnsureCreated();
        var target = AppStoragePaths.StartupBackupFile;
        var temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, useAsync: true))
                await JsonSerializer.SerializeAsync(stream, backups, JsonOptions, cancellationToken).ConfigureAwait(false);
            File.Move(temporary, target, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    private sealed record StartupBackup(string Id, string Name, string Kind, string? ValueData, int? RegistryKind, string? OriginalPath, string? BackupPath);
}
