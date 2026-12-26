# Phase 10 Zähler

Zählt Punkte, Phasen und Runden für Phase 10 und Rundensiege für Skip-Bo, UNO und Monopoly Deal. Die App läuft komplett auf dem Handy,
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

### Skip-Bo, UNO und Monopoly Deal

Hier zählt die App keine Punkte, sondern Siege: Wer zuerst zwei Runden gewinnt, gewinnt das Spiel.

- **Runde beenden:** Nur den Sieger antippen, er bekommt einen Stern. In der Rundenliste lässt sich das korrigieren.
- **Spiel wechseln:** Vor Spielbeginn oder im Menü. Jedes Spiel hat seinen eigenen Stand, beim Wechseln geht nichts verloren.
- **Austeilen:** Die App zeigt, wie viele Karten der Geber jedem gibt.

| Spiel | Spieler | Karten pro Person | Farben |
|---|---|---|---|
| Phase 10 | 2 bis 12 | 10 | Blau und Gelb |
| Skip-Bo | 2 bis 6 | 30, ab 5 Spielern 20 | Grün und Orange |
| UNO | 2 bis 10 | 7 | Rot und Gelb |
| Monopoly Deal | 2 bis 5 | 5 | Petrol und Weiß |

Was die Spiele unterscheidet, steht in `Spiel/GameKinds.cs`.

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
