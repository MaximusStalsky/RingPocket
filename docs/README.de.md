# RingPocket

[English](../README.md) · [Русский](README.ru.md) · [Español](README.es.md) · [Português (Brasil)](README.pt-BR.md) · [Deutsch](README.de.md) · [简体中文](README.zh-CN.md) · [日本語](README.ja.md)

RingPocket ordnet Verknüpfungen in kreisförmigen Gruppen auf dem Windows-11-x64-Desktop an. Halte die Mitte gedrückt, zeige auf eine Anwendung und lasse los. Gruppen können auf verschiedenen Monitoren liegen.

## Installation und Bedienung

Lade die [neueste Version](https://github.com/MaximusStalsky/RingPocket/releases/latest) herunter. Starte die Setup-EXE für eine Installation pro Benutzer oder entpacke das ZIP und öffne `RingPocket.exe` im Explorer. Doppelklicke im Infobereich auf RP, um Gruppen anzuzeigen oder die erste zu erstellen. Der Installer ergänzt einen Befehl im Desktop-Kontextmenü unter „Weitere Optionen anzeigen“. Ziehe eine `.lnk`- oder `.url`-Verknüpfung auf die Mitte. Halte die Mitte gedrückt, zeige auf das Symbol und lasse los; zurück zur Mitte oder Esc bricht ab.

Anwendung und Installer unterstützen Englisch, Russisch, Spanisch, brasilianisches Portugiesisch, Deutsch, vereinfachtes Chinesisch und Japanisch. Der erste Bildschirm ist standardmäßig Englisch. Unter **Einstellungen → Sprache** lässt sich die Anwendungssprache ohne Neustart ändern.

Strg + Ziehen der Mitte verschiebt eine Gruppe zwischen Monitoren. Im Kontextmenü lassen sich Name, Darstellung und PNG/ICO-Symbol ändern. Im Bearbeitungsmodus Symbole zum Sortieren ziehen; das Mausrad wechselt die Seite. Ziehe eine Verknüpfung aus der Gruppe auf den Desktop zurück; Esc bricht ab.

Standardmäßig werden Verknüpfungen kopiert. In den Einstellungen lässt sich das Verschieben vom persönlichen Desktop aktivieren: Das Original wird erst nach dem Speichern der Gruppe und Prüfen der Kopie entfernt. Verknüpfungen des öffentlichen Desktops bleiben erhalten. Gruppen, Positionen und Kopien liegen in `%LOCALAPPDATA%\Orbit`; sichere den gesamten Ordner. Startargumente und Arbeitsverzeichnisse bleiben erhalten. Bei gleichen Namen wird eine Nummer angehängt; die automatische Windows-Anordnung kann die Position ändern. Die Deinstallation entfernt die Explorer-Integration und behält die Gruppen.

Aktiviere in den Einstellungen **Gruppenmitten am Symbolraster des Desktops ausrichten**. Beim Erstellen einer Gruppe oder beim Loslassen nach dem Ziehen mit Strg rastet ihre Mitte im nächstgelegenen freien Rasterfeld auf dem Zielmonitor ein. Die Option ist standardmäßig ausgeschaltet.

Geschlossene Gruppen bleiben hinter den Anwendungsfenstern. Halte die Gruppenmitte gedrückt oder wähle **Bearbeiten**, um die gesamte Gruppe in den Vordergrund zu holen. RingPocket speichert für jede Gruppe den Monitor und die Position, damit es den Bildschirm auch nach einer Neunummerierung durch Windows wiedererkennt.

## RingPocket aktualisieren

Lade die **Setup-EXE** der [neuesten Version](https://github.com/MaximusStalsky/RingPocket/releases/latest) herunter und führe sie mit demselben Windows-Benutzerkonto aus. Damit aktualisierst du die vorhandene Installation. Alle Gruppen bleiben auf dem jeweiligen Monitor an ihrem Platz. Die Verknüpfungen in jeder Gruppe behalten ihre Reihenfolge.

## Build und Projekt

Zum Kompilieren `./build.ps1` in Windows PowerShell ausführen. Siehe [Build-Anleitung](https://github.com/MaximusStalsky/RingPocket/blob/main/docs/BUILD.md), Tests und [Versionsverlauf](https://github.com/MaximusStalsky/RingPocket/blob/main/CHANGELOG.md). SHA-256-Prüfsummen liegen jeder Veröffentlichung bei. Konzept und Pflege: [MaximusStalsky](https://github.com/MaximusStalsky). Issues und Pull Requests sind willkommen. Lizenz [GPL-3.0-only](../LICENSE), © 2026 MaximusStalsky.
