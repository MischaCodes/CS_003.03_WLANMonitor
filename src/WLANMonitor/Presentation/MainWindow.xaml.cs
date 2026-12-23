using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using WLANMonitor.Domain;
using WLANMonitor.Infrastructure;
using WLANMonitor.Services;

namespace WLANMonitor.Presentation;

/// <summary>
/// Kleines Fenster für das WLAN: zeigt Netz, Empfangsstärke mit Verlauf, Kanal, Tempo und die Antwortzeiten zum Router und
/// ins Internet. Die Logik liegt im <see cref="WlanService"/> und in der Domäne; hier steht nur die Anzeige.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Wertebereich des Verlaufsdiagramms in dBm (oben = stark, unten = schwach).</summary>
    private const int GraphTopDbm = -30;
    private const int GraphBottomDbm = -90;

    private readonly WlanService _service = new();

    /// <summary>Zuletzt angezeigter Stand (für das Neuzeichnen des Verlaufs bei Größenänderung).</summary>
    private WlanState? _state;

    /// <summary>Wahr im Prüfmodus <c>--demo</c>: Das Fenster zeigt feste Beispielwerte statt des echten WLANs.</summary>
    private bool _demo;

    /// <summary>Baut das Fenster auf und hängt sich an die WLAN-Überwachung.</summary>
    public MainWindow()
    {
        InitializeComponent();
        ShowUnknown();
        _service.Updated += state => Dispatcher.BeginInvoke(() => { if (!_demo) { Apply(state); } });
    }

    /// <summary>Stellt Position und „Immer sichtbar“ wieder her und startet die Überwachung.</summary>
    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var saved = Storage.LoadWindow();
        Topmost = saved?.Topmost ?? true;
        if (saved is { } s && IsOnScreen(s.Left, s.Top))
        {
            Left = s.Left;
            Top = s.Top;
        }
        else
        {
            PlaceTopRight();
        }
        if (!_demo)
        {
            _service.Start();
        }
    }

    /// <summary>Wahr, wenn die linke obere Ecke auf dem (virtuellen) Bildschirm liegt – sonst wäre das Fenster verschwunden.</summary>
    private static bool IsOnScreen(double left, double top) =>
        !double.IsNaN(left) && !double.IsNaN(top)
        && left >= SystemParameters.VirtualScreenLeft - 20 && left < SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - 40
        && top >= SystemParameters.VirtualScreenTop - 20 && top < SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - 40;

    /// <summary>Setzt das Fenster oben rechts in den Arbeitsbereich.</summary>
    private void PlaceTopRight()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - ActualWidth - 20;
        Top = area.Top + 20;
    }

    /// <summary>Merkt die Position und beendet die Überwachung, wenn das Fenster geschlossen wird.</summary>
    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _info?.Close();
        Storage.SaveWindow(Left, Top, Topmost);
        _service.Dispose();
    }

    /// <summary>Verschieben: Ziehen an einer freien Stelle des Fensters.</summary>
    private void Root_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed)
        {
            return;
        }
        try
        {
            DragMove();
            Storage.SaveWindow(Left, Top, Topmost);
        }
        catch (InvalidOperationException)
        {
            // DragMove wirft, wenn die Maustaste schon wieder losgelassen ist: ohne Bedeutung.
        }
    }

    // ---- Anzeige ----------------------------------------------------------------------------------

    /// <summary>Platzhalter, bis der erste Stand da ist.</summary>
    private void ShowUnknown()
    {
        Apply(new WlanState(WlanLink.None, Array.Empty<int?>(), PingSummary.Empty, PingSummary.Empty));
        SsidText.Text = "";
        VerdictPill.Visibility = Visibility.Collapsed;
    }

    /// <summary>Zeigt den neuesten Stand an.</summary>
    private void Apply(WlanState state)
    {
        _state = state;
        var link = state.Link;
        var level = WlanDisplay.SignalLevel(link.Connected ? link.SignalDbm : null);

        SsidText.Text = WlanDisplay.Title(link, state.RadioOn);
        SsidText.Foreground = (Brush)FindResource(link.Connected ? "Fg" : "Muted");
        DetailText.Text = WlanDisplay.Details(link);
        DetailText.Visibility = DetailText.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
        DbmText.Text = link.Connected ? WlanDisplay.Signal(link.SignalDbm) : "";
        DbmText.Foreground = LevelBrush(level);
        SignalBar.Value = link.Connected ? link.SignalPercent : 0;
        SignalBar.Foreground = level == WlanDisplay.Level.Unknown ? (Brush)FindResource("Accent") : LevelBrush(level);

        VerdictPill.Visibility = Visibility.Visible;
        VerdictText.Text = WlanDisplay.Verdict(link, state.RadioOn);
        var (pillBack, pillKey) = link.Connected ? level switch
        {
            WlanDisplay.Level.Good => ("#FF1F4D36", "Good"),
            WlanDisplay.Level.Warn => ("#FF5A4020", "Warn"),
            WlanDisplay.Level.Bad => ("#FF5A2A2A", "Bad"),
            _ => ("#FF2E3A4B", "Muted")
        } : state.RadioOn == false ? ("#FF2E3A4B", "Muted") : ("#FF5A2A2A", "Bad");
        VerdictPill.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(pillBack));
        VerdictText.Foreground = (Brush)FindResource(pillKey);

        ShowSwitch(state.RadioOn);
        ChannelValue.Text = link.Connected ? WlanDisplay.Channel(link.Channel) : "–";
        ChannelValueUnit.Text = link.Connected ? link.Band : "";
        RxValue.Text = WlanDisplay.Speed(link, link.RxMbps);
        TxValue.Text = WlanDisplay.Speed(link, link.TxMbps);

        ShowPing(RouterValue, RouterValueUnit, RouterValueNote, state.Router);
        ShowPing(InternetValue, InternetValueUnit, InternetValueNote, state.Internet);
        DrawGraph();
    }

    /// <summary>Wahr, solange ein Schaltvorgang läuft (Windows braucht dafür ein, zwei Sekunden).</summary>
    private bool _switching;

    /// <summary>Stellt den Schalter passend zum Zustand des Funkmoduls dar: blau mit Knopf rechts = ein, grau mit Knopf links = aus.</summary>
    private void ShowSwitch(bool? radioOn)
    {
        PowerSwitch.Visibility = radioOn is null ? Visibility.Collapsed : Visibility.Visible;
        var on = radioOn == true;
        PowerSwitch.Background = on ? (Brush)FindResource("AccentButton") : new SolidColorBrush(Color.FromRgb(0x2E, 0x3A, 0x4B));
        PowerKnob.HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left;
        PowerSwitch.Opacity = _switching ? 0.5 : 1;
        PowerSwitch.ToolTip = on ? "WLAN ausschalten" : "WLAN einschalten";
    }

    /// <summary>Klick auf den Schalter: WLAN aus- oder einschalten. Der Klick darf das Fenster nicht verschieben.</summary>
    private async void PowerSwitch_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (_switching || _demo || _state?.RadioOn is not { } on)
        {
            return;
        }
        _switching = true;
        ShowSwitch(on);
        var error = await _service.SetRadioAsync(!on);
        _switching = false;
        if (error.Length > 0)
        {
            SsidText.Text = error;
            SsidText.Foreground = (Brush)FindResource("Bad");
        }
        else if (_state is { } latest)
        {
            Apply(latest);
        }
    }

    /// <summary>Zeigt eine Ping-Karte: Zeit (farbig) und – nur bei Verlusten – eine Zeile mit dem Verlust.</summary>
    private void ShowPing(TextBlock value, TextBlock unit, TextBlock note, PingSummary summary)
    {
        value.Text = WlanDisplay.PingValue(summary);
        value.Foreground = summary.Samples == 0 ? (Brush)FindResource("Fg") : LevelBrush(WlanDisplay.PingLevel(summary));
        unit.Visibility = summary.Last is null ? Visibility.Collapsed : Visibility.Visible;
        var loss = WlanDisplay.PingLoss(summary);
        note.Text = loss;
        note.Visibility = loss.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    /// <summary>Farbe zur Bewertungsstufe.</summary>
    private Brush LevelBrush(WlanDisplay.Level level) => (Brush)FindResource(level switch
    {
        WlanDisplay.Level.Good => "Good",
        WlanDisplay.Level.Warn => "Warn",
        WlanDisplay.Level.Bad => "Bad",
        _ => "Muted"
    });

    /// <summary>Zeichnet den Signalverlauf neu, wenn sich die Breite ändert.</summary>
    private void GraphHost_SizeChanged(object sender, SizeChangedEventArgs e) => DrawGraph();

    /// <summary>
    /// Zeichnet den Verlauf der Empfangsstärke als Linie (ältester Wert links, neuester rechts). Zeiten ohne Verbindung
    /// unterbrechen die Linie. Zwei feine Hilfslinien markieren −67 und −75 dBm (Grenzen für gut und grenzwertig).
    /// </summary>
    private void DrawGraph()
    {
        Graph.Children.Clear();
        var width = GraphHost.ActualWidth;
        var height = GraphHost.ActualHeight;
        if (width < 10 || height < 10)
        {
            return;
        }
        double Y(int dbm) => height * (GraphTopDbm - Math.Clamp(dbm, GraphBottomDbm, GraphTopDbm)) / (GraphTopDbm - GraphBottomDbm);

        foreach (var guide in new[] { -67, -75 })
        {
            Graph.Children.Add(new Line
            {
                X1 = 0, X2 = width, Y1 = Y(guide), Y2 = Y(guide),
                Stroke = (Brush)FindResource("Line"), StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 2, 3 }, Opacity = 0.7
            });
        }

        var values = _state?.Signal ?? Array.Empty<int?>();
        var step = width / (SignalHistory.Capacity - 1);
        // Der Verlauf füllt sich von rechts: Der neueste Wert steht ganz rechts.
        var offset = SignalHistory.Capacity - values.Count;
        var segment = new PointCollection();
        void Flush(int? lastDbm)
        {
            if (segment.Count >= 2)
            {
                Graph.Children.Add(new Polyline
                {
                    Points = segment, StrokeThickness = 1.6, StrokeLineJoin = PenLineJoin.Round,
                    Stroke = LevelBrush(WlanDisplay.SignalLevel(lastDbm))
                });
            }
            segment = new PointCollection();
        }
        int? last = null;
        for (var i = 0; i < values.Count; i++)
        {
            if (values[i] is { } dbm)
            {
                segment.Add(new Point((offset + i) * step, Y(dbm)));
                last = dbm;
            }
            else
            {
                Flush(last);
            }
        }
        Flush(last);
    }

    // ---- Menü -------------------------------------------------------------------------------------

    /// <summary>Setzt die Menüeinträge passend zum Zustand.</summary>
    private void MainMenu_Opened(object sender, RoutedEventArgs e)
    {
        var link = _state?.Link ?? WlanLink.None;
        AdapterItem.Header = link.Present ? link.Adapter : "Kein WLAN-Adapter";
        AccessPointItem.Header = link.Connected ? $"Zugangspunkt {link.Bssid}" : "Nicht verbunden";
        TopmostItem.IsChecked = Topmost;
    }

    /// <summary>Schaltet „Immer sichtbar“ um und merkt es.</summary>
    private void Topmost_Click(object sender, RoutedEventArgs e)
    {
        Topmost = TopmostItem.IsChecked;
        Storage.SaveWindow(Left, Top, Topmost);
    }

    /// <summary>Das Fenster mit den umliegenden Netzen, solange es offen ist.</summary>
    private NetworksWindow? _networks;

    /// <summary>Öffnet die Liste der umliegenden Netze neben dem Hauptfenster (links, sonst rechts davon); ist sie offen, wird sie geschlossen.</summary>
    private void Networks_Click(object sender, RoutedEventArgs e)
    {
        if (_networks is not null)
        {
            _networks.Close();
            return;
        }
        var window = new NetworksWindow(() => _state?.Link is { Connected: true } link ? link.Bssid : "") { Topmost = Topmost };
        _networks = window;
        window.Closed += (_, _) => _networks = null;
        var area = SystemParameters.WorkArea;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = Left - window.Width - 6 >= area.Left ? Left - window.Width - 6 : Math.Min(Left + ActualWidth + 6, area.Right - window.Width);
        window.Top = Math.Max(area.Top, Math.Min(Top, area.Bottom - 200));
        window.Show();
    }

    /// <summary>Platziert das Fenster wieder oben rechts.</summary>
    private void ResetPosition_Click(object sender, RoutedEventArgs e)
    {
        PlaceTopRight();
        Storage.SaveWindow(Left, Top, Topmost);
    }

    /// <summary>Das Infofenster, solange es offen ist.</summary>
    private InfoWindow? _info;

    /// <summary>Menü „Info …“: öffnet die Erklärungen unter dem Hauptfenster; ist das Fenster offen, wird es geschlossen.</summary>
    private void Info_Click(object sender, RoutedEventArgs e)
    {
        if (_info is not null)
        {
            _info.Close();
            return;
        }
        var window = new InfoWindow { Topmost = Topmost };
        _info = window;
        window.Closed += (_, _) => _info = null;
        var area = SystemParameters.WorkArea;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = Math.Max(area.Left, Math.Min(Left + ActualWidth - window.Width, area.Right - window.Width));
        window.Top = Math.Min(Top + ActualHeight + 6, Math.Max(area.Top, area.Bottom - 520));
        window.Show();
    }

    /// <summary>Beendet das Programm.</summary>
    private void Exit_Click(object sender, RoutedEventArgs e) => Close();

    // ---- Prüfmodus --------------------------------------------------------------------------------

    /// <summary>Zeigt feste Beispielwerte (nur für den Bildmodus, damit das Aussehen prüfbar ist).</summary>
    public void ShowDemo()
    {
        _demo = true;
        var random = new Random(7);
        var signal = new List<int?>();
        for (var i = 0; i < SignalHistory.Capacity; i++)
        {
            signal.Add(i is >= 40 and < 46 ? null : -52 - (int)(8 * Math.Sin(i / 9.0)) - random.Next(0, 4) - (i > 90 ? 6 : 0));
        }
        var link = new WlanLink(true, true, "Intel Wi-Fi 7 BE200", Guid.Empty, "Heimnetz", "AA:BB:CC:DD:EE:FF", -58, 84,
            "5 GHz", 36, "802.11ax (WLAN 6)", "WPA3-Personal", 1201, 1201);
        Apply(new WlanState(link, signal, new PingSummary(3, 4, 0, 30), new PingSummary(21, 24, 3, 30), true));
    }

    /// <summary>Zeigt im Bildmodus zusätzlich eine Beispielliste der umliegenden Netze und speichert sie als Bild neben der Hauptdatei.</summary>
    public async Task SaveNetworksSnapshotAsync(string file)
    {
        var window = new NetworksWindow(() => "AA:BB:CC:DD:EE:FF");
        window.Show();
        window.Show(NearbyNetworks.Group(new[]
        {
            new WifiNetwork("Heimnetz", "AA:BB:CC:DD:EE:FF", 36, "5 GHz", -58, "WPA3-Personal"),
            new WifiNetwork("Heimnetz", "AA:BB:CC:DD:EE:01", 6, "2,4 GHz", -48, "WPA3-Personal"),
            new WifiNetwork("FRITZ!Box 7590", "11:22:33:44:55:66", 1, "2,4 GHz", -71, "WPA2-Personal"),
            new WifiNetwork("Nachbar-5G", "11:22:33:44:55:77", 100, "5 GHz", -80, "WPA2-Personal"),
            new WifiNetwork("", "11:22:33:44:55:88", 11, "2,4 GHz", -86, "WPA2-Personal")
        }, "AA:BB:CC:DD:EE:FF"));
        await Task.Delay(500);
        window.UpdateLayout();
        var root = (FrameworkElement)window.Content;
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(root.ActualWidth), (int)Math.Ceiling(root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x30, 0x38, 0x44)), null, new Rect(0, 0, root.ActualWidth, root.ActualHeight));
        }
        bitmap.Render(visual);
        bitmap.Render(root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = System.IO.File.Create(file);
        encoder.Save(stream);
    }

    /// <summary>Speichert das Fenster als Bild (Prüfmodus <c>--snapshot</c>), nachdem die ersten Werte angekommen sind.</summary>
    public async Task SaveSnapshotAsync(string file)
    {
        await Task.Delay(TimeSpan.FromSeconds(3));
        UpdateLayout();
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(Root.ActualWidth), (int)Math.Ceiling(Root.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        // Auf dunklen Grund zeichnen, damit der halbtransparente Hintergrund im Bild lesbar bleibt.
        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            context.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x30, 0x38, 0x44)), null, new Rect(0, 0, Root.ActualWidth, Root.ActualHeight));
        }
        bitmap.Render(visual);
        bitmap.Render(Root);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using (var stream = System.IO.File.Create(file))
        {
            encoder.Save(stream);
        }
        Application.Current.Shutdown();
    }
}
