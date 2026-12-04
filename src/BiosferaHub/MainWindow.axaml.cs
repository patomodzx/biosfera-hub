using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using BiosferaHub.ViewModels;
using System.Diagnostics;

namespace BiosferaHub;

public sealed partial class MainWindow : Window
{
    private readonly DispatcherTimer _metricsTimer = new() { Interval = TimeSpan.FromSeconds(3) };
    private readonly DispatcherTimer _introTimer = new() { Interval = TimeSpan.FromMilliseconds(16) };
    private readonly Stopwatch _introClock = new();
    private const double IntroDurationSeconds = 4.4;

    public MainWindow()
    {
        InitializeComponent();
        _metricsTimer.Tick += OnMetricsTick;
        _introTimer.Tick += OnIntroTick;
    }

    private MainWindowViewModel ViewModel => (MainWindowViewModel)DataContext!;

    private async void OnWindowOpened(object? sender, EventArgs e)
    {
        SetSelectedNavigation("dashboard");
        await ViewModel.InitializeAsync();
        _metricsTimer.Start();
        _introClock.Restart();
        _introTimer.Start();
    }

    private void OnWindowClosed(object? sender, EventArgs e)
    {
        _metricsTimer.Stop();
        _introTimer.Stop();
    }

    private async void OnMetricsTick(object? sender, EventArgs e)
        => await ViewModel.RefreshSystemAsync();

    private void OnIntroTick(object? sender, EventArgs e)
    {
        var elapsed = _introClock.Elapsed.TotalSeconds;
        var progress = Clamp01(elapsed / IntroDurationSeconds);

        AnimateSeed(SeedOne, elapsed, 0.12, 100, 238, 180, 164);
        AnimateSeed(SeedTwo, elapsed, 0.48, 180, 246, 180, 128);
        AnimateSeed(SeedThree, elapsed, 0.84, 260, 238, 180, 92);

        var coreProgress = Smooth((elapsed - 0.52) / 1.45);
        var coreScale = 0.06 + 0.94 * coreProgress + 0.05 * Math.Sin(Math.PI * coreProgress) * (1 - coreProgress);
        BiosphereCore.Opacity = Clamp01((elapsed - 0.52) / 0.55);
        if (BiosphereCore.RenderTransform is ScaleTransform coreTransform)
        {
            coreTransform.ScaleX = coreScale;
            coreTransform.ScaleY = coreScale;
        }
        BiosphereLand.Opacity = Smooth((elapsed - 1.25) / 0.5);

        var orbitProgress = Smooth((elapsed - 1.55) / 0.42);
        OuterOrbit.Opacity = orbitProgress;
        InnerOrbit.Opacity = orbitProgress * 0.9;
        if (OuterOrbit.RenderTransform is RotateTransform outerRotation)
            outerRotation.Angle = -22 + 60 * Math.Max(0, elapsed - 1.5);
        if (InnerOrbit.RenderTransform is RotateTransform innerRotation)
            innerRotation.Angle = 22 - 92 * Math.Max(0, elapsed - 1.5);

        AnimateOrbitTile(CpuOrbitTile, elapsed, 2.12, 0.05);
        AnimateOrbitTile(BrowserOrbitTile, elapsed, 2.34, 2.15);
        AnimateOrbitTile(StartupOrbitTile, elapsed, 2.56, 4.25);

        if (elapsed >= 2.1)
        {
            var angle = (elapsed - 2.1) * 1.05;
            Canvas.SetLeft(OrbitDot, 180 + Math.Cos(angle) * 150 - 4.5);
            Canvas.SetTop(OrbitDot, 138 + Math.Sin(angle) * 56 - 4.5);
            OrbitDot.Opacity = Smooth((elapsed - 2.1) / 0.28);
        }

        IntroTitle.Opacity = Smooth((elapsed - 2.42) / 0.52);
        IntroSubtitle.Opacity = Smooth((elapsed - 2.78) / 0.5);

        if (progress > 0.88)
            SplashOverlay.Opacity = Clamp01((1 - progress) / 0.12);
        if (progress >= 1)
            DismissIntro();
    }

