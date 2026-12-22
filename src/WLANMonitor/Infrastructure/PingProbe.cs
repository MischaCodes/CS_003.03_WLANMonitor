using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace WLANMonitor.Infrastructure;

/// <summary>Sendet einzelne Pings und findet den Router (Standardgateway) eines Netzwerkadapters.</summary>
public static class PingProbe
{
    /// <summary>Wie lange auf eine Antwort gewartet wird.</summary>
    private const int TimeoutMs = 1000;

    /// <summary>Ziel für den Internet-Ping (öffentlicher DNS-Dienst, antwortet zuverlässig auf Ping).</summary>
    public static readonly IPAddress InternetTarget = IPAddress.Parse("1.1.1.1");

    /// <summary>Sendet einen Ping und liefert die Antwortzeit in Millisekunden; null, wenn keine Antwort kam oder der Versand scheiterte.</summary>
    /// <param name="target">Zieladresse.</param>
    public static async Task<int?> PingAsync(IPAddress target)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(target, TimeoutMs);
            return reply.Status == IPStatus.Success ? (int)Math.Max(1, reply.RoundtripTime) : null;
        }
        catch (Exception ex) when (ex is PingException or SocketException or InvalidOperationException)
        {
            return null;   // z. B. kein Netz: gilt als unbeantwortet.
        }
    }

    /// <summary>Die IPv4-Adresse des Routers (Standardgateway) des Adapters mit der angegebenen Kennung; null, wenn es keinen gibt.</summary>
    /// <param name="interfaceId">Kennung des WLAN-Adapters (GUID).</param>
    public static IPAddress? GatewayOf(Guid interfaceId)
    {
        try
        {
            var wanted = interfaceId.ToString("B");
            var adapter = NetworkInterface.GetAllNetworkInterfaces()
                .FirstOrDefault(n => string.Equals(n.Id, wanted, StringComparison.OrdinalIgnoreCase));
            return adapter?.GetIPProperties().GatewayAddresses
                .Select(g => g.Address)
                .FirstOrDefault(a => a.AddressFamily == AddressFamily.InterNetwork && !a.Equals(IPAddress.Any));
        }
        catch (NetworkInformationException)
        {
            return null;
        }
    }
}
