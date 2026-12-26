# Phase 10 Zähler

Zählt Punkte, Phasen und Runden für die Kartenspiele Phase 10 und Skip-Bo. Die App läuft komplett auf dem Handy,
ohne Server und nach dem ersten Laden auch ohne Internet (Blazor WebAssembly als PWA).

## Was sie kann

- **Kartengeber immer im Blick:** Oben steht, wer gibt und wer anfängt. Nach jeder Runde wandert beides weiter.
- **Punkte eintragen:** Karten antippen oder die Summe tippen. Danach kommt gleich der nächste Spieler dran.
- **Phasen:** Jeder sieht seine aktuelle Phase. Weiter geht es nur, wenn sie geschafft wurde.
- **Korrigieren:** In der Rundenliste lässt sich jeder alte Eintrag ändern, alles Weitere rechnet sich neu.
- **Aussteigen und Dazukommen** geht auch mitten im Spiel.
- **Tablet:** Auf breiten Bildschirmen stehen links die Spieler und rechts die Runden, auch im Querformat.
- **Sieger:** Wer Phase 10 geschafft hat und die wenigsten Punkte hat.

Kartenwerte: 1 bis 9 zählen 5, 10 bis 12 zählen 10, Aussetzer 15, Joker 25 Punkte.

### Skip-Bo

Die Spielart wählt man vor Spielbeginn oder im Menü. Jede hat ihren eigenen Spielstand, beim Wechseln geht nichts verloren.

- **Runde eintragen:** Sieger antippen, bei den anderen die Restkarten im Spielerstapel eingeben.
- **Punkte:** Der Sieger bekommt 25 Punkte und 5 für jede Restkarte der anderen. Wer zuerst 500 hat, gewinnt.
- **Aussehen:** Grün mit oranger Schrift, Phase 10 bleibt blau und gelb.
- **Austeilen:** Die App zeigt, wie viele Karten jeder bekommt: 30 bei 2 bis 4 Spielern, 20 bei 5 oder 6.

Der Spielstand liegt nur im Browser des Handys, das mitschreibt. Ein Abgleich zwischen mehreren
Handys ist noch nicht eingebaut. Der Ansatzpunkt dafür ist `IGameStorage` in `Spiel/GameService.cs`.

## Starten

Benötigt das .NET-10-SDK.

```powershell
dotnet run --project src/Phase10.Web
```

Dann <http://localhost:5225> öffnen. Tests:

```powershell
dotnet test
```

## Aufs Handy bringen

Installieren und offline nutzen lässt sich die App nur, wenn sie einmal über **HTTPS** geladen wurde.
Für GitHub Pages liegt ein Workflow bereit:

1. Im Repository unter *Settings > Pages* als *Source* „GitHub Actions“ wählen.
2. Unter *Actions > App veröffentlichen* auf *Run workflow* klicken.
3. Die angezeigte Adresse am Handy öffnen und die App zum Startbildschirm hinzufügen
   (Android: Chrome-Menü, iPhone: Teilen-Menü in Safari).

Jeder andere Webspace mit HTTPS geht auch, ebenso in einem Unterordner: `dotnet publish src/Phase10.Web -c Release -o publish`
ausführen und den Inhalt von `publish/wwwroot` hochladen.

## Trinkgeld-Link

Die Adresse steht in `src/Phase10.Web/TipJar.cs`, z. B. ein Link zu PayPal oder Ko-fi. Solange sie leer ist, erscheint der Menüpunkt „Trinkgeld geben“ nicht.

## Anzeige einstellen

Im Menü und vor Spielbeginn, jedes Gerät hat seine eigene Einstellung:

- **OLED-Schwarz:** echtes Schwarz statt Blau, ohne große gelbe Flächen.
- **Display bleibt an:** Der Bildschirm geht nicht aus, solange die App zu sehen ist. Braucht HTTPS.
- **Vollbild:** Nur im Browser, die installierte App hat ohnehin keine Adressleiste. Muss nach jedem Laden neu eingeschaltet werden, das iPhone kann es nicht.

## Aussehen ändern

Das CSS entsteht aus Tailwind und daisyUI. Quelle ist `src/Phase10.Web/Styles/app.css`, das Ergebnis
`wwwroot/css/app.css` ist eingecheckt. Nach Änderungen an Klassen oder Farben:

```powershell
npm install
npm run css
```
