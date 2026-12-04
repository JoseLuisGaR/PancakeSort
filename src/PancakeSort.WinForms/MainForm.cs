using System.Diagnostics;
using PancakeSort.Core;

namespace PancakeSort.WinForms;

/// <summary>
/// Ventana principal: generar o cargar datos, ordenarlos con Pancake Sort en ambos sentidos,
/// comparar la lista original con la ordenada, ver métricas y animar cada volteo.
/// </summary>
public sealed class MainForm : Form
{
    private const int MaxListItems = 10_000;
    private const int MaxVisualElements = 60;
    private const int LargeInputWarning = 20_000;

    private static readonly DataKind[] Kinds = [DataKind.Int32, DataKind.Double, DataKind.Decimal, DataKind.Char, DataKind.String];

    // --- Datos ---
    private readonly ComboBox _cmbType = DropDown("Enteros (int)", "Decimales (double)", "Decimales (decimal)", "Caracteres (char)", "Palabras (string)");
    private readonly ComboBox _cmbScenario = DropDown("Aleatorio", "Ordenado", "Invertido", "Casi ordenado");
    private readonly NumericUpDown _nudCount = new() { Minimum = 1, Maximum = 100_000, Value = 12, ThousandsSeparator = true, Dock = DockStyle.Fill };
    private readonly Button _btnGenerate = ActionButton("Generar datos");
    private readonly Button _btnLoad = ActionButton("Cargar archivo (.txt / .csv)…");
    private readonly TextBox _txtManual = new()
    {
        Multiline = true,
        Height = 70,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        ScrollBars = ScrollBars.Vertical,
        PlaceholderText = "Ej.: 3, 1, 5, 2, 4   ·   perro, gato, árbol   ·   hola"
    };
    private readonly Button _btnUseText = ActionButton("Usar el texto escrito");
    private readonly CheckBox _chkIgnoreCase = new() { Text = "Palabras: ignorar mayúsculas", AutoSize = true };

    // --- Ordenar ---
    private readonly RadioButton _rbAsc = new() { Text = "Ascendente (A → Z, 0 → 9)", Checked = true, AutoSize = true };
    private readonly RadioButton _rbDesc = new() { Text = "Descendente (Z → A, 9 → 0)", AutoSize = true };
    private readonly CheckBox _chkSteps = new() { Text = $"Registrar volteos (n ≤ {MaxVisualElements})", Checked = true, AutoSize = true };
    private readonly Button _btnSort = ActionButton("Ordenar con Pancake Sort");
    private readonly Button _btnExport = ActionButton("Exportar lista ordenada…");

    // --- Métricas ---
    private readonly Label _lblN = MetricValue();
    private readonly Label _lblComparisons = MetricValue();
    private readonly Label _lblFlips = MetricValue();
    private readonly Label _lblSwaps = MetricValue();
    private readonly Label _lblTime = MetricValue();
    private readonly Label _lblTicks = MetricValue();
    private readonly Label _lblValid = MetricValue();

    // --- Listas ---
    private readonly ListBox _lstOriginal = DataList();
    private readonly ListBox _lstSorted = DataList();
    private readonly ListBox _lstSteps = DataList();
    private readonly GroupBox _grpOriginal = new() { Text = "Lista original", Dock = DockStyle.Fill };
    private readonly GroupBox _grpSorted = new() { Text = "Lista ordenada", Dock = DockStyle.Fill };
    private readonly GroupBox _grpSteps = new() { Text = "Volteos paso a paso", Dock = DockStyle.Fill };

    // --- Visualización ---
    private readonly PancakeView _pancakes = new() { Dock = DockStyle.Fill };
    private readonly Button _btnFirst = NavButton("⏮ Inicio");
    private readonly Button _btnPrev = NavButton("◀ Anterior");
    private readonly Button _btnPlay = NavButton("▶ Reproducir");
    private readonly Button _btnNext = NavButton("Siguiente ▶");
    private readonly TrackBar _trkSpeed = new() { Minimum = 1, Maximum = 10, Value = 5, Width = 160, TickStyle = TickStyle.None };
    private readonly Label _lblFrame = new() { AutoSize = true, Padding = new Padding(8, 8, 0, 0) };
    private readonly System.Windows.Forms.Timer _timer = new();

