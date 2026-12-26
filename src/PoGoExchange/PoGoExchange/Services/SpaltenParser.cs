using CsvHelper;
using CsvHelper.Configuration;
using System.Linq;
using System.Threading.Tasks;

namespace PoGoExchange.Services;

// Reicht die Datensaetze einer CSV-Datei in der erwarteten Spaltenreihenfolge
// weiter, fehlende Werte als "". So liest CsvSpeicher.LesenMitPruefung die Datei
// in einem Durchgang. Die Kopfzeile der Datei muss schon gelesen sein; als
// erster Datensatz kommen stattdessen die erwarteten Spaltennamen.
internal sealed class SpaltenParser : IParser
{
  private readonly IParser _quelle;
  private readonly string[] _spalten;
  private readonly int[] _indizes;
  private string[]? _zeile;

  // indizes: je erwarteter Spalte die Position in der Datei, -1 wenn sie fehlt
  public SpaltenParser(IParser quelle, string[] spalten, int[] indizes)
  {
    _quelle = quelle;
    _spalten = spalten;
    _indizes = indizes;
  }

  public int Count => _zeile?.Length ?? 0;
  public string[]? Record => _zeile;
  public string this[int index] => _zeile![index];

  public long ByteCount => _quelle.ByteCount;
  public long CharCount => _quelle.CharCount;
  public string RawRecord => _quelle.RawRecord;
  public int Row => _quelle.Row;
  public int RawRow => _quelle.RawRow;
  public string Delimiter => _quelle.Delimiter;
  public CsvContext Context => _quelle.Context;
  public IParserConfiguration Configuration => _quelle.Configuration;

  public bool Read()
  {
    if (_zeile == null)
    {
      _zeile = _spalten;
      return true;
    }

    if (!_quelle.Read())
    {
      return false;
    }

    _zeile = [.. _indizes.Select(i => i >= 0 && i < _quelle.Count ? _quelle[i] : "")];
    return true;
  }

  public Task<bool> ReadAsync()
  {
    return Task.FromResult(Read());
  }

  public void Dispose()
  {
    _quelle.Dispose();
  }
}
