# FINAL FANTASY VII EVER CRISIS – Deutsch-Patch

Eine kostenlose Fan-Übersetzung der **Offline-Version** von FINAL FANTASY VII EVER CRISIS ins Deutsche.

- **Story:** zu 100 % übersetzt (alle Dialoge und Film-Untertitel)
- **Menüs, Kampf, Missionen, Hilfe, Tutorials, Systemtexte:** übersetzt
- **Bleibt englisch:** Namen von Gegenständen, Waffen, Kostümen, Memoria, Gegnern, Orten und Events. Einzige Ausnahme ist Buster Sword = Panzerschwert.

## Voraussetzungen

- Windows 10 oder 11 (64 Bit)
- Das Spiel mit dem **FF7EC-Offline-Server**. Im Spielordner liegen `FF7EC.exe`, `FF7ECServer.exe` und die Ordner `save` und `octo`.

## Installation

1. Lade `FF7EC_Deutsch_Patch_Setup_x.y.z.exe` unter [Releases](../../releases) herunter.
2. Schließe das Spiel und den Offline-Server.
3. Starte das Setup, wähle den Spielordner und klicke dich durch.
4. Starte das Spiel wie gewohnt über `FF7ECServer.exe`.

Das Setup fragt nach Administratorrechten. Die braucht es, weil Spielordner oft unter `C:\Program Files` liegen.

Das Setup ist nicht digital signiert. Beim ersten Start zeigt Windows deshalb eventuell „Der Computer wurde durch Windows geschützt“ an. Klicke dann auf **Weitere Informationen → Trotzdem ausführen**.

## Deinstallation

Öffne **Windows-Einstellungen → Apps** und deinstalliere „FINAL FANTASY VII EVER CRISIS – Deutsch-Patch“. Alternativ kannst du `_DE_Patch\unins000.exe` im Spielordner starten. Dabei werden die Originaldateien wiederhergestellt.

> Lösche den Ordner `_DE_Patch` nicht von Hand. Darin liegt die Sicherung der Originaldateien.

## Wie der Patch funktioniert

Der Patch enthält **nur die deutschen Texte, keine Spieldateien**. Das Setup geht so vor:

1. Es sichert die betroffenen Originaldateien nach `_DE_Patch\backup`, insgesamt etwa 70 MB.
2. Es baut die deutschen Texte direkt in die vorhandenen Dateien ein:
   - Menü- und Systemtexte in `save\LocalizeText\En`, entschlüsseln → ersetzen → verschlüsseln, Katalog aktualisieren
   - Story-Dialoge und Untertitel in den `octo`-Bundles, neu gepackt und auf die Originalgröße aufgefüllt
3. Dateien, die nicht zur erwarteten Version passen, werden übersprungen und nicht beschädigt.

Ein Protokoll steht in `_DE_Patch\patch_log.txt`.

## Selbst bauen

Du brauchst [Inno Setup 6](https://jrsoftware.org/isdl.php). Der C#-Compiler von .NET Framework 4 ist bei Windows dabei.

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

| Ordner / Datei | Inhalt |
|---|---|
| `data\text\*.tsv` | Menü-/Systemtexte: `ID<TAB>Deutsch` (JSON-escaped) |
| `data\story\*.tsv` | Story-Dialoge: `TXT_…<TAB>Deutsch` |
| `data\subs\*.txt` | Film-Untertitel (CSV, Kommas im Text als „，“) |
| `data\bundles.tsv` | welche `octo`-Bundles gepatcht werden (ID, MD5, Größe) |
| `src\` | Patcher (C#), wird mit `csc.exe` kompiliert |
| `installer\` | Inno-Setup-Skript, Retro-Grafiken, Hinweistext |
| `build\liblzma-5.dll` | LZMA-Kompression aus [XZ Utils](https://tukaani.org/xz/) (0BSD-Lizenz) |

Korrekturen an der Übersetzung sind willkommen, gern als Issue oder Pull Request mit der betroffenen Datei und ID.

## Haftungsausschluss

- Dies ist ein **Fanprojekt**. Es steht in keiner Verbindung zu Square Enix, Applibot oder Valve und wird von ihnen weder unterstützt noch genehmigt.
- FINAL FANTASY, FINAL FANTASY VII EVER CRISIS sowie alle Figuren, Texte und Daten gehören Square Enix Co., Ltd.
- **Kostenlos.** Der Patch darf nicht verkauft werden.
- Benutzung auf eigene Gefahr, ohne jede Gewährleistung.