    private readonly ToolStripStatusLabel _status = new() { Text = "Listo. Genera o carga datos para empezar.", Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    private readonly List<Frame> _frames = [];
    private Func<bool, ISortSession>? _sessionFactory;
    private ISortSession? _session;
    private SessionResult? _result;
    private int _frameIndex;
    private bool _syncingSelection;

    private sealed record Frame(string Title, string[] Values, int[] Ranks, int K, int SortedFrom);

    public MainForm()
    {
        Text = "Pancake Sort · Visualizador (C# .NET 10)";
        Font = new Font("Segoe UI", 10f);
        MinimumSize = new Size(1150, 760);
        Size = new Size(1360, 860);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(250, 246, 238);

        _cmbType.SelectedIndex = 0;
        _cmbScenario.SelectedIndex = 0;
        _btnSort.BackColor = PancakeView.Butter;
        _btnSort.Font = new Font(Font, FontStyle.Bold);
        _btnSort.Height = 44;
        _btnExport.Enabled = false;

        BuildLayout();
        WireEvents();
        UpdateNavigation();
    }

    // ───────────────────────────── Interfaz ─────────────────────────────

    private void BuildLayout()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(8) };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 400));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.Controls.Add(BuildLeftPanel(), 0, 0);
        root.Controls.Add(BuildRightPanel(), 1, 0);

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_status);

        Controls.Add(statusStrip);
        Controls.Add(root);
        root.BringToFront();
    }

    private Control BuildLeftPanel()
    {
        // 1. Datos
        var data = Grid();
        AddRow(data, "Tipo de dato", _cmbType);
        AddRow(data, "Escenario", _cmbScenario);
        AddRow(data, "Cantidad (n)", _nudCount);
        AddWide(data, _btnGenerate);
        AddWide(data, _btnLoad);
        AddWide(data, new Label { Text = "O escribe los valores (separados por comas):", AutoSize = true, Padding = new Padding(0, 6, 0, 0) });
        AddWide(data, _txtManual);
        AddWide(data, _btnUseText);
        AddWide(data, _chkIgnoreCase);

        // 2. Ordenar
        var sort = Grid();
        AddWide(sort, _rbAsc);
        AddWide(sort, _rbDesc);
        AddWide(sort, _chkSteps);
        AddWide(sort, _btnSort);

        // 3. Métricas
        var metrics = Grid();
        AddRow(metrics, "Elementos (n)", _lblN);
        AddRow(metrics, "Comparaciones", _lblComparisons);
        AddRow(metrics, "Volteos (flips)", _lblFlips);
        AddRow(metrics, "Intercambios", _lblSwaps);
        AddRow(metrics, "Tiempo", _lblTime);
        AddRow(metrics, "Stopwatch", _lblTicks);
        AddRow(metrics, "Validación", _lblValid);
        AddWide(metrics, _btnExport);

        var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, AutoScroll = true };
        left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        left.Controls.Add(Group("1. Datos", data));
        left.Controls.Add(Group("2. Ordenar", sort));
        left.Controls.Add(Group("3. Resultados", metrics));
        return left;
    }

    private Control BuildRightPanel()
    {
        _grpOriginal.Controls.Add(_lstOriginal);
        _grpSorted.Controls.Add(_lstSorted);
        _grpSteps.Controls.Add(_lstSteps);

        var lists = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1 };
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        lists.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        lists.Controls.Add(_grpOriginal, 0, 0);
        lists.Controls.Add(_grpSorted, 1, 0);
        lists.Controls.Add(_grpSteps, 2, 0);

        var nav = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false };
        nav.Controls.AddRange([_btnFirst, _btnPrev, _btnPlay, _btnNext,
            new Label { Text = "Velocidad", AutoSize = true, Padding = new Padding(12, 8, 0, 0) }, _trkSpeed, _lblFrame]);

        var legend = new Label
        {
            AutoSize = true,
            Padding = new Padding(4),
            Text = "Cima de la pila = índice 0.  Amarillo: zona sin ordenar · Azul: prefijo recién volteado · Café: ya en su lugar · Línea roja: la espátula."
        };

        var visual = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        visual.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        visual.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        visual.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        visual.Controls.Add(_pancakes, 0, 0);
        visual.Controls.Add(nav, 0, 1);
        visual.Controls.Add(legend, 0, 2);

        var visualGroup = new GroupBox { Text = "Visualización: la pila de tortitas", Dock = DockStyle.Fill };
        visualGroup.Controls.Add(visual);

        var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        right.Controls.Add(lists, 0, 0);
        right.Controls.Add(visualGroup, 0, 1);
        return right;
    }

    private void WireEvents()
    {
        _btnGenerate.Click += (_, _) => GenerateData();
        _btnLoad.Click += (_, _) => LoadFile();
        _btnUseText.Click += (_, _) => UseManualText();
        _btnSort.Click += async (_, _) => await SortAsync();
        _btnExport.Click += (_, _) => ExportSorted();

        _btnFirst.Click += (_, _) => { StopAnimation(); ShowFrame(0); };
        _btnPrev.Click += (_, _) => { StopAnimation(); ShowFrame(_frameIndex - 1); };
        _btnNext.Click += (_, _) => { StopAnimation(); ShowFrame(_frameIndex + 1); };
        _btnPlay.Click += (_, _) => ToggleAnimation();
        _trkSpeed.ValueChanged += (_, _) => _timer.Interval = SpeedToInterval();
        _timer.Interval = SpeedToInterval();
        _timer.Tick += (_, _) =>
        {
            if (_frameIndex >= _frames.Count - 1) StopAnimation();
            else ShowFrame(_frameIndex + 1);
        };

        _lstSteps.SelectedIndexChanged += (_, _) =>
        {
            if (!_syncingSelection && _lstSteps.SelectedIndex >= 0 && _frames.Count > 0)
            {
                StopAnimation();
                ShowFrame(_lstSteps.SelectedIndex);
            }
        };
    }

    // ───────────────────────────── Datos ─────────────────────────────

    private DataKind SelectedKind => Kinds[_cmbType.SelectedIndex];

    private void GenerateData()
    {
        var kind = SelectedKind;
        int n = (int)_nudCount.Value;
        var scenario = (DataScenario)_cmbScenario.SelectedIndex;
        int seed = Environment.TickCount; // misma semilla ⇒ mismos datos al reordenar

        SetSource(ignoreCase => SortSessionFactory.Generate(kind, n, scenario, ignoreCase, seed),
            $"Generados {n:N0} datos de tipo {_cmbType.Text}, escenario «{_cmbScenario.Text}».");
    }

    private void LoadFile()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Cargar datos",
            Filter = "Texto o CSV (*.txt;*.csv)|*.txt;*.csv|Todos los archivos (*.*)|*.*"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        string text = File.ReadAllText(dialog.FileName);
        var kind = SelectedKind;
        SetSource(ignoreCase => SortSessionFactory.FromText(kind, text, ignoreCase),
            $"Cargado «{Path.GetFileName(dialog.FileName)}» como {_cmbType.Text}.");
    }

    private void UseManualText()
    {
        string text = _txtManual.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            MessageBox.Show(this, "Escribe primero algunos valores.", "Sin datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var kind = SelectedKind;
        SetSource(ignoreCase => SortSessionFactory.FromText(kind, text, ignoreCase),
            $"Datos escritos a mano, leídos como {_cmbType.Text}.");
    }

    private void SetSource(Func<bool, ISortSession> factory, string statusText)
    {
        try
        {
            var session = factory(_chkIgnoreCase.Checked);
            if (session.Count == 0)
            {
                MessageBox.Show(this, "No se encontró ningún valor.", "Sin datos", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            StopAnimation();
            _sessionFactory = factory;
            _session = session;
            _result = null;
            _frames.Clear();
            _lstSteps.Items.Clear();
            _lstSorted.Items.Clear();
            _grpSorted.Text = "Lista ordenada";
            FillList(_lstOriginal, _grpOriginal, "Lista original", session.OriginalValues);
            ClearMetrics(session.Count);
            _btnExport.Enabled = false;
            _pancakes.ShowMessage("Datos listos. Pulsa «Ordenar con Pancake Sort».");
            UpdateNavigation();
            _status.Text = statusText;
        }
        catch (FormatException ex)
        {
            MessageBox.Show(this, ex.Message, "Formato no válido", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    // ───────────────────────────── Ordenar ─────────────────────────────

    private async Task SortAsync()
    {
        if (_sessionFactory is null)
        {
            GenerateData();
            if (_sessionFactory is null) return;
        }

        int n = _session?.Count ?? 0;
        if (n > LargeInputWarning)
        {
            long comparisons = (long)n * (n - 1) / 2;
            var answer = MessageBox.Show(this,
                $"Pancake Sort es O(n²): con n = {n:N0} hará {comparisons:N0} comparaciones y puede tardar varios segundos (o minutos con palabras).\n\n¿Continuar?",
                "Entrada grande", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes) return;
        }

        Func<bool, ISortSession> factory = _sessionFactory;
        var direction = _rbAsc.Checked ? SortDirection.Ascending : SortDirection.Descending;
        bool recordSteps = _chkSteps.Checked;
        bool ignoreCase = _chkIgnoreCase.Checked;

        SetBusy(true);
        try
        {
            var (session, result) = await Task.Run(() =>
            {
                var s = factory(ignoreCase);
                return (s, s.Run(direction, recordSteps, MaxVisualElements));
            });

            _session = session;
            _result = result;
            FillList(_lstSorted, _grpSorted, $"Lista ordenada ({(direction == SortDirection.Ascending ? "ascendente" : "descendente")})", result.SortedValues);
            ShowMetrics(result);
            BuildFrames(session, result);
            _btnExport.Enabled = true;
            _status.Text = $"Ordenado en {result.Metrics.ElapsedMilliseconds:N3} ms con {result.Metrics.Flips:N0} volteos.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "Error al ordenar", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ShowMetrics(SessionResult result)
    {
        var m = result.Metrics;
        _lblN.Text = m.N.ToString("N0");
        _lblComparisons.Text = $"{m.Comparisons:N0}\n(teoría: {m.TheoreticalComparisons:N0})";
        _lblFlips.Text = $"{m.Flips:N0}\n(máx. 2n−3: {m.MaxFlips:N0})";
        _lblSwaps.Text = $"{m.Swaps:N0}\n(escrituras: {m.ElementWrites:N0})";
        _lblTime.Text = $"{m.ElapsedMilliseconds:N4} ms";
        _lblTicks.Text = $"{m.ElapsedTicks:N0} ticks\n({Stopwatch.Frequency:N0} ticks/s)";
        _lblValid.Text = result.IsValid ? "✔ Correcto" : "✘ No coincide";
        _lblValid.ForeColor = result.IsValid ? Color.ForestGreen : Color.Firebrick;
    }

    private void ClearMetrics(int n)
    {
        _lblN.Text = n.ToString("N0");
        foreach (var label in new[] { _lblComparisons, _lblFlips, _lblSwaps, _lblTime, _lblTicks, _lblValid })
        {
            label.Text = "—";
            label.ForeColor = SystemColors.ControlText;
        }
    }

    private void ExportSorted()
    {
        if (_result is null) return;
        using var dialog = new SaveFileDialog
        {
            Title = "Exportar lista ordenada",
            Filter = "Texto (*.txt)|*.txt|CSV (*.csv)|*.csv",
            FileName = "ordenado.txt"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        File.WriteAllLines(dialog.FileName, _result.SortedValues);
        _status.Text = $"Exportado a {dialog.FileName}";
    }

    private void SetBusy(bool busy)
    {
        UseWaitCursor = busy;
        foreach (var button in new[] { _btnGenerate, _btnLoad, _btnUseText, _btnSort })
        {
            button.Enabled = !busy;
        }

        if (busy) _status.Text = "Ordenando…";
    }

    // ───────────────────────────── Animación ─────────────────────────────

    private void BuildFrames(ISortSession session, SessionResult result)
    {
        StopAnimation();
        _frames.Clear();
        _lstSteps.BeginUpdate();
        _lstSteps.Items.Clear();

        if (result.InitialRanks.Length == 0)
        {
            _lstSteps.EndUpdate();
            _grpSteps.Text = "Volteos paso a paso";
            _pancakes.ShowMessage(session.Count > MaxVisualElements
                ? $"La animación está disponible para n ≤ {MaxVisualElements}. Este arreglo tiene {session.Count:N0} elementos;\nlas métricas y las listas sí muestran el resultado completo."
                : "Activa «Registrar volteos» y vuelve a ordenar para ver la animación.");
            UpdateNavigation();
            return;
        }

        int n = session.Count;
        _frames.Add(new Frame("0. Estado inicial", session.OriginalValues, result.InitialRanks, -1, n));
        foreach (var step in result.Steps)
        {
            _frames.Add(new Frame($"{step.Number}. {step.Description}", step.Values, step.Ranks, step.K, step.SortedFrom));
        }

        var last = _frames[^1];
        _frames.Add(new Frame($"Final: ordenado con {result.Metrics.Flips} volteos", last.Values, last.Ranks, -1, 0));

        foreach (var frame in _frames)
        {
            _lstSteps.Items.Add(frame.Title);
        }

        _lstSteps.EndUpdate();
        _grpSteps.Text = $"Volteos paso a paso ({result.Steps.Count})";
        ShowFrame(0);
    }

    private void ShowFrame(int index)
    {
        if (_frames.Count == 0) return;
        index = Math.Clamp(index, 0, _frames.Count - 1);
        _frameIndex = index;

        var frame = _frames[index];
        _pancakes.SetState(frame.Values, frame.Ranks, frame.K, frame.SortedFrom);
        _lblFrame.Text = $"Paso {index} de {_frames.Count - 1}: {frame.Title}";

        _syncingSelection = true;
        _lstSteps.SelectedIndex = index;
        _syncingSelection = false;
        UpdateNavigation();
    }

    private void ToggleAnimation()
    {
        if (_timer.Enabled)
        {
            StopAnimation();
            return;
        }

        if (_frames.Count == 0) return;
        if (_frameIndex >= _frames.Count - 1) ShowFrame(0);
        _timer.Start();
        _btnPlay.Text = "⏸ Pausa";
    }

    private void StopAnimation()
    {
        _timer.Stop();
        _btnPlay.Text = "▶ Reproducir";
    }

    private void UpdateNavigation()
    {
        bool hasFrames = _frames.Count > 0;
        _btnFirst.Enabled = hasFrames && _frameIndex > 0;
        _btnPrev.Enabled = hasFrames && _frameIndex > 0;
        _btnNext.Enabled = hasFrames && _frameIndex < _frames.Count - 1;
        _btnPlay.Enabled = hasFrames;
        if (!hasFrames) _lblFrame.Text = string.Empty;
    }

    private int SpeedToInterval() => 1600 - _trkSpeed.Value * 150; // 1450 ms (lento) … 100 ms (rápido)

    // ───────────────────────────── Utilidades ─────────────────────────────

    private static void FillList(ListBox list, GroupBox group, string title, string[] values)
    {
        int shown = Math.Min(values.Length, MaxListItems);
        var items = new object[shown];
        int width = Math.Max(2, (values.Length - 1).ToString().Length);
        for (int i = 0; i < shown; i++)
        {
            items[i] = $"[{i.ToString().PadLeft(width)}]  {values[i]}";
        }

        list.BeginUpdate();
        list.Items.Clear();
        list.Items.AddRange(items);
        list.EndUpdate();

        group.Text = values.Length > shown
            ? $"{title} · {values.Length:N0} (se muestran {shown:N0})"
            : $"{title} · {values.Length:N0}";
    }

    private static ComboBox DropDown(params string[] items)
    {
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        combo.Items.AddRange(items);
        return combo;
    }

    private static Button ActionButton(string text) => new()
    {
        Text = text,
        Anchor = AnchorStyles.Left | AnchorStyles.Right,
        Height = 34,
        FlatStyle = FlatStyle.System
    };

    private static Button NavButton(string text) => new() { Text = text, AutoSize = true, Height = 32 };

    private static Label MetricValue() => new()
    {
        Text = "—",
        AutoSize = true,
        Font = new Font("Segoe UI", 10f, FontStyle.Bold),
        Padding = new Padding(0, 4, 0, 4)
    };

    private static ListBox DataList() => new()
    {
        Dock = DockStyle.Fill,
        Font = new Font("Consolas", 10f),
        IntegralHeight = false,
        HorizontalScrollbar = true
    };

    private static TableLayoutPanel Grid()
    {
        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        return grid;
    }

    private static void AddRow(TableLayoutPanel grid, string caption, Control control)
    {
        int row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(new Label { Text = caption, AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, 0, row);
        grid.Controls.Add(control, 1, row);
    }

    private static void AddWide(TableLayoutPanel grid, Control control)
    {
        int row = grid.RowCount++;
        grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.Controls.Add(control, 0, row);
        grid.SetColumnSpan(control, 2);
    }

    private static GroupBox Group(string title, Control content)
    {
        var group = new GroupBox
        {
            Text = title,
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(8, 4, 8, 8)
        };
        content.Dock = DockStyle.Top; // Top (no Fill) para que el GroupBox calcule bien su alto automático
        group.Controls.Add(content);
        return group;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}
