using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CsvPeek;

internal static class Program
{
    private static int checks;
    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        checks++;
    }

    [STAThread]
    private static void Main()
    {
        var parsed = CsvDocument.Parse(new StringReader("Name,Count,Notes\r\n\"A, B\",12,\"Says \"\"hi\"\"\"\r\nC,2,\"line 1\r\nline 2\"\r\nD,00123,  spaces  \r\nE,,\r\n"));
        Check(parsed.Records.Count == 5 && parsed.ColumnCount == 3, "CSV dimensions");
        Check(parsed.Records[1][0] == "A, B" && parsed.Records[1][2] == "Says \"hi\"", "Quoted commas and escaped quotes");
        Check(parsed.Records[2][2].Contains('\n'), "Embedded newlines");
        Check(parsed.Records[3][1] == "00123" && parsed.Records[3][2] == "  spaces  ", "Preserve text");
        Check(parsed.Records[4][2] == "", "Trailing empty field");
        Check(CsvDocument.Parse(new StringReader("")).ColumnCount == 0, "Empty file");
        var ragged = CsvDocument.Parse(new StringReader("a,b\nc\nd,e,f"));
        Check(ragged.ColumnCount == 3 && new CsvRow(0, ragged.Records[1])[2] == "", "Uneven rows");
        try { CsvDocument.Parse(new StringReader("a,b\n\"unclosed,b")); throw new Exception("Expected malformed CSV failure"); }
        catch (Microsoft.VisualBasic.FileIO.MalformedLineException) { checks++; }
        var rows = new[] { new CsvRow(0, ["12"]), new CsvRow(1, ["2"]), new CsvRow(2, [""]) };
        Check(RowComparer.IsNumeric(rows, 0), "Numeric inference");
        var ascending = new RowComparer(0, false, true);
        Check(ascending.Compare(rows[1], rows[0]) < 0 && ascending.Compare(rows[2], rows[1]) < 0, "Numeric ascending and blanks");
        Check(new RowComparer(0, true, true).Compare(rows[1], rows[0]) > 0, "Numeric descending");
        Check(!RowComparer.IsNumeric([new CsvRow(0, ["2"]), new CsvRow(1, ["two"])], 0), "Mixed values use text ordering");
        Check(new RowComparer(0, false, false).Compare(new CsvRow(0, ["apple"]), new CsvRow(1, ["Banana"])) < 0, "Text ordering");

        var app = new Application();
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(Dispatcher.CurrentDispatcher));
        var window = new MainWindow();
        window.Show();
        var sample = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../samples/example.csv"));
        var task = window.OpenFileAsync(sample);
        var frame = new DispatcherFrame();
        task.ContinueWith(_ => window.Dispatcher.BeginInvoke(() => frame.Continue = false));
        Dispatcher.PushFrame(frame);
        task.GetAwaiter().GetResult();
        var table = (DataGrid)window.FindName("Table");
        Check(table.Columns.Count == 4 && table.Items.Count == 4, "Window loads sample");
        Check(table.IsReadOnly && !table.CanUserAddRows, "Read-only table");
        var sortingEvent = typeof(DataGrid).GetMethod("OnSorting", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
        sortingEvent.Invoke(table, [new DataGridSortingEventArgs(table.Columns[1])]);
        Check(((CsvRow)table.Items[0])[1] == "2", "Grid sorts numbers ascending");
        sortingEvent.Invoke(table, [new DataGridSortingEventArgs(table.Columns[1])]);
        Check(((CsvRow)table.Items[0])[1] == "100", "Grid sorts numbers descending");
        var header = (CheckBox)window.FindName("HeaderToggle");
        header.IsChecked = false;
        header.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        Check(table.Items.Count == 5 && table.Columns[0].Header.ToString() == "Column 1", "Headerless mode");
        header.IsChecked = true;
        header.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        window.UpdateLayout();
        var bitmap = new System.Windows.Media.Imaging.RenderTargetBitmap((int)window.ActualWidth, (int)window.ActualHeight, 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new System.Windows.Media.Imaging.PngBitmapEncoder();
        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using (var image = File.Create(Path.Combine(Path.GetTempPath(), "csv-peek-preview.png"))) encoder.Save(image);
        window.Close();
        var clock = Stopwatch.StartNew();
        var thousand = CsvDocument.Parse(new StringReader("a,b\n" + string.Join('\n', Enumerable.Range(0, 1000).Select(i => $"row{i},{i}"))));
        Check(thousand.Records.Count == 1001, "1,000 rows");
        Console.WriteLine($"PASS: {checks} checks. 1,000-row parse: {clock.Elapsed.TotalMilliseconds:F1} ms.");
    }
}
