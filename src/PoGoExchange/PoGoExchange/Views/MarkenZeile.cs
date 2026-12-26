using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using System;
using System.Collections.Generic;

namespace PoGoExchange.Views;

// Kleine Marken nebeneinander ("Shiny", "100er"), bei Platzmangel in weiteren
// Reihen. Zeichnet sich selbst: In den Tauschlisten steht das in jeder Karte,
// und ein Element je Marke waere beim Scrollen deutlich teurer.
public sealed class MarkenZeile : Control
{
  private const double Abstand = 4;
  private const double RandSeite = 7;
  private const double RandOben = 1;
  private const double Ecken = 6;

  public static readonly StyledProperty<IReadOnlyList<string>?> MarkenProperty =
    AvaloniaProperty.Register<MarkenZeile, IReadOnlyList<string>?>(nameof(Marken));

  public static readonly StyledProperty<IBrush?> FlaecheProperty =
    AvaloniaProperty.Register<MarkenZeile, IBrush?>(nameof(Flaeche));

  public static readonly StyledProperty<IBrush?> SchriftProperty =
    AvaloniaProperty.Register<MarkenZeile, IBrush?>(nameof(Schrift));

  private readonly List<(TextLayout Text, Rect Platz)> _teile = [];

  static MarkenZeile()
  {
    AffectsMeasure<MarkenZeile>(MarkenProperty, SchriftProperty);
    AffectsRender<MarkenZeile>(MarkenProperty, SchriftProperty, FlaecheProperty);
  }

  public IReadOnlyList<string>? Marken
  {
    get => GetValue(MarkenProperty);
    set => SetValue(MarkenProperty, value);
  }

  public IBrush? Flaeche
  {
    get => GetValue(FlaecheProperty);
    set => SetValue(FlaecheProperty, value);
  }

  public IBrush? Schrift
  {
    get => GetValue(SchriftProperty);
    set => SetValue(SchriftProperty, value);
  }

  protected override Size MeasureOverride(Size availableSize)
  {
    foreach (var teil in _teile)
    {
      teil.Text.Dispose();
    }

    _teile.Clear();
    var schriftart =
      new Typeface(GetValue(TextElement.FontFamilyProperty), weight: FontWeight.SemiBold);
    var x = 0.0;
    var y = 0.0;
    var hoehe = 0.0;
    var breite = 0.0;
    foreach (var marke in Marken ?? [])
    {
      // Lange Texte (Kostuem, Hintergrund) brechen innerhalb der Marke um
      var text = new TextLayout(
        marke,
        schriftart,
        Schriftgroessen.Marke,
        Schrift,
        textWrapping: TextWrapping.Wrap,
        maxWidth: Math.Max(1, availableSize.Width - 2 * RandSeite));
      var groesse = new Size(
        Math.Ceiling(text.WidthIncludingTrailingWhitespace) + 2 * RandSeite,
        Math.Ceiling(text.Height) + 2 * RandOben);

      if (x > 0 && x + groesse.Width > availableSize.Width)
      {
        x = 0;
        y += hoehe + Abstand;
        hoehe = 0;
      }

      _teile.Add((text, new Rect(new Point(x, y), groesse)));
      breite = Math.Max(breite, x + groesse.Width);
      hoehe = Math.Max(hoehe, groesse.Height);
      x += groesse.Width + Abstand;
    }

    return new Size(Math.Min(breite, availableSize.Width), y + hoehe);
  }

  public override void Render(DrawingContext context)
  {
    foreach (var (text, platz) in _teile)
    {
      context.DrawRectangle(Flaeche, null, platz, Ecken, Ecken);
      text.Draw(context, new Point(platz.X + RandSeite, platz.Y + RandOben));
    }
  }
}
