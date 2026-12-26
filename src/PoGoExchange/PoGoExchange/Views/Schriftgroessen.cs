namespace PoGoExchange.Views;

// Alle Schriftgroessen der App, siehe DESIGN.md. Seiten verwenden nur diese
// Werte, in XAML z.B. {x:Static views:Schriftgroessen.Gross}, oder die Klassen
// "gruppe" und "leise" aus Stile/Formen.axaml. test/Pruefung_Format.sh meldet
// feste Zahlen.
public static class Schriftgroessen
{
  // Ueberschrift der Seite
  public const double Seite = 20;

  // Plus und Minus im Mengenfeld
  public const double Menge = 18;

  // Kacheln der Hauptseite, Name auf der einzelnen Karte ("Zeile bearbeiten")
  public const double Gross = 17;

  // Gruppenueberschrift, z.B. "Merkmale" oder "Kanto"
  public const double Gruppe = 16;

  // Normaler Text, Buttons und Reiter
  public const double Text = 15;

  public const double KleinerButton = 13.5;

  // Zurueckhaltender Text, z.B. Hinweise
  public const double Leise = 13;

  public const double Marke = 12;
}