    private static void AnimateSeed(Ellipse seed, double elapsed, double start, double fromX, double fromY, double targetX, double targetY)
    {
        var hop = Clamp01((elapsed - start) / 0.94);
        var eased = 1 - Math.Pow(1 - hop, 3);
        var merge = Smooth((elapsed - 1.72) / 0.38);
        var size = 36 * (1 - 0.48 * merge);
        var bounce = Math.Abs(Math.Sin(hop * Math.PI * 3.1)) * (1 - hop) * 22;
        var x = fromX + (targetX - fromX) * eased;
        var y = fromY + (targetY - fromY) * eased - bounce;

        seed.Width = size;
        seed.Height = size;
        seed.Opacity = Clamp01(hop * 5) * (1 - merge);
        Canvas.SetLeft(seed, x - size / 2);
        Canvas.SetTop(seed, y - size / 2);
    }

    private static void AnimateOrbitTile(Border tile, double elapsed, double start, double phase)
    {
        var reveal = Smooth((elapsed - start) / 0.38);
        var angle = phase + Math.Max(0, elapsed - start) * 0.62;
        var x = 180 + Math.Cos(angle) * 150;
        var y = 138 + Math.Sin(angle) * 67;
        tile.Opacity = reveal;
        Canvas.SetLeft(tile, x - 24);
        Canvas.SetTop(tile, y - 24 + (1 - reveal) * 16);
    }

    private static double Clamp01(double value) => Math.Clamp(value, 0, 1);
    private static double Smooth(double value)
    {
        var t = Clamp01(value);
        return t * t * (3 - 2 * t);
    }

    private void DismissIntro()
    {
        _introTimer.Stop();
        SplashOverlay.IsVisible = false;
        SplashOverlay.Opacity = 1;
    }

    private void Navigate(string page)
    {
        ViewModel.Navigate(page);
        SetSelectedNavigation(page);
    }

    private void SetSelectedNavigation(string page)
    {
        foreach (var (button, key) in new[]
        {
            (DashboardButton, "dashboard"), (DiagnosticsButton, "diagnostics"), (StartupButton, "startup"),
            (BrowsersButton, "browsers"), (StorageButton, "storage"), (AiButton, "ai")
        })
        {
            button.Classes.Remove("selected");
            if (page == key)
                button.Classes.Add("selected");
        }
    }

    private void OnDashboardClick(object? sender, RoutedEventArgs e) => Navigate("dashboard");
    private void OnDiagnosticsClick(object? sender, RoutedEventArgs e) => Navigate("diagnostics");
    private void OnStartupClick(object? sender, RoutedEventArgs e) => Navigate("startup");
    private void OnBrowsersClick(object? sender, RoutedEventArgs e) => Navigate("browsers");
    private void OnStorageClick(object? sender, RoutedEventArgs e) => Navigate("storage");
    private void OnAiClick(object? sender, RoutedEventArgs e) => Navigate("ai");
    private void OnSkipIntroClick(object? sender, RoutedEventArgs e) => DismissIntro();

    private async void OnRefreshDiagnosticsClick(object? sender, RoutedEventArgs e)
        => await ViewModel.RefreshDiagnosticsAsync();

    private void OnDiagnosticActionClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string page })
            Navigate(page);
    }

    private async void OnRefreshStartupClick(object? sender, RoutedEventArgs e)
        => await ViewModel.RefreshStartupAsync();

    private void OnRefreshBrowsersClick(object? sender, RoutedEventArgs e)
    {
        ViewModel.RefreshBrowsers();
        ViewModel.SetNotice("Inventario de navegadores actualizado. No se modificó ningún perfil.");
    }

    private void OnRequestStartupToggleClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string entryId })
            ViewModel.RequestStartupToggle(entryId);
    }

    private async void OnConfirmStartupClick(object? sender, RoutedEventArgs e)
        => await ViewModel.ApplyPendingStartupActionAsync();

    private void OnCancelStartupClick(object? sender, RoutedEventArgs e)
        => ViewModel.CancelPendingStartupAction();

    private void OnOpenStorageClick(object? sender, RoutedEventArgs e)
        => ViewModel.OpenStorageSettings();

    private void OnOpenBrowserProfileClick(object? sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: string profilePath })
            ViewModel.OpenBrowserProfile(profilePath);
    }
}
