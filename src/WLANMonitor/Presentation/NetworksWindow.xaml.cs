using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using WLANMonitor.Domain;
using WLANMonitor.Infrastructure;

namespace WLANMonitor.Presentation;

/// <summary>
/// Liste der umliegenden WLAN-Netze (aus dem Kontextmenü des Hauptfensters). Sucht beim Öffnen und danach alle 15 Sekunden,
/// solange das Fenster offen ist; „Neu suchen“ startet sofort einen Suchlauf.
/// </summary>
public partial class NetworksWindow : Window
{
    /// <summary>Pause zwischen zwei Suchläufen.</summary>
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(15);

    private readonly WlanScanner _scanner = new();
    private readonly Func<string> _connectedBssid;
    private readonly CancellationTokenSource _stop = new();
    private bool _scanning;

    /// <summary>Erzeugt das Fenster.</summary>
    /// <param name="connectedBssid">Liefert die Adresse des aktuell verbundenen Zugangspunkts (zum Hervorheben).</param>
    public NetworksWindow(Func<string> connectedBssid)
    {
        _connectedBssid = connectedBssid;
        InitializeComponent();
    }

    /// <summary>Startet den ersten Suchlauf und danach die regelmäßigen.</summary>
    private void Window_Loaded(object sender, RoutedEventArgs e) => _ = LoopAsync();

    /// <summary>Beendet die Suche und gibt den Scanner frei.</summary>
    private void Window_Closed(object? sender, EventArgs e)
    {
        _stop.Cancel();
        _scanner.Dispose();
    }

    private async Task LoopAsync()
    {
        try
        {
            while (!_stop.IsCancellationRequested)
            {
                await ScanOnceAsync();
                await Task.Delay(Interval, _stop.Token);
            }
        }
        catch (OperationCanceledException)
        {
            // Fenster geschlossen.
        }
    }

    /// <summary>Ein Suchlauf (dauert etwa vier Sekunden) und Anzeige des Ergebnisses.</summary>
    private async Task ScanOnceAsync()
    {
        if (_scanning)
        {
            return;
        }
        _scanning = true;
        RescanButton.Content = "Suche …";
        try
        {
            var found = await _scanner.ScanAsync(_stop.Token);
            Show(NearbyNetworks.Group(found, _connectedBssid()));
        }
        finally
        {
            _scanning = false;
            RescanButton.Content = "Neu suchen";
        }
    }

    /// <summary>Zeigt die Zeilen: Name links, Empfang rechts (farbig), darunter Band, Kanal und Verschlüsselung.</summary>
    /// <param name="rows">Die Zeilen der Liste.</param>
    public void Show(IReadOnlyList<NetworkRow> rows)
    {
        List.Children.Clear();
        if (rows.Count == 0)
        {
            List.Children.Add(new TextBlock { Text = "Keine Netze gefunden", Foreground = (Brush)FindResource("Muted"), FontSize = 12 });
            return;
        }
        foreach (var row in rows)
        {
            var level = WlanDisplay.SignalLevel(row.SignalDbm);
            var colorKey = level switch { WlanDisplay.Level.Good => "Good", WlanDisplay.Level.Warn => "Warn", _ => "Bad" };
            var head = new Grid();
            head.Children.Add(new TextBlock
            {
                Text = row.IsConnected ? "● " + row.Ssid : row.Ssid, Foreground = (Brush)FindResource(row.IsConnected ? "Accent" : "Fg"), FontSize = 13, FontWeight = FontWeights.SemiBold,
                TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 62, 0)
            });
            head.Children.Add(new TextBlock
            {
                Text = WlanDisplay.Signal(row.SignalDbm), Foreground = (Brush)FindResource(colorKey), FontSize = 12,
                FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Right
            });
            var stack = new StackPanel();
            stack.Children.Add(head);
            stack.Children.Add(new TextBlock
            {
                Text = row.Detail, FontSize = 10, TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = (Brush)FindResource("Muted")
            });
            List.Children.Add(new Border
            {
                Background = (Brush)FindResource("Card"), CornerRadius = new CornerRadius(7), Padding = new Thickness(8, 4, 8, 4),
                Margin = new Thickness(0, 0, 0, 4), Child = stack
            });
        }
    }

    /// <summary>Sofort neu suchen.</summary>
    private async void Rescan_Click(object sender, RoutedEventArgs e) => await ScanOnceAsync();

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    /// <summary>Esc schließt das Fenster.</summary>
    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    /// <summary>Verschieben: Ziehen an einer freien Stelle.</summary>
    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed && e.OriginalSource is not (Button or TextBlock { Parent: Button }))
        {
            try { DragMove(); } catch (InvalidOperationException) { /* Maustaste schon losgelassen. */ }
        }
    }
}
