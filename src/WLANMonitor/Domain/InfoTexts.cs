namespace WLANMonitor.Domain;

/// <summary>Die Erklärtexte des Infofensters (Menü „Info …“): was die angezeigten Werte bedeuten. Ohne Oberfläche, daher testbar.</summary>
public static class InfoTexts
{
    /// <summary>Name der App für die Titelzeile.</summary>
    public const string AppTitle = "WLANMonitor";

    /// <summary>Die Abschnitte in Anzeigereihenfolge: Überschrift und Text.</summary>
    public static readonly IReadOnlyList<(string Heading, string Text)> Sections =
    [
        ("Marke oben rechts",
            "Urteil über die Verbindung, abgeleitet aus der Empfangsstärke: AUSGEZEICHNET (ab −50 dBm), SEHR GUT (ab −60), GUT (ab −70), SCHWACH (ab −80), darunter SEHR SCHWACH. GETRENNT heißt: mit keinem Netz verbunden. AUS: das WLAN-Funkmodul ist ausgeschaltet. KEIN WLAN: es gibt keinen WLAN-Adapter."),
        ("Schalter",
            "Der kleine Schalter neben der Marke schaltet das WLAN-Funkmodul aus und wieder ein, wie in den Windows-Schnellaktionen. Windows braucht dafür ein, zwei Sekunden. Er erscheint nur, wenn ein Funkmodul vorhanden ist."),
        ("Netzname und Empfang",
            "Oben der Name des verbundenen Netzes, rechts die Empfangsstärke in dBm. Je näher an 0, desto besser: grün ab −67 dBm (Video und Anrufe laufen sicher), orange bis −75 dBm, darunter rot. Der Balken zeigt dasselbe. Darunter steht der WLAN-Standard (z. B. WLAN 6) und die Verschlüsselung."),
        ("Verlauf",
            "Die Linie zeigt den Empfang der letzten zwei Minuten, der neueste Wert steht rechts. Die gestrichelten Linien markieren −67 und −75 dBm. Eine Lücke heißt: in dieser Zeit war keine Verbindung da."),
        ("Kanal",
            "Funkkanal und Frequenzband (2,4, 5 oder 6 GHz). 2,4 GHz reicht weiter, ist aber langsamer und oft überfüllt; 5 und 6 GHz sind schneller, haben aber weniger Reichweite durch Wände. Teilen sich viele Nachbarnetze einen Kanal, bremsen sie sich gegenseitig."),
        ("Tempo",
            "Die ausgehandelte Übertragungsrate der Funkstrecke in Mbit/s, getrennt nach Empfang (↓) und Senden (↑). Das ist die Obergrenze der Funkverbindung, nicht der tatsächliche Datendurchsatz. Bei schwachem Empfang handelt das WLAN eine niedrigere Rate aus."),
        ("Router",
            "Antwortzeit (Ping) zum Standardgateway des WLAN-Adapters, meist dein Router oder die Fritzbox, in Millisekunden. Gemessen wird nur die Strecke vom PC über das WLAN bis zum Router. Ist der Wert hoch, liegt das Problem im Funknetz."),
        ("Internet",
            "Antwortzeit (Ping) zu 1.1.1.1, einem öffentlichen DNS-Server von Cloudflare, in Millisekunden. Das misst die ganze Strecke ins Internet: WLAN, Router, Anschluss und Anbieter. Liegt der Wert deutlich über dem Router-Wert, hängt die Verzögerung hinter dem Router."),
        ("Farben und Verlust",
            "Gemessen wird alle zwei Sekunden. Grün unter 30 ms, orange unter 100 ms, rot darüber. Ein × heißt: keine Antwort. Gehen Pings verloren, steht oben rechts in der Karte „x % Verlust“ (Fenster: die letzten 30 Pings); ab 20 % wird die Karte rot, auch wenn die Zeit gut aussieht."),
        ("Router und Internet vergleichen",
            "Beide hoch: das WLAN ist schuld. Router niedrig, Internet hoch: Leitung oder Anbieter. Router niedrig, Internet fehlt: der Router hat keine Internetverbindung. Bei Wechsel des Netzes oder Zugangspunkts werden die alten Messwerte verworfen."),
        ("Umliegende Netze",
            "Menü „Umliegende Netze …“: alle gehörten WLAN-Netze, je Name zusammengefasst (Mesh-Knoten und Repeater nur einmal, mit Anzahl der Zugangspunkte), stärkstes zuerst, das eigene Netz oben und blau. Die Liste sucht alle 15 Sekunden neu."),
        ("Ereignisprotokoll",
            "Verbunden, Getrennt, Netzwechsel und Roaming (anderer Zugangspunkt im selben Netz) werden in der Datei ereignisse.log im Datenordner festgehalten.")
    ];
}
