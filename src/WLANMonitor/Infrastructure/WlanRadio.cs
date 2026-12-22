using Windows.Devices.Radios;

namespace WLANMonitor.Infrastructure;

/// <summary>Schaltet das WLAN-Funkmodul des PCs ein und aus (wie der WLAN-Schalter in den Windows-Schnellaktionen).</summary>
public static class WlanRadio
{
    /// <summary>Zustand des WLAN-Funkmoduls: wahr = ein, falsch = aus, null = kein Funkmodul oder nicht lesbar.</summary>
    public static bool? GetState()
    {
        try
        {
            var radio = Task.Run(FindAsync).GetAwaiter().GetResult();
            return radio is null ? null : radio.State == RadioState.On;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Schaltet das Funkmodul ein oder aus.</summary>
    /// <param name="on">Wahr = einschalten, falsch = ausschalten.</param>
    /// <returns>Leer bei Erfolg, sonst eine kurze Fehlermeldung.</returns>
    public static async Task<string> SetAsync(bool on)
    {
        try
        {
            var radio = await Task.Run(FindAsync);
            if (radio is null)
            {
                return "Kein WLAN-Funkmodul gefunden.";
            }
            if (await Radio.RequestAccessAsync() != RadioAccessStatus.Allowed)
            {
                return "Windows erlaubt das Schalten des WLANs nicht.";
            }
            var result = await radio.SetStateAsync(on ? RadioState.On : RadioState.Off);
            return result == RadioAccessStatus.Allowed ? "" : "Windows hat das Schalten abgelehnt.";
        }
        catch (Exception ex)
        {
            return $"Schalten nicht möglich: {ex.Message}";
        }
    }

    /// <summary>Das erste WLAN-Funkmodul; null, wenn es keines gibt.</summary>
    private static async Task<Radio?> FindAsync() =>
        (await Radio.GetRadiosAsync()).FirstOrDefault(r => r.Kind == RadioKind.WiFi);
}
