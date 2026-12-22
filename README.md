# WLANMonitor

Kleines Fenster (in der Größe von ClockNotes und FanMonitor) für das **WLAN**: Es zeigt auf einen Blick, mit welchem Netz der
PC verbunden ist, wie gut der Empfang ist, wie sich das Signal in den letzten zwei Minuten verhalten hat und wie schnell
Router und Internet antworten. Wie die Schwesterprojekte ist es rahmenlos, halbtransparent und immer sichtbar.

## Was es kann

| Bereich | Inhalt |
|---|---|
| Verbindung | Netzwerkname, Standard (z. B. WLAN 6) und Verschlüsselung; oben rechts eine Marke mit dem Urteil (AUSGEZEICHNET, SEHR GUT, GUT, SCHWACH, SEHR SCHWACH, GETRENNT) |
| Empfang | Signalstärke in dBm (grün bis −67 dBm, orange bis −75 dBm, darunter rot), Balken und ein Verlauf der letzten 120 Sekunden; Zeiten ohne Verbindung unterbrechen die Linie |
| Funkstrecke | Kanal und Band (2,4 / 5 / 6 GHz) sowie das Tempo in Mbit/s, getrennt nach Empfang (↓) und Senden (↑) |
| Antwortzeiten | Ping zum Router (Standardgateway) und ins Internet (`1.1.1.1`), alle zwei Sekunden; grün unter 30 ms, orange unter 100 ms, rot darüber oder bei Ausfall; bei Verlusten erscheint „x % Verlust“ (Fenster: die letzten 30 Pings) |
| Schalter | Neben der Marke sitzt ein kleiner Schalter für das WLAN-Funkmodul (wie in den Windows-Schnellaktionen): ein Klick schaltet das WLAN aus bzw. wieder ein; bei ausgeschaltetem WLAN zeigt die Marke „AUS“. Das Programm läuft dafür auf `Windows.Devices.Radios` (Zielplattform `net9.0-windows10.0.19041.0`), Administratorrechte sind nicht nötig. Der Schalter erscheint nur, wenn ein WLAN-Funkmodul vorhanden ist |
| Umliegende Netze | Rechtsklick → „Umliegende Netze …“ öffnet ein zweites Fenster im selben Stil: alle gehörten Netze, zusammengefasst je Name (Mesh-Knoten und Repeater nur einmal, mit Anzahl der Zugangspunkte), stärkstes zuerst, das verbundene Netz oben und blau markiert; je Zeile Empfang (farbig), Band, Kanal und Verschlüsselung. Es sucht beim Öffnen und danach alle 15 Sekunden („Neu suchen“ sofort); Esc, ✕ oder derselbe Menüeintrag schließen es |
| Ereignisprotokoll | `ereignisse.log` im Datenordner: Verbunden, Getrennt, Netzwechsel und Roaming (anderer Zugangspunkt im selben Netz, mit Band, Kanal und Adresse) |
| Fenster | mit der Maus verschiebbar; „Immer sichtbar“ und Position werden gemerkt (Rechtsklick für das Menü mit Adapter und Zugangspunkt) |

Das Programm braucht **keine Administratorrechte** und läuft nur einmal (ein zweiter Start holt das Fenster nach vorn).

## Aufbau

Schichtenmodell wie in den anderen Projekten:

* `Domain` – reine Logik ohne Windows-Zugriff (Umrechnung von Frequenz/Kanal/Standard/Verschlüsselung, Signalverlauf,
  Ping-Zusammenfassung, Zusammenfassung der umliegenden Netze, Bewertungen und Texte, Beschreibung von Verbindungswechseln).
* `Infrastructure` – `WlanApi` (native `wlanapi.dll`: aktuelle Verbindung, Empfangsstärke, Kanal, Ereignisse),
  `WlanScanner` (Funksuche nach allen Netzen), `WlanRadio` (WLAN ein/aus), `PingProbe` (Ping, Router eines Adapters), `Storage`, `SingleInstance`.
* `Services` – `WlanService`: Sekundentakt, Signalverlauf, Pings im Hintergrund, Protokoll.
* `Presentation` – WPF-Fenster.

## Installieren

```powershell
.\install.ps1 -DesktopShortcut -Autostart -Start
```

Baut die Release-Version, installiert nach `%LOCALAPPDATA%\Programs\WLANMonitor` und legt Verknüpfungen an; `-Autostart` trägt
das Programm in den Run-Schlüssel des Benutzers ein. Fehlendes .NET 9 wird automatisch installiert (`-NoAutoInstall` schaltet das ab,
`-SelfContained` baut die Runtime ein). Entfernen: `.\install.ps1 -Uninstall [-RemoveData]`.

Daten: `%MWG_DATASPACE%\CS_003.03_WLANMonitor` (ohne die Variable `D:\Dataspace\CS_003.03_WLANMonitor`).

## Prüfen

* `dotnet test tests/WLANMonitor.Tests` – Tests der Domänenlogik.
* `WLANMonitor.exe --snapshot <datei.png> [--demo] [--networks <datei.png>]` – speichert das Fenster als Bild und beendet sich (mit `--demo` mit Beispielwerten; `--networks` speichert zusätzlich die Netzliste mit Beispielwerten).
