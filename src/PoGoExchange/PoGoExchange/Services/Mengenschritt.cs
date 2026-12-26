using System;

namespace PoGoExchange.Services;

// Rechnet die Plus- und Minus-Schritte des Mengenfelds (Views/MengenFeld)
public static class Mengenschritt
{
  // Ein leeres Feld zaehlt als 0, Nachkommastellen entfallen. Das Ergebnis liegt
  // nie unter dem Minimum.
  public static decimal Aendern(decimal? wert, int schritt, decimal minimum)
  {
    return Math.Max(minimum, decimal.Floor(wert ?? 0) + schritt);
  }
}
