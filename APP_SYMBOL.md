# App-Symbol

Wie das Symbol von PoGoExchange aufgebaut ist, wo es verwendet wird und wie
die Dateien entstanden sind (Stand 2026-12-25).

## Motiv

Zwei Trainer tauschen: zwei neutrale Figuren (nur Kopf und Schultern), darueber
ein Pfeil hin, darunter einer zurueck. In der Mitte jedes Pfeils sitzt ein
weisser Punkt, der den getauschten Ball andeutet. Ein weisser Rand grenzt das
Symbol auf hellem und dunklem Grund ab; deshalb gibt es nur eine Fassung fuer
beide Modi.

Gewaehlt von Gerit: Variante "2b" (mittlere Pfeile, mittlerer Rand) mit
dunklen Ecken.

| Teil            | Wert                                                |
|-----------------|-----------------------------------------------------|
| Grund, Ecken    | `#22304A` (Dunkelblau)                              |
| Trainer links   | `#4FC3B0` (Tuerkis)                                 |
| Trainer rechts  | `#FFB84D` (Orange)                                  |
| Pfeile, Rand    | `#FFFFFF`                                           |
| Zeichenflaeche  | 108 x 108 Einheiten, sichtbar die mittleren 72      |
| Rand            | 2,5 Einheiten, Radius 34,75 um den Mittelpunkt 54,54 |
| Pfeillinie      | 4 Einheiten, runde Enden                            |
| Ball            | Radius 5,4 Einheiten                                |

Die Masse 108 und 72 gibt Android fuer Symbole ab Android 8 vor (adaptive
icon): Das Geraet schneidet die Form selbst aus, Samsung z.B. ein abgerundetes
Quadrat. Ausserhalb des runden Rands erscheint dort die Farbe der Ecken.

## Regeln (rechtlich)

Keine Rechtsberatung, sondern die Einschaetzung aus der Recherche:

- **Kein Pokeball**, auch nicht vereinfacht: Der Punkt bleibt ein schlichter
  Kreis ohne Band, ohne Knopf und ohne rot-weisse Teilung.
- Keine Bilder, Logos oder Figuren aus Pokemon oder Pokemon GO.
- Figuren ohne Merkmale bekannter Personen (Muetze, Frisur, Gesicht).
- Selbst zeichnen, keine fremden Symbole uebernehmen.

## Dateien

| Datei (unter `src/PoGoExchange/`)                                  | Zweck                                  |
|--------------------------------------------------------------------|----------------------------------------|
| `PoGoExchange.Android/Resources/drawable/app_symbol_motiv.xml`     | Motiv als Vektorgrafik; Startbildschirm |
| `PoGoExchange.Android/Resources/drawable-anydpi-v26/app_symbol.xml` | App-Symbol ab Android 8                |
| `PoGoExchange.Android/Resources/drawable/app_symbol.xml`           | App-Symbol fuer Android 6 und 7 (nicht erprobt) |
| `PoGoExchange.Android/Resources/values/colors.xml`                 | Farbe `symbol_grund`                   |
| `PoGoExchange/Assets/app_symbol.ico`                               | Fenster, Taskleiste und Exe            |

Eingebunden sind sie in `AndroidManifest.xml`, `MainActivity.cs`,
`splash_screen.xml` und `values-v31/styles.xml` (Android) sowie in
`MainWindow.axaml` (`Icon`) und `PoGoExchange.Desktop.csproj`
(`ApplicationIcon`).

## Symbol aendern

1. **Android:** `app_symbol_motiv.xml` von Hand aendern. Die Datei ist Text,
   es ist kein Werkzeug noetig.
2. **Desktop:** Dieselbe Aenderung im Programm unten nachziehen, die `.ico`
   neu erzeugen und nach `PoGoExchange/Assets/` kopieren. Die Pfadangaben sind
   in beiden Fassungen gleich, nur Kreise schreibt Android als Pfad.
3. Zeigt das Handy noch das alte Symbol, hilft meist ein Neustart, weil der
   Startbildschirm Symbole zwischenspeichert.

## Programm fuer die .ico-Datei

Ein kleines Konsolenprogramm zeichnet das Motiv mit Avalonia in sieben
Groessen (16, 20, 24, 32, 48, 64, 256) und schreibt sie als PNG-Eintraege in
eine `.ico`-Datei. Es gehoert nicht zur App. Die drei Dateien in einen leeren
Ordner **ausserhalb** des Projekts legen und dort ausfuehren:

