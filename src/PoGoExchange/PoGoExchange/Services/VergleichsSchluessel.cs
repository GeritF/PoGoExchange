using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace PoGoExchange.Services;

// Vergleichsschluessel fuer Namen und Formtexte aus fremden Tauschlisten.
// Gleich gelten Schreibweisen, die sich nur unterscheiden in:
// - Gross-/Kleinschreibung
// - Akzenten (e mit Akut oder Gravis wird e)
// - sz-Ligatur (wird ss)
// - Leerzeichen, Bindestrichen, Doppelpunkten, Punkten und Apostrophen
//   ("Ho Oh" = "Ho-Oh", "Typ Null" = "Typ:Null")
// - dem unsichtbaren Emoji-Variantenwaehler U+FE0F (z.B. hinter U+2640)
// Umlaute ergeben zwei Schluessel (ae und a), weil fremde Listen beides
// schreiben. Zwei Texte passen, wenn sie mindestens einen Schluessel teilen.
public static class VergleichsSchluessel
{
  private const string Weglassen = "-:.'\u2019";

  public static IReadOnlyList<string> Bilden(string text)
  {
    var klein = text.ToLowerInvariant();
    var mitE = Grundform(Umlaute(klein, "ae", "oe", "ue"));
    var ohneE = Grundform(Umlaute(klein, "a", "o", "u"));
    return mitE == ohneE ? [mitE] : [mitE, ohneE];
  }

  // True, wenn beide Texte mindestens einen Schluessel teilen
  public static bool Passt(string a, string b)
  {
    var schluesselA = Bilden(a);
    foreach (var schluessel in Bilden(b))
    {
      if (schluesselA.Contains(schluessel))
      {
        return true;
      }
    }

    return false;
  }

  private static string Umlaute(string text, string a, string o, string u)
  {
    return text.Replace("\u00e4", a).Replace("\u00f6", o).Replace("\u00fc", u);
  }

  private static string Grundform(string text)
  {
    var ergebnis = new StringBuilder();
    foreach (var c in text.Replace("\u00df", "ss").Normalize(NormalizationForm.FormD))
    {
      if (
        c == '\ufe0f' ||
        char.IsWhiteSpace(c) ||
        Weglassen.Contains(c) ||
        CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark
      )
      {
        continue;
      }

      ergebnis.Append(c);
    }

    return ergebnis.ToString().Normalize(NormalizationForm.FormC);
  }
}
