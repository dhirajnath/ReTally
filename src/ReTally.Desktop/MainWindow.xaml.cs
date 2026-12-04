using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ReTally.Desktop.ViewModels;

namespace ReTally.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private bool _initialized;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        Loaded += OnLoaded;
        StateChanged += (_, _) => UpdateMaximizeGlyphs();
        UpdateMaximizeGlyphs();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_initialized)
        {
            return;
        }

        _initialized = true;
        await _viewModel.InitializeAsync();
    }

    private void OnDragAreaMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            e.Handled = true;
            return;
        }

        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }

        if (WindowState == WindowState.Maximized)
        {
            var position = e.GetPosition(this);
            var ratio = ActualWidth > 0 ? position.X / ActualWidth : 0.5;
            var screen = ToDeviceIndependent(PointToScreen(position));

            WindowState = WindowState.Normal;
            Left = screen.X - (Width * ratio);
            Top = Math.Max(0, screen.Y - 30);
        }

        try
        {
            DragMove();
        }
        catch (InvalidOperationException)
        {
            // The mouse button was released before the drag started.
        }
    }

    private Point ToDeviceIndependent(Point point)
    {
        var source = PresentationSource.FromVisual(this);
        return source?.CompositionTarget is { } target
            ? target.TransformFromDevice.Transform(point)
            : point;
    }

    private void OnMinimizeClick(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void OnMaximizeClick(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    private void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;

    private void UpdateMaximizeGlyphs()
    {
        var isMaximized = WindowState == WindowState.Maximized;
        var glyph = isMaximized ? "\uE923" : "\uE922";
        var tip = isMaximized ? "Restore" : "Maximize";

        foreach (var button in new[] { MaximizeButton, MaximizeButtonCompact })
        {
            button.Content = glyph;
            button.ToolTip = tip;
        }
    }
}
