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
    private const double IntroDurationSeconds = 1.65;

    private ScaleTransform PlanetScale => (ScaleTransform)this.FindControl<Ellipse>("PlanetCore")!.RenderTransform!;
    private RotateTransform OrbitRotation => (RotateTransform)this.FindControl<Ellipse>("OuterOrbit")!.RenderTransform!;
    private RotateTransform InnerOrbitRotation => (RotateTransform)this.FindControl<Ellipse>("InnerOrbit")!.RenderTransform!;
    private TranslateTransform DotTranslation => (TranslateTransform)this.FindControl<Ellipse>("OrbitDot")!.RenderTransform!;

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
        var progress = Math.Clamp(_introClock.Elapsed.TotalSeconds / IntroDurationSeconds, 0d, 1d);
        var eased = 1d - Math.Pow(1d - Math.Min(progress * 1.2d, 1d), 3d);
        PlanetScale.ScaleX = 0.82 + 0.18 * eased;
        PlanetScale.ScaleY = 0.82 + 0.18 * eased;
        OrbitRotation.Angle = -22 + 190 * progress;
        InnerOrbitRotation.Angle = 24 - 130 * progress;
        DotTranslation.X = Math.Cos(progress * Math.PI * 2) * 122;
        DotTranslation.Y = Math.Sin(progress * Math.PI * 2) * 51;
        if (progress > 0.76)
            SplashOverlay.Opacity = Math.Clamp((1d - progress) / 0.24d, 0d, 1d);
        if (progress >= 1d)
            DismissIntro();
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
            (DashboardButton, "dashboard"), (StartupButton, "startup"), (BrowsersButton, "browsers"),
            (StorageButton, "storage"), (AiButton, "ai")
        })
        {
            button.Classes.Remove("selected");
            if (page == key)
                button.Classes.Add("selected");
        }
    }

    private void OnDashboardClick(object? sender, RoutedEventArgs e) => Navigate("dashboard");
    private void OnStartupClick(object? sender, RoutedEventArgs e) => Navigate("startup");
    private void OnBrowsersClick(object? sender, RoutedEventArgs e) => Navigate("browsers");
    private void OnStorageClick(object? sender, RoutedEventArgs e) => Navigate("storage");
    private void OnAiClick(object? sender, RoutedEventArgs e) => Navigate("ai");
    private void OnSkipIntroClick(object? sender, RoutedEventArgs e) => DismissIntro();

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
