# AppLayout

[日本語](README.md) · [English](README.en.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [한국어](README.ko.md) · [Español](README.es.md) · [Français](README.fr.md) · **Deutsch** · [Português (Brasil)](README.pt.md)

AppLayout speichert die Position und Größe von Windows-Fenstern und stellt gespeicherte Layouts wieder her. Mehrere Monitore und maximierte Fenster werden unterstützt.

Unter „Über die App“ können Sie die App im Microsoft Store bewerten und auf GitHub Funktionen vorschlagen oder Fehler melden.

## Download

[Neueste Version von GitHub Releases herunterladen](https://github.com/nekomimiyks/AppLayout/releases/latest)

Führen Sie `AppLayout-Setup.exe` aus und öffnen Sie AppLayout über das Startmenü. Einstellungen können als JSON-Datei gesichert und wiederhergestellt werden.
Das Installationsprogramm kann eine Desktopverknüpfung erstellen. Aktiviere die automatische Update-Suche in den Einstellungen, um Hinweise auf neue GitHub-Versionen zu erhalten. Die Update-Schaltfläche startet das Installationsprogramm.

## Erste Schritte

1. Verschieben und skalieren Sie das gewünschte Fenster.
2. Schalten Sie die entsprechende Zeile in AppLayout auf **ON**, um das Layout zu speichern.
3. Klicken Sie auf **Anordnung anwenden**, um die gespeicherte Anordnung wiederherzustellen. Lassen Sie **Anordnungen aktivieren** eingeschaltet, damit dies automatisch geschieht.

Schalten Sie die Zeile auf **OFF**, um das gespeicherte Layout zu entfernen. Über **Bearbeiten** passen Sie Koordinaten oder die Zuordnungsregel an. Über **Einstellungen öffnen** ändern Sie die Anzeigesprache.

Speichern Sie Anordnungen separat für jede Bildschirmkonfiguration. Warten Sie nach dem Anschließen oder Trennen eines Monitors, bis die Anzeige aktualisiert wurde, ordnen Sie die Fenster an und schalten Sie die gewünschten Zeilen **ON**. AppLayout wählt die gespeicherten Anordnungen bei derselben Konfiguration erneut aus. Sicherungen enthalten alle Konfigurationen. Bisherige Anordnungen werden der ersten erkannten Konfiguration zugeordnet.

Geben Sie beim Bearbeiten den Startpfad ein oder wählen Sie über „Durchsuchen“ eine EXE-Datei. Bei einer Abweichung können Sie den aktuellen Pfad der laufenden App übernehmen. Bestätigen Sie die Änderung. Beim Anmelden ordnet AppLayout zuerst die geöffneten Fenster an. Etwa 10 Sekunden nach der ersten Prüfung startet es noch fehlende registrierte Apps.

Beim Start stellt AppLayout minimierte registrierte Fenster einmalig an ihrer gespeicherten Position und in ihrer gespeicherten Größe wieder her. Aktivieren Sie „Minimiert lassen“ in den Einstellungen, um dies zu verhindern. Später minimierte Fenster bleiben minimiert.

## Raster

Ordnen Sie Apps in einem Raster mit bis zu 18 Zeilen und 18 Spalten an. Wenn Sie das Raster nach einem Neustart öffnen, sehen Sie die gespeicherten Apps für jeden Monitor.

![Raster](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/de/split.png)

1. Öffnen Sie das Raster im Hauptfenster oder im Infobereich. Mit Strg + Alt + Z öffnen Sie es mit der aktiven App als Vorauswahl.
2. Wählen Sie den Monitor, links die Zeilenzahl und unten die Spaltenzahl. Zwei Zeilen und vier Spalten ergeben acht Bereiche.
3. Ziehen Sie von der Mitte einer Zelle über benachbarte Zellen, um sie zu verbinden. Ziehen Sie eine App aus der Liste in einen Bereich. Das Fenster wird sofort verschoben.
4. Die Trennlinien sind zunächst gesperrt. Aktivieren Sie „Trennlinien verschieben“, um Breite und Höhe mit der Maus anzupassen.
5. Wählen Sie links eine App aus. Der zugehörige Bereich wird hervorgehoben, ohne dass sich das Fenster bewegt.
6. Ziehen Sie in einem verbundenen Bereich über die Zellen, die Sie behalten möchten. Ziehen Sie im Beispiel den rechten Rand des Code-Editors links über die gepunktete Linie, um nur die linke Zelle zu behalten.
7. Verschieben Sie die App in einen anderen Bereich oder klicken Sie auf „Lösen“. Die ursprünglichen Zellen erscheinen wieder. Der Eintrag im Hauptfenster bleibt erhalten.
8. Klicken Sie auf „Anordnen und speichern“. Ist keine der Apps registriert, steht auch „Einmal anordnen“ zur Verfügung. Strg + Z macht den letzten Schritt rückgängig. Esc stellt die ursprüngliche Anordnung wieder her.

## Einstellungen sichern und wiederherstellen

Öffnen Sie auf dem alten PC die Einstellungen und sichern Sie sie als JSON-Datei. Kopieren Sie die Datei auf den neuen PC und wählen Sie **Aus Sicherung wiederherstellen**. Prüfen Sie die Bildschirme, bevor Sie die automatische Anordnung wieder aktivieren.

## Screenshots

![Hauptfenster im Dunkelmodus](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/de/main-dark.png)

![Hauptfenster im Hellmodus](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/de/main-light.png)

![Einstellungen und Sicherung](https://raw.githubusercontent.com/nekomimiyks/AppLayout/4552b1791aad74522af7d0acf035fbcfb12dbbed/de/settings-backup.png)

Unter „Über AppLayout“ unten rechts finden Sie die laufende Version und Links zu den veröffentlichten Apps. Falls die Microsoft Store-App nicht geöffnet werden kann, öffnet sich die Seite im Standardbrowser.


## Aus dem Quellcode erstellen

Führen Sie den folgenden Befehl in PowerShell unter Windows aus. Der .NET-Framework-Compiler von Windows erzeugt `AppLayout.exe`.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## Lizenz

[MIT License](LICENSE) · [Datenschutzerklärung](docs/PRIVACY.md)
