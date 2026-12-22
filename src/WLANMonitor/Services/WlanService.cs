using System.Net;
using WLANMonitor.Domain;
using WLANMonitor.Infrastructure;

namespace WLANMonitor.Services;

/// <summary>
/// Beobachtet das WLAN: liest einmal pro Sekunde die Verbindung (und sofort bei Änderungen), pflegt den Signalverlauf,
/// pingt alle zwei Sekunden den Router und das Internet und protokolliert Verbindungswechsel. Meldet den Stand per Ereignis.
/// </summary>
public sealed class WlanService : IDisposable
{
    private readonly WlanApi _api = new();
    private readonly SignalHistory _history = new();
    private readonly PingStats _router = new();
    private readonly PingStats _internet = new();
    private readonly object _lock = new();
    private Timer? _timer;
    private WlanLink _link = WlanLink.None;
    private bool _firstRead = true;
    private int _tick;
    private bool? _radioOn;
    private int _radioTick;
    private int _pinging;   // 1, solange ein Ping-Durchlauf läuft (verhindert Überlappung)

    /// <summary>Neuer Stand; kommt aus einem Hintergrund-Thread.</summary>
    public event Action<WlanState>? Updated;

    /// <summary>Startet die Beobachtung.</summary>
    public void Start()
    {
        _api.Changed += () => Refresh(false);
        _timer = new Timer(_ => Refresh(true), null, 0, 1000);
    }

    /// <summary>Liest die Verbindung neu und meldet den Stand.</summary>
    /// <param name="regularTick">Wahr beim Sekundentakt (Verlauf und Pings), falsch bei einer Windows-Benachrichtigung.</param>
    private void Refresh(bool regularTick)
    {
        WlanState state;
        // Den WLAN-Schalter nur alle drei Sekunden (und nach dem Schalten) abfragen; ohne Sperre, weil Windows dafür etwas braucht.
        var radio = regularTick && _radioTick++ % 3 != 0 ? _radioOn : WlanRadio.GetState();
        lock (_lock)
        {
            _radioOn = radio;
            var link = _api.Query();
            var change = _firstRead ? null : LinkChanges.Describe(_link, link);
            if (change is not null)
            {
                Storage.AppendLog(change);
                _router.Clear();   // Neues Netz oder neuer Zugangspunkt: alte Messwerte sagen nichts mehr.
                _internet.Clear();
            }
            _firstRead = false;
            _link = link;
            if (regularTick)
            {
                _history.Add(link.Connected ? link.SignalDbm : null);
                if (_tick++ % 2 == 0 && link.Connected)
                {
                    StartPings(link);
                }
            }
            state = new WlanState(link, _history.Values, _router.Summary(), _internet.Summary(), _radioOn);
        }
        Updated?.Invoke(state);
    }

    /// <summary>Pingt Router und Internet im Hintergrund; läuft noch ein Durchlauf, wird übersprungen.</summary>
    private void StartPings(WlanLink link)
    {
        if (Interlocked.Exchange(ref _pinging, 1) == 1)
        {
            return;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                var gateway = PingProbe.GatewayOf(link.InterfaceId);
                var routerTask = gateway is null ? Task.FromResult<int?>(null) : PingProbe.PingAsync(gateway);
                var internetTask = PingProbe.PingAsync(PingProbe.InternetTarget);
                var router = await routerTask;
                var internet = await internetTask;
                lock (_lock)
                {
                    if (_link.Connected)
                    {
                        _router.Add(router);
                        _internet.Add(internet);
                    }
                }
            }
            finally
            {
                Interlocked.Exchange(ref _pinging, 0);
            }
        });
    }

    /// <summary>Schaltet das WLAN ein oder aus und aktualisiert danach sofort die Anzeige.</summary>
    /// <param name="on">Wahr = einschalten, falsch = ausschalten.</param>
    /// <returns>Leer bei Erfolg, sonst die Fehlermeldung.</returns>
    public async Task<string> SetRadioAsync(bool on)
    {
        var error = await WlanRadio.SetAsync(on);
        await Task.Run(() => Refresh(false));
        return error;
    }

    /// <summary>Beendet die Beobachtung.</summary>
    public void Dispose()
    {
        _timer?.Dispose();
        _api.Dispose();
    }
}