```bash
dotnet run -- app_symbol.ico
```

Getestet unter Windows: Das Ergebnis war Byte fuer Byte gleich mit der Datei
im Projekt. Unter Linux ist es nicht erprobt.

### symbol.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <!-- Bitmap.Save(Stream) ist als veraltet markiert, genuegt hier aber -->
    <NoWarn>CS0618</NoWarn>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Avalonia.Desktop" Version="12.1.6"/>
  </ItemGroup>
</Project>
```

### nuget.config

Nur noetig, wenn auf dem Rechner eine nicht erreichbare Paketquelle
eingetragen ist (siehe `ENTWICKLUNG.md`, Stolpersteine).

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <clear/>
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json"/>
  </packageSources>
</configuration>
```

### Program.cs

```csharp
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using System.IO;
using System.Linq;

// Zeichnet das App-Symbol und schreibt es als .ico mit mehreren Groessen
AppBuilder.Configure<Application>().UsePlatformDetect().SetupWithoutStarting();

int[] groessen = [16, 20, 24, 32, 48, 64, 256];
var bilder = groessen.Select(AlsPng).ToArray();

// Kopf: reserviert, Typ 1 (Symbol), Anzahl der Bilder
using var datei = new BinaryWriter(File.Create(args[0]));
datei.Write((short)0);
datei.Write((short)1);
datei.Write((short)groessen.Length);

// Verzeichnis: je Bild 16 Bytes; die Groesse 256 wird als 0 geschrieben
var position = 6 + 16 * groessen.Length;
for (var i = 0; i < groessen.Length; i++)
{
  datei.Write((byte)(groessen[i] % 256));
  datei.Write((byte)(groessen[i] % 256));
  datei.Write((short)0);
  datei.Write((short)1);
  datei.Write((short)32);
  datei.Write(bilder[i].Length);
  datei.Write(position);
  position += bilder[i].Length;
}

foreach (var bild in bilder)
{
  datei.Write(bild);
}

static byte[] AlsPng(int pixel)
{
  using var strom = new MemoryStream();
  using var bild = Zeichnen(pixel);
  bild.Save(strom);
  return strom.ToArray();
}

// Motiv auf 108 Einheiten wie in app_symbol_motiv.xml, sichtbar die mittleren 72
static RenderTargetBitmap Zeichnen(int pixel)
{
  var grund = new SolidColorBrush(Color.Parse("#22304A"));
  var links = new SolidColorBrush(Color.Parse("#4FC3B0"));
  var rechts = new SolidColorBrush(Color.Parse("#FFB84D"));
  var linie = new Pen(Brushes.White, 4, lineCap: PenLineCap.Round);

  var bild = new RenderTargetBitmap(new PixelSize(pixel, pixel));
  using var z = bild.CreateDrawingContext();
  using var lage = z.PushTransform(
    Matrix.CreateTranslation(-18, -18) * Matrix.CreateScale(pixel / 72.0, pixel / 72.0));

  z.DrawEllipse(grund, new Pen(Brushes.White, 2.5), new Point(54, 54), 34.75, 34.75);

  // Trainer
  z.DrawEllipse(links, null, new Point(41, 47.75), 6, 6);
  Form(z, links, null, "M31,66.25 V64.25 A10,9 0 0 1 51,64.25 V66.25 Z");
  z.DrawEllipse(rechts, null, new Point(67, 47.75), 6, 6);
  Form(z, rechts, null, "M57,66.25 V64.25 A10,9 0 0 1 77,64.25 V66.25 Z");

  // Pfeil hin und Pfeil zurueck: Linie, Spitze, Ball
  Form(z, null, linie, "M37,36 Q54,25 69,34");
  Form(z, Brushes.White, null, "M76.2,38.32 L62.83,37.29 L69,27 Z");
  z.DrawEllipse(Brushes.White, null, new Point(53.5, 30), 5.4, 5.4);
  Form(z, null, linie, "M71,72 Q54,83 39,74");
  Form(z, Brushes.White, null, "M31.8,69.68 L45.17,70.71 L39,81 Z");
  z.DrawEllipse(Brushes.White, null, new Point(54.5, 78), 5.4, 5.4);
  return bild;
}

static void Form(DrawingContext z, IBrush? fuellung, IPen? stift, string pfad)
{
  z.DrawGeometry(fuellung, stift, Geometry.Parse(pfad));
}
```
