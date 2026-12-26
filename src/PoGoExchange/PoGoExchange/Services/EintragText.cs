using PoGoExchange.Models;
using System.Collections.Generic;

namespace PoGoExchange.Services;

public static class EintragText
{
  // Anzeigetexte (im Programm mit echten Umlauten)
  internal const string TextForm = "Form";
  internal const string TextMaennlich = "M\u00e4nnlich";
  internal const string TextWeiblich = "Weiblich";
  internal const string TextShiny = "Shiny";
  internal const string TextDynamax = "Dynamax";
  internal const string TextGigadynamax = "Gigadynamax";
  internal const string TextKostuem = "Kost\u00fcm";
  internal const string TextHintergrund = "Hintergrund";
  internal const string TextBeliebig = "(beliebig)";
  internal const string Trenner = " - ";

  // Aufbau: Name Form - Geschlecht - Shiny - Region - Dynamax - Kostuem - Hintergrund
  // Bei "Form beliebig" (form == null): Name - Form (beliebig) - Geschlecht - ...
  // Nicht gesetzte Bestandteile entfallen vollstaendig.
  public static string Erzeugen(Pokemon pokemon, PokemonForm? form, ListenEintrag eintrag)
  {
    var teile = new List<string>();
    if (form == null)
    {
      teile.Add(pokemon.Name);
      teile.Add(TextForm + " " + TextBeliebig);
    }
    else
    {
      teile.Add(form.Form == "" ? pokemon.Name : pokemon.Name + " " + form.Form);
    }

    if (eintrag.Geschlecht == Geschlecht.Maennlich)
    {
      teile.Add(TextMaennlich);
    }
    else if (eintrag.Geschlecht == Geschlecht.Weiblich)
    {
      teile.Add(TextWeiblich);
    }

    if (eintrag.Shiny)
    {
      teile.Add(TextShiny);
    }

    if (form != null && form.Region != "")
    {
      teile.Add(form.Region);
    }

    if (eintrag.Dynamax == DynamaxStufe.Dynamax)
    {
      teile.Add(TextDynamax);
    }
    else if (eintrag.Dynamax == DynamaxStufe.Gigadynamax)
    {
      teile.Add(TextGigadynamax);
    }

    if (eintrag.KostuemAktiv)
    {
      teile.Add(Merkmal(TextKostuem, eintrag.KostuemText));
    }

    if (eintrag.HintergrundAktiv)
    {
      teile.Add(Merkmal(TextHintergrund, eintrag.HintergrundText));
    }

    return string.Join(Trenner, teile);
  }

  // Ueberschrift einer Karte: Name, Form und Region der Form, z.B. "Vulpix (Alola)"
  public static string Titel(Pokemon pokemon, PokemonForm? form)
  {
    var name = form == null || form.Form == "" ? pokemon.Name : pokemon.Name + " " + form.Form;
    return form == null || form.Region == "" ? name : $"{name} ({form.Region})";
  }

  // Alles aus Erzeugen, was nicht im Titel steht, als einzelne Marken
  public static List<string> Marken(PokemonForm? form, ListenEintrag eintrag)
  {
    var marken = new List<string>();
    if (form == null)
    {
      marken.Add(TextForm + " " + TextBeliebig);
    }

    if (eintrag.Geschlecht == Geschlecht.Maennlich)
    {
      marken.Add(TextMaennlich);
    }
    else if (eintrag.Geschlecht == Geschlecht.Weiblich)
    {
      marken.Add(TextWeiblich);
    }

    if (eintrag.Shiny)
    {
      marken.Add(TextShiny);
    }

    if (eintrag.Dynamax == DynamaxStufe.Dynamax)
    {
      marken.Add(TextDynamax);
    }
    else if (eintrag.Dynamax == DynamaxStufe.Gigadynamax)
    {
      marken.Add(TextGigadynamax);
    }

    if (eintrag.KostuemAktiv)
    {
      marken.Add(Merkmal(TextKostuem, eintrag.KostuemText));
    }

    if (eintrag.HintergrundAktiv)
    {
      marken.Add(Merkmal(TextHintergrund, eintrag.HintergrundText));
    }

    return marken;
  }

  // Mit Beschreibung: Kostuem: "Partyhut", ohne: Kostuem (beliebig)
  private static string Merkmal(string bezeichnung, string beschreibung) =>
    beschreibung == ""
      ? bezeichnung + " " + TextBeliebig
      : bezeichnung + ": \"" + beschreibung + "\"";
}
