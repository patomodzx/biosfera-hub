using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using BiosferaHub.Models;
using BiosferaHub.Services;

namespace BiosferaHub.ViewModels;

public sealed class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly SystemMonitorService _monitor = new();
    private readonly BrowserInventoryService _browserInventory = new();
    private readonly SystemDiagnosticService _diagnosticService = new();
    private readonly IStartupManager _startupManager;
    private string _currentPage = "dashboard";
    private string _noticeText = "Todo se analiza localmente en este dispositivo.";
    private bool _noticeIsError;
    private SystemSnapshot? _snapshot;
    private bool _isBusy;
    private string? _pendingStartupId;
    private string _pendingStartupName = string.Empty;
    private string _pendingStartupPrompt = string.Empty;
    private string _diagnosticsUpdatedText = "Aún no se ha ejecutado el diagnóstico.";

    public MainWindowViewModel()
    {
        _startupManager = StartupManagerFactory.Create(new LocalAuditLog());
        SystemTitle = Environment.MachineName;
        SystemSubtitle = $"{RuntimeInformation.OSDescription} · {Environment.ProcessorCount} procesadores lógicos";
        StartupCapabilityMessage = _startupManager.CapabilityMessage;
        RefreshBrowsers();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<StartupEntry> StartupEntries { get; } = new();
    public ObservableCollection<BrowserProfile> BrowserProfiles { get; } = new();
    public ObservableCollection<SystemFinding> DiagnosticFindings { get; } = new();

    public string SystemTitle { get; }
    public string SystemSubtitle { get; }
    public string StartupCapabilityMessage { get; }

    public string CurrentPage
    {
        get => _currentPage;
        private set
        {
            if (Set(ref _currentPage, value))
            {
                OnPropertyChanged(nameof(IsDashboardVisible));
                OnPropertyChanged(nameof(IsStartupVisible));
                OnPropertyChanged(nameof(IsBrowsersVisible));
                OnPropertyChanged(nameof(IsAiVisible));
                OnPropertyChanged(nameof(IsStorageVisible));
                OnPropertyChanged(nameof(IsDiagnosticsVisible));
            }
        }
    }

    public bool IsDashboardVisible => CurrentPage == "dashboard";
    public bool IsStartupVisible => CurrentPage == "startup";
    public bool IsBrowsersVisible => CurrentPage == "browsers";
    public bool IsAiVisible => CurrentPage == "ai";
    public bool IsStorageVisible => CurrentPage == "storage";
    public bool IsDiagnosticsVisible => CurrentPage == "diagnostics";
    public string DiagnosticsUpdatedText
    {
        get => _diagnosticsUpdatedText;
        private set => Set(ref _diagnosticsUpdatedText, value);
    }

    public string NoticeText
    {
        get => _noticeText;
        private set => Set(ref _noticeText, value);
    }

    public bool NoticeIsError
    {
        get => _noticeIsError;
        private set => Set(ref _noticeIsError, value);
    }

    public string CpuValue => _snapshot?.CpuPercent is { } cpu ? $"{cpu:0}%" : "—";
    public double CpuProgress => _snapshot?.CpuPercent ?? 0;
    public string MemoryValue => _snapshot?.MemoryPercent is { } memory ? $"{memory:0}%" : "—";
    public double MemoryProgress => _snapshot?.MemoryPercent ?? 0;
    public string MemoryDetail => _snapshot?.MemoryTotalBytes is { } total && _snapshot.MemoryUsedBytes is { } used
        ? $"{FormatBytes(used)} de {FormatBytes(total)}"
        : "Esperando lectura del sistema";
    public string DiskValue => _snapshot?.SystemDriveFreeBytes is { } free ? FormatBytes(free) : "—";
    public string DiskDetail => _snapshot?.SystemDriveTotalBytes is { } total && _snapshot.SystemDriveFreeBytes is { } free
        ? $"Libres en {_snapshot.SystemDriveLabel} · {FormatBytes(total)} en total"
        : "No se encontró una unidad disponible";
    public string ProcessorDetail => _snapshot is null ? "Leyendo procesador…" : $"{_snapshot.LogicalProcessors} procesadores lógicos";
    public string OperatingSystemDetail => _snapshot?.OperatingSystem ?? SystemSubtitle;
    public string StartupCount => StartupEntries.Count(item => item.IsEnabled).ToString();
    public bool IsStartupEmpty => StartupEntries.Count == 0;
    public bool IsBusy
    {
        get => _isBusy;
        private set => Set(ref _isBusy, value);
    }

    public bool HasPendingStartupAction => _pendingStartupId is not null;
    public string PendingStartupName => _pendingStartupName;
    public string PendingStartupPrompt => _pendingStartupPrompt;

    public void Navigate(string page)
    {
        if (page is "dashboard" or "startup" or "browsers" or "ai" or "storage" or "diagnostics")
            CurrentPage = page;
        if (page == "startup")
            _ = RefreshStartupAsync();
        if (page == "diagnostics")
            _ = RefreshDiagnosticsAsync();
    }

    public async Task InitializeAsync()
    {
        await RefreshSystemAsync();
        await RefreshStartupAsync();
    }

    public async Task RefreshSystemAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _snapshot = await _monitor.ReadSnapshotAsync(cancellationToken);
            OnPropertyChanged(nameof(CpuValue));
            OnPropertyChanged(nameof(CpuProgress));
            OnPropertyChanged(nameof(MemoryValue));
            OnPropertyChanged(nameof(MemoryProgress));
            OnPropertyChanged(nameof(MemoryDetail));
            OnPropertyChanged(nameof(DiskValue));
            OnPropertyChanged(nameof(DiskDetail));
            OnPropertyChanged(nameof(ProcessorDetail));
            OnPropertyChanged(nameof(OperatingSystemDetail));
        }
        catch (Exception ex)
        {
            SetNotice($"No se pudieron leer algunas métricas: {ex.Message}", true);
        }
    }

    public async Task RefreshStartupAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            IsBusy = true;
            var entries = await _startupManager.ReadEntriesAsync(cancellationToken);
            StartupEntries.Clear();
            foreach (var entry in entries)
                StartupEntries.Add(entry);
            OnPropertyChanged(nameof(StartupCount));
            OnPropertyChanged(nameof(IsStartupEmpty));
            SetNotice(entries.Count == 0 ? StartupCapabilityMessage : $"Se encontraron {entries.Count} elementos de inicio en el usuario actual.");
        }
        catch (Exception ex)
        {
            SetNotice($"No se pudo leer el inicio de Windows: {ex.Message}", true);
        }
        finally { IsBusy = false; }
    }

    public void RefreshBrowsers()
    {
        BrowserProfiles.Clear();
        foreach (var profile in _browserInventory.ReadProfiles())
            BrowserProfiles.Add(profile);
    }

    public async Task RefreshDiagnosticsAsync(CancellationToken cancellationToken = default)
    {
        await RefreshSystemAsync(cancellationToken);
        await RefreshStartupAsync(cancellationToken);
        RefreshBrowsers();

        var findings = _diagnosticService.Analyze(
            _snapshot,
            StartupEntries.Count(item => item.IsEnabled),
            BrowserProfiles.Count(item => item.HasProfile),
            OperatingSystem.IsWindows());
        DiagnosticFindings.Clear();
        foreach (var finding in findings)
            DiagnosticFindings.Add(finding);
        DiagnosticsUpdatedText = $"Actualizado {DateTimeOffset.Now:HH:mm:ss} · reglas locales orientativas · sin cambios automáticos";
        SetNotice("Diagnóstico local actualizado. No se modificó el sistema.");
    }

    public void RequestStartupToggle(string? entryId)
    {
        if (string.IsNullOrWhiteSpace(entryId))
            return;
        var entry = StartupEntries.FirstOrDefault(item => item.Id == entryId);
        if (entry is null)
        {
            SetNotice("Ese elemento ya no está en la lista. Actualízala antes de continuar.", true);
            return;
        }

        _pendingStartupId = entry.Id;
        _pendingStartupName = entry.Name;
        _pendingStartupPrompt = entry.IsEnabled
            ? $"Se desactivará «{entry.Name}» solo para esta cuenta de Windows. Biosfera conservará los datos necesarios para restaurarlo."
            : $"Se restaurará «{entry.Name}» en el inicio de esta cuenta de Windows.";
        OnPropertyChanged(nameof(HasPendingStartupAction));
        OnPropertyChanged(nameof(PendingStartupName));
        OnPropertyChanged(nameof(PendingStartupPrompt));
    }

    public void CancelPendingStartupAction()
    {
        _pendingStartupId = null;
        OnPropertyChanged(nameof(HasPendingStartupAction));
        SetNotice("No se realizó ningún cambio.");
    }

    public async Task ApplyPendingStartupActionAsync(CancellationToken cancellationToken = default)
    {
        if (_pendingStartupId is null)
            return;
        var id = _pendingStartupId;
        var name = _pendingStartupName;
        _pendingStartupId = null;
        OnPropertyChanged(nameof(HasPendingStartupAction));
        try
        {
            IsBusy = true;
            await _startupManager.ToggleAsync(id, cancellationToken);
            await RefreshStartupAsync(cancellationToken);
            SetNotice($"Cambio aplicado a «{name}». Puedes restaurarlo desde esta lista.");
        }
        catch (Exception ex)
        {
            SetNotice($"No se aplicó el cambio: {ex.Message}", true);
            await RefreshStartupAsync(cancellationToken);
        }
        finally { IsBusy = false; }
    }

    public void OpenStorageSettings()
    {
        if (!OperatingSystem.IsWindows())
        {
            SetNotice("La Configuración de almacenamiento de Windows no está disponible en este sistema.", true);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:storagesense") { UseShellExecute = true });
            SetNotice("Se abrió la configuración de almacenamiento de Windows.");
        }
        catch (Exception ex) { SetNotice($"No se pudo abrir Configuración: {ex.Message}", true); }
    }

    public void OpenBrowserProfile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            SetNotice("La carpeta de perfil no está disponible en este equipo.", true);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            SetNotice("Se abrió la carpeta local del perfil. Biosfera no modificó su contenido.");
        }
        catch (Exception ex) { SetNotice($"No se pudo abrir la carpeta: {ex.Message}", true); }
    }

    public void SetNotice(string text, bool isError = false)
    {
        NoticeText = text;
        NoticeIsError = isError;
    }

    private static string FormatBytes(ulong bytes)
    {
        string[] units = ["B", "KB", "MB", "GB", "TB"];
        double value = bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }
        return $"{value:0.0} {units[unit]}";
    }

    private bool Set<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
