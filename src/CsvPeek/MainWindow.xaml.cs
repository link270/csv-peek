using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Microsoft.Win32;

namespace CsvPeek;

public partial class MainWindow : Window
{
    private CsvDocument? document;
    private List<CsvRow> rows = [];
    private ListCollectionView? view;
    private int openVersion;
    private string fileName = "";

    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => ApplyTitleBarTheme();
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Open, (_, _) => ChooseFile()));
        InputBindings.Add(new KeyBinding(ApplicationCommands.Open, Key.O, ModifierKeys.Control));
    }

    private void OnThemeChanged(object sender, RoutedEventArgs e)
    {
        var theme = LightModeToggle.IsChecked == true ? "Light" : "Dark";
        Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/CsvPeek;component/Themes/{theme}.xaml", UriKind.Relative)
        };
        ApplyTitleBarTheme();
    }

    private void ApplyTitleBarTheme()
    {
        var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero) return;
        var dark = LightModeToggle.IsChecked == true ? 0 : 1;
        // Unsupported Windows versions simply retain their system title-bar color.
        _ = DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr handle, int attribute, ref int value, int size);

    private void OnOpen(object sender, RoutedEventArgs e) => ChooseFile();

    private void ChooseFile()
    {
        var picker = new OpenFileDialog { Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*", CheckFileExists = true };
        if (picker.ShowDialog(this) == true) _ = OpenFileAsync(picker.FileName);
    }

    public async Task OpenFileAsync(string path)
    {
        var version = ++openVersion;
        Status.Text = "Opening…";
        try
        {
            var loaded = await Task.Run(() => CsvDocument.Load(path));
            if (version != openVersion) return;
            document = loaded;
            fileName = Path.GetFileName(path);
            FileLabel.Text = fileName;
            FileLabel.ToolTip = Path.GetFullPath(path);
            Title = $"{fileName} — CSV Peek";
            BuildTable();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Text.DecoderFallbackException or Microsoft.VisualBasic.FileIO.MalformedLineException or ArgumentException or NotSupportedException)
        {
            if (version != openVersion) return;
            Status.Text = "Could not open file · Read only";
            MessageBox.Show(this, $"The file could not be opened.\n\n{exception.Message}\n\nUse a comma-separated CSV encoded as UTF-8 or BOM-marked UTF-16.", "CSV Peek", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void OnHeaderChanged(object sender, RoutedEventArgs e)
    {
        if (document != null) BuildTable();
    }

    private void BuildTable()
    {
        Table.ItemsSource = null;
        Table.Columns.Clear();
        CellValue.Clear();
        var headers = HeaderToggle.IsChecked == true && document!.Records.Count > 0;
        rows = document!.Records.Select((cells, index) => new CsvRow(index, cells)).Skip(headers ? 1 : 0).ToList();
        for (var i = 0; i < document.ColumnCount; i++)
        {
            var label = headers && i < document.Records[0].Length ? document.Records[0][i] : "";
            Table.Columns.Add(new DataGridTextColumn
            {
                Header = string.IsNullOrWhiteSpace(label) ? $"Column {i + 1}" : label,
                Binding = new Binding($"[{i}]"), SortMemberPath = i.ToString(),
                Width = new DataGridLength(180), MinWidth = 65, CanUserSort = true
            });
        }
        view = new ListCollectionView(rows);
        Table.ItemsSource = view;
        EmptyState.Visibility = document.Records.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyTitle.Text = "This CSV is empty";
        EmptyHint.Text = "Open another file to get started";
        Status.Text = $"{rows.Count:N0} rows · {document.ColumnCount:N0} columns · Read only";
    }

    private void OnSorting(object sender, DataGridSortingEventArgs e)
    {
        e.Handled = true;
        if (view == null) return;
        var direction = e.Column.SortDirection == ListSortDirection.Ascending ? ListSortDirection.Descending : ListSortDirection.Ascending;
        foreach (var column in Table.Columns) column.SortDirection = null;
        var index = int.Parse(e.Column.SortMemberPath);
        view.CustomSort = new RowComparer(index, direction == ListSortDirection.Descending, RowComparer.IsNumeric(rows, index));
        e.Column.SortDirection = direction;
        Status.Text = $"{rows.Count:N0} rows · {document!.ColumnCount:N0} columns · Sorted by {e.Column.Header} {(direction == ListSortDirection.Ascending ? "↑" : "↓")} · Read only";
    }

    private void OnCellChanged(object? sender, EventArgs e)
    {
        if (Table.CurrentCell.Item is CsvRow row && Table.CurrentCell.Column is { } column)
            CellValue.Text = row[int.Parse(column.SortMemberPath)];
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files) _ = OpenFileAsync(files[0]);
    }
}
