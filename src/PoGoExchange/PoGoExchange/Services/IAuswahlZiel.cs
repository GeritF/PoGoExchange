namespace PoGoExchange.Services;

// Eintrag einer Auswahlliste (Pokemon oder Form); alle Listen zeigen ihn
// gleich an, siehe ListBox.auswahl in Stile/Formen.axaml
public interface IAuswahlZiel
{
  int DexNr { get; }

  string Text { get; }

  // Steht vor dem Text, z.B. "#4 "
  string Nummer => $"#{DexNr} ";
}
