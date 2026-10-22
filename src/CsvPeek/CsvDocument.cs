using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace CsvPeek;

public sealed record CsvDocument(IReadOnlyList<string[]> Records)
{
    public int ColumnCount => Records.Count == 0 ? 0 : Records.Max(row => row.Length);

    public static CsvDocument Load(string path)
    {
        // Reject invalid UTF-8 rather than silently replacing characters.
        using var reader = new StreamReader(path, new UTF8Encoding(false, true), true);
        return Parse(reader);
    }

    public static CsvDocument Parse(TextReader reader)
    {
        using var parser = new TextFieldParser(reader)
        {
            TextFieldType = FieldType.Delimited,
            HasFieldsEnclosedInQuotes = true,
            TrimWhiteSpace = false
        };
        parser.SetDelimiters(",");
        var records = new List<string[]>();
        while (!parser.EndOfData)
            records.Add(parser.ReadFields() ?? []);
        return new CsvDocument(records);
    }
}

public sealed record CsvRow(int SourceIndex, string[] Cells)
{
    public string this[int index] => index < Cells.Length ? Cells[index] : "";
}

public sealed class RowComparer(int column, bool descending, bool numeric) : System.Collections.IComparer
{
    public static bool IsNumeric(IEnumerable<CsvRow> rows, int column)
    {
        var values = rows.Select(row => row[column]).Where(value => !string.IsNullOrWhiteSpace(value)).ToList();
        return values.Count > 0 && values.All(value => TryNumber(value, out _));
    }

    private static bool TryNumber(string value, out decimal number) =>
        decimal.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out number);

    public int Compare(object? x, object? y)
    {
        var a = (CsvRow)x!;
        var b = (CsvRow)y!;
        var left = a[column];
        var right = b[column];
        int result;
        if (numeric)
        {
            var hasLeft = TryNumber(left, out var n1);
            var hasRight = TryNumber(right, out var n2);
            result = hasLeft && hasRight ? n1.CompareTo(n2) : hasLeft.CompareTo(hasRight);
        }
        else result = StringComparer.OrdinalIgnoreCase.Compare(left, right);
        if (descending) result = -result;
        return result == 0 ? a.SourceIndex.CompareTo(b.SourceIndex) : result;
    }
}
