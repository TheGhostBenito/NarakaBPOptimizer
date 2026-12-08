using System;

using System.Collections.Generic;

using System.Drawing;

using System.Globalization;

using System.IO;

using System.Linq;

using System.Text;

using System.Text.RegularExpressions;

using System.Windows.Forms;

using NarakaOptimizer.Services;



namespace NarakaOptimizer;



internal sealed class MainForm : Form

{

    private readonly TextBox _pathBox = new();

    private readonly Button _browseButton = new();

    private readonly Button _scanButton = new();

    private readonly Label _statusLabel = new();

    private readonly Label _layoutLabel = new();

    private readonly DataGridView _filesGrid = new();

    private readonly Panel _settingsPanel = new();

    private readonly Button _previewButton = new();

    private readonly Button _applyButton = new();

    private readonly Button _restoreButton = new();

    private readonly Button _openBackupsButton = new();

    private readonly RichTextBox _logBox = new();

    private readonly ComboBox _langCombo = new();



    private GroupBox _structureGroup = null!;

    private GroupBox _settingsGroup = null!;

    private GroupBox _logGroup = null!;

    private Label _pathLabel = null!;

    private Label _footerLabel = null!;



    private readonly BackupManager _backups = new();

    private List<SettingDefinition> _settings = new();

    private const int DetailWidth = 620;



    private readonly Dictionary<string, CheckBox> _checks = new();

    private readonly Dictionary<string, ComboBox> _combos = new();

    private readonly Dictionary<string, Label> _titles = new();

    private readonly Dictionary<string, Label> _details = new();



    private ScanResult? _scan;

    private bool _scanned;



    public MainForm(string[]? args = null)

    {

        StartPosition = FormStartPosition.CenterScreen;

        MinimumSize = new Size(1000, 700);

        Size = new Size(1120, 860);

        Font = new Font("Segoe UI", 9F);

        BackColor = SystemColors.Control;



        DetectLanguageFromArgs(args);

        _settings = SettingsCatalog.GetAll();

        BuildUi();

        ApplyLanguage();



        Log(I18n.T("Bienvenido. Introduce la ruta de instalaci?n del juego y pulsa 'Escanear'.",

                   "Welcome. Enter the game install path and click 'Scan'."), Color.DarkSlateBlue);

        Log(I18n.T("Solo se modifican ajustes gr?ficos, de audio y de boot.config. Claves competitivas protegidas.",

                   "Only graphics, audio and boot.config settings are modified. Competitive keys are protected."), Color.ForestGreen);

    }



    private static void DetectLanguageFromArgs(string[]? args)

    {

        var exe = Environment.ProcessPath ?? string.Empty;

        var name = Path.GetFileNameWithoutExtension(exe);

        if (name.EndsWith("_EN", StringComparison.OrdinalIgnoreCase) || (args?.Any(a => string.Equals(a, "--lang=en", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "en", StringComparison.OrdinalIgnoreCase)) ?? false))

        {

            I18n.Current = AppLanguage.English;

            return;

        }

        if (name.EndsWith("_ES", StringComparison.OrdinalIgnoreCase) || (args?.Any(a => string.Equals(a, "--lang=es", StringComparison.OrdinalIgnoreCase) || string.Equals(a, "es", StringComparison.OrdinalIgnoreCase)) ?? false))

        {

            I18n.Current = AppLanguage.Spanish;

        }

    }



    private void BuildUi()

    {

        var root = new TableLayoutPanel

        {

            Dock = DockStyle.Fill,

            ColumnCount = 1,

            RowCount = 6,

            Padding = new Padding(12)

        };

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));

        root.RowStyles.Add(new RowStyle(SizeType.Percent, 60));

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));

        root.RowStyles.Add(new RowStyle(SizeType.Percent, 40));

        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        Controls.Add(root);



        var pathPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false };

        _pathLabel = new Label { AutoSize = true, Padding = new Padding(0, 10, 6, 0) };

        pathPanel.Controls.Add(_pathLabel);

        _pathBox.Width = 440;

        _pathBox.Text = GameScanner.SuggestInstallPath();

        _pathBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) Scan(); };

        pathPanel.Controls.Add(_pathBox);

        _browseButton.Width = 92;

        _browseButton.Click += Browse_Click;

        pathPanel.Controls.Add(_browseButton);

        _scanButton.Width = 92;

        _scanButton.Click += (_, _) => Scan();

        pathPanel.Controls.Add(_scanButton);

        pathPanel.Controls.Add(new Label { Text = "   Idioma/Language:", AutoSize = true, Padding = new Padding(10, 10, 4, 0) });

        _langCombo.DropDownStyle = ComboBoxStyle.DropDownList;

        _langCombo.Width = 110;

        _langCombo.Items.AddRange(new object[] { "Espa?ol", "English" });

        _langCombo.SelectedIndex = I18n.IsEn ? 1 : 0;

        _langCombo.SelectedIndexChanged += (_, _) =>

        {

            I18n.Current = _langCombo.SelectedIndex == 1 ? AppLanguage.English : AppLanguage.Spanish;

            ApplyLanguage();

        };

        pathPanel.Controls.Add(_langCombo);

        root.Controls.Add(pathPanel, 0, 0);



        _structureGroup = new GroupBox { Dock = DockStyle.Fill, Padding = new Padding(8) };

        var structureLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };

        structureLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

        structureLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));

        structureLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        structureLayout.Controls.Add(_statusLabel, 0, 0);

        structureLayout.Controls.Add(_layoutLabel, 0, 1);



        _filesGrid.Dock = DockStyle.Fill;

        _filesGrid.ReadOnly = true;

        _filesGrid.AllowUserToAddRows = false;

        _filesGrid.AllowUserToDeleteRows = false;

        _filesGrid.RowHeadersVisible = false;

        _filesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

        _filesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

        _filesGrid.Columns.Add("Role", "Role");

        _filesGrid.Columns.Add("Path", "Detected file");

        _filesGrid.Columns.Add("Length", "Size");

        _filesGrid.Columns.Add("Date", "Modified");

        _filesGrid.Columns[1].FillWeight = 70;

        structureLayout.Controls.Add(_filesGrid, 0, 2);

        _structureGroup.Controls.Add(structureLayout);

        root.Controls.Add(_structureGroup, 0, 1);



        _settingsGroup = new GroupBox { Dock = DockStyle.Fill, Padding = new Padding(8) };

        _settingsPanel.Dock = DockStyle.Fill;

        _settingsPanel.AutoScroll = true;

        BuildSettingsRows();

        _settingsGroup.Controls.Add(_settingsPanel);

        root.Controls.Add(_settingsGroup, 0, 2);



        var actionsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };

        _previewButton.Width = 140;

        _previewButton.Click += (_, _) => BuildPlan(previewOnly: true);

        _applyButton.Width = 180;

        _applyButton.Click += Apply_Click;

        _restoreButton.Width = 150;

        _restoreButton.Click += Restore_Click;

        _openBackupsButton.Width = 120;

        _openBackupsButton.Click += OpenBackups_Click;

        actionsPanel.Controls.Add(_previewButton);

        actionsPanel.Controls.Add(_applyButton);

        actionsPanel.Controls.Add(_restoreButton);

        actionsPanel.Controls.Add(_openBackupsButton);

        root.Controls.Add(actionsPanel, 0, 3);



        _logGroup = new GroupBox { Dock = DockStyle.Fill, Padding = new Padding(8) };

        _logBox.Dock = DockStyle.Fill;

        _logBox.ReadOnly = true;

        _logBox.BackColor = Color.White;

        _logBox.Font = new Font("Consolas", 9F);

        _logGroup.Controls.Add(_logBox);

        root.Controls.Add(_logGroup, 0, 4);



        _footerLabel = new Label { Dock = DockStyle.Fill, ForeColor = Color.ForestGreen, TextAlign = ContentAlignment.MiddleLeft };

        root.Controls.Add(_footerLabel, 0, 5);



        SetControlsEnabled(false);

    }



    private void ApplyLanguage()

    {

        Text = I18n.T("NARAKA: BLADEPOINT ? Optimizador de calidad (sin ventajas competitivas)",

                      "NARAKA: BLADEPOINT ? Quality optimizer (no competitive advantages)");

        _pathLabel.Text = I18n.T("Ruta de instalaci?n:", "Install path:");

        _browseButton.Text = I18n.T("Examinar?", "Browse?");

        _scanButton.Text = I18n.T("Escanear", "Scan");

        _structureGroup.Text = I18n.T("Estructura detectada", "Detected structure");

        _settingsGroup.Text = I18n.T("Optimizaciones (calidad visual, audio y motor)", "Optimizations (visual quality, audio and engine)");

        _previewButton.Text = I18n.T("Ver cambios", "Preview changes");

        _applyButton.Text = I18n.T("Aplicar optimizaciones", "Apply optimizations");

        _restoreButton.Text = I18n.T("Restaurar copia?", "Restore backup?");

        _openBackupsButton.Text = I18n.T("Abrir backups", "Open backups");

        _logGroup.Text = I18n.T("Registro", "Log");

        _footerLabel.Text = I18n.T(

            "L?mites: no se tocan f?sica de personajes, upscalers, Reflex/Anti-Lag, FPS ni red. boot.config: solo claves existentes. Cada aplicaci?n crea una copia restaurable.",

            "Limits: no character physics, upscalers, Reflex/Anti-Lag, FPS or network. boot.config: existing keys only. Each apply creates a restorable backup.");



        if (_filesGrid.Columns.Count >= 4)

        {

            _filesGrid.Columns[0].HeaderText = I18n.T("Rol", "Role");

            _filesGrid.Columns[1].HeaderText = I18n.T("Archivo detectado", "Detected file");

            _filesGrid.Columns[2].HeaderText = I18n.T("Tama?o", "Size");

            _filesGrid.Columns[3].HeaderText = I18n.T("Modificado", "Modified");

        }



        if (!_scanned)

        {

            _statusLabel.Text = I18n.T("Sin escanear.", "Not scanned.");

            _layoutLabel.Text = I18n.T("Dise?o: ?", "Layout: ?");

        }

        else if (_scan is not null)

        {

            _statusLabel.Text = _scan.IsNarakaInstall

                ? I18n.T("Instalaci?n de NARAKA: BLADEPOINT reconocida.", "NARAKA: BLADEPOINT installation recognized.")

                : I18n.T("No se reconoce esta ruta como una instalaci?n de Naraka.", "This path is not recognized as a Naraka installation.");

            _layoutLabel.Text = I18n.T($"Dise?o: {SettingsCatalog.LayoutName(_scan.Layout)}", $"Layout: {SettingsCatalog.LayoutName(_scan.Layout)}") +

                (string.IsNullOrEmpty(_scan.DataFolder) ? "" : I18n.T($"  |  Datos: {_scan.DataFolder}", $"  |  Data: {_scan.DataFolder}"));

        }



        RefreshSettingsForLanguage();

        if (_scan is not null) PopulateGrid();

        UpdateDetails();

    }



    private void RefreshSettingsForLanguage()

    {

        var selected = _checks.Where(kv => kv.Value.Checked).Select(kv => kv.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var comboValues = _combos.ToDictionary(kv => kv.Key, kv => kv.Value.SelectedIndex);

        _settings = SettingsCatalog.GetAll();

        BuildSettingsRows();

        foreach (var id in selected)

        {

            if (_checks.TryGetValue(id, out var cb)) cb.Checked = true;

        }

        foreach (var kv in comboValues)

        {

            if (_combos.TryGetValue(kv.Key, out var combo) && kv.Value >= 0 && kv.Value < combo.Items.Count)

                combo.SelectedIndex = kv.Value;

        }

        // reapply enabled state

        foreach (var id in _checks.Keys)

        {

            if (_combos.TryGetValue(id, out var combo)) combo.Enabled = _checks[id].Checked && _scanned;

        }

    }


    private void BuildSettingsRows()
    {
        _settingsPanel.Controls.Clear();
        _checks.Clear();
        _combos.Clear();
        _titles.Clear();
        _details.Clear();

        foreach (var setting in _settings)
        {
            var check = new CheckBox { AutoSize = true, Text = string.Empty, Tag = setting.Id };
            _checks[setting.Id] = check;
            _settingsPanel.Controls.Add(check);

            var title = new Label { Size = new Size(430, 20), Text = setting.Title, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };
            _titles[setting.Id] = title;
            _settingsPanel.Controls.Add(title);

            var detail = new Label { Font = new Font("Segoe UI", 9F), ForeColor = Color.DimGray };
            SetDetailText(detail, setting.Explanation);
            _details[setting.Id] = detail;
            _settingsPanel.Controls.Add(detail);

            if (setting.IsOptionalValue)
            {
                var combo = new ComboBox { Size = new Size(220, 24), DropDownStyle = ComboBoxStyle.DropDownList, Enabled = false, Tag = setting.Id };
                combo.Items.AddRange(setting.ValueOptions);
                combo.SelectedIndex = Math.Clamp(setting.DefaultOptionIndex, 0, Math.Max(0, setting.ValueOptions.Length - 1));
                combo.SelectedIndexChanged += (_, _) => LogOptionChanged(setting);
                _combos[setting.Id] = combo;
                _settingsPanel.Controls.Add(combo);
            }

            check.CheckedChanged += (_, _) =>
            {
                if (_combos.TryGetValue(setting.Id, out var combo))
                    combo.Enabled = check.Checked && _scanned;
            };
        }

        RelayoutSettings();
    }

    private static void SetDetailText(Label label, string text)
    {
        label.Text = text;
        var measured = TextRenderer.MeasureText(
            text, label.Font, new Size(DetailWidth - 4, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.ExpandTabs);
        label.Size = new Size(DetailWidth, measured.Height + 4);
    }

    private void RelayoutSettings()
    {
        var y = 4;
        foreach (var setting in _settings)
        {
            var rowHeight = 56;
            if (_checks.TryGetValue(setting.Id, out var check)) check.Location = new Point(6, y + 2);
            if (_titles.TryGetValue(setting.Id, out var title)) { title.Location = new Point(30, y); rowHeight = Math.Max(rowHeight, title.Height + 4); }
            if (_details.TryGetValue(setting.Id, out var detail)) { detail.Location = new Point(30, y + 20); rowHeight = Math.Max(rowHeight, 20 + detail.Height + 6); }
            if (_combos.TryGetValue(setting.Id, out var combo)) { combo.Location = new Point(672, y + 4); rowHeight = Math.Max(rowHeight, combo.Height + 8); }
            y += rowHeight + 8;
        }
    }

    private void Browse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = I18n.T("Selecciona la carpeta ra?z de NARAKA: BLADEPOINT", "Select the NARAKA: BLADEPOINT root folder"),
            ShowNewFolderButton = false
        };
        if (!string.IsNullOrWhiteSpace(_pathBox.Text) && Directory.Exists(_pathBox.Text))
            dialog.InitialDirectory = _pathBox.Text;
        if (dialog.ShowDialog(this) == DialogResult.OK)
            _pathBox.Text = dialog.SelectedPath;
    }

    private void Scan()
    {
        try
        {
            _scan = GameScanner.Scan(_pathBox.Text);
            _scanned = _scan.IsNarakaInstall && _scan.Files.Count > 0;

            _statusLabel.Text = _scan.IsNarakaInstall
                ? I18n.T("Instalaci?n de NARAKA: BLADEPOINT reconocida.", "NARAKA: BLADEPOINT installation recognized.")
                : I18n.T("No se reconoce esta ruta como una instalaci?n de Naraka.", "This path is not recognized as a Naraka installation.");
            _layoutLabel.Text = I18n.T($"Dise?o: {SettingsCatalog.LayoutName(_scan.Layout)}", $"Layout: {SettingsCatalog.LayoutName(_scan.Layout)}") +
                (string.IsNullOrEmpty(_scan.DataFolder) ? "" : I18n.T($"  |  Datos: {_scan.DataFolder}", $"  |  Data: {_scan.DataFolder}"));

            PopulateGrid();
            UpdateDetails();
            SetControlsEnabled(_scanned);

            Log(_scan.IsNarakaInstall
                ? I18n.T($"Escaneo completado. {_scan.Files.Count} archivo(s) de configuraci?n localizado(s).",
                         $"Scan complete. {_scan.Files.Count} config file(s) located.")
                : I18n.T("Escaneo completado sin identificar una instalaci?n v?lida.", "Scan completed without identifying a valid installation."),
                _scanned ? Color.DarkSlateBlue : Color.OrangeRed);

            if (_scanned)
            {
                Log(I18n.T("Valores actuales le?dos (comentario):", "Current values read (comment):"), Color.DarkSlateBlue);
                LogCurrentValues();
            }

            foreach (var warning in _scan.Warnings)
                Log(I18n.T("Aviso: ", "Warning: ") + warning, Color.OrangeRed);

            if (_scan.Files.Count == 0)
                Log(I18n.T("No se encontr? ning?n archivo de configuraci?n modificable.", "No modifiable config file was found."), Color.OrangeRed);
        }
        catch (Exception ex)
        {
            Log(I18n.T("Error al escanear: ", "Scan error: ") + ex.Message, Color.Red);
        }
    }

    private void PopulateGrid()
    {
        _filesGrid.Rows.Clear();
        if (_scan is null) return;
        foreach (var file in _scan.Files)
        {
            _filesGrid.Rows.Add(SettingsCatalog.RoleName(file.Role), file.Path, $"{file.Length / 1024.0:0.#} KB", file.LastWriteTime.ToString("g"));
        }
    }

    private void UpdateDetails()
    {
        foreach (var setting in _settings)
        {
            if (!_details.TryGetValue(setting.Id, out var detail)) continue;
            if (_scan is null || !_scanned)
            {
                SetDetailText(detail, setting.Explanation);
                continue;
            }

            var path = _scan.GetPath(setting.Role);
            if (path is null)
            {
                SetDetailText(detail, setting.Explanation + I18n.T("  [archivo no encontrado]", "  [file not found]"));
                continue;
            }

            try
            {
                var text = File.ReadAllText(path);
                var values = setting.Actions.Select(a => $"{a.Key} = {ReadValueText(text, a, setting.Role)}");
                var currentLine = I18n.T("  |  Actual: ", "  |  Current: ") + string.Join(", ", values);
                SetDetailText(detail, setting.Explanation + currentLine);
            }
            catch (Exception ex)
            {
                SetDetailText(detail, setting.Explanation + I18n.T("  [no se pudo leer: ", "  [could not read: ") + ex.Message + "]");
            }
        }

        RelayoutSettings();
    }

    private void LogCurrentValues()
    {
        if (_scan is null) return;
        foreach (var setting in _settings)
        {
            var path = _scan.GetPath(setting.Role);
            if (path is null) continue;
            try
            {
                var text = File.ReadAllText(path);
                var values = string.Join(", ", setting.Actions.Select(a => $"{a.Key}={ReadValueText(text, a, setting.Role)}"));
                Log($"  [{SettingsCatalog.RoleName(setting.Role)}] {setting.Title}: {values}", Color.DimGray);
            }
            catch (Exception ex)
            {
                Log($"  [{SettingsCatalog.RoleName(setting.Role)}] {setting.Title}: {I18n.T("no se pudo leer", "could not read")} ({ex.Message})", Color.OrangeRed);
            }
        }
    }

    private void LogOptionChanged(SettingDefinition setting)
    {
        if (!_checks.TryGetValue(setting.Id, out var check) || !check.Checked) return;
        if (_combos.TryGetValue(setting.Id, out var combo))
            Log($"{setting.Title}: {combo.SelectedItem}");
    }

    private void Apply_Click(object? sender, EventArgs e)
    {
        try
        {
            var plan = BuildPlan(previewOnly: false);
            if (plan is null) return;

            if (plan.Changes.Count == 0)
            {
                Log(I18n.T("No hay cambios que aplicar (ya est?n en el valor objetivo).", "No changes to apply (already at target values)."), Color.OrangeRed);
                return;
            }

            var confirm = MessageBox.Show(this,
                I18n.T($"Se van a modificar {plan.Changes.Count} valor(es) en {plan.Contents.Count} archivo(s).\n\nSe crear? una copia de seguridad antes de escribir.\n\n?Continuar?",
                       $"About to modify {plan.Changes.Count} value(s) in {plan.Contents.Count} file(s).\n\nA backup will be created before writing.\n\nContinue?"),
                I18n.T("Confirmar optimizaci?n", "Confirm optimization"),
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            var originalValues = plan.Changes.ToDictionary(c => c.FilePath + "|" + c.Key, c => c.OldValue, StringComparer.OrdinalIgnoreCase);
            var entry = _backups.CreateBackup(I18n.T("Optimizaci?n aplicada", "Optimization applied"), plan.Contents.Keys, originalValues);
            Log(I18n.T($"Copia de seguridad creada: {entry.Id}", $"Backup created: {entry.Id}"), Color.DarkSlateBlue);

            foreach (var (path, content) in plan.Contents)
            {
                WriteFileAtomic(path, content);
                Log(I18n.T($"Escrito: {path}", $"Written: {path}"), Color.ForestGreen);
            }

            Log(I18n.T("Cambios aplicados. Reinicia el juego para que los ajustes surtan efecto.", "Changes applied. Restart the game for settings to take effect."), Color.ForestGreen);
            UpdateDetails();
        }
        catch (Exception ex)
        {
            Log(I18n.T("Error al aplicar: ", "Apply error: ") + ex.Message, Color.Red);
        }
    }

    private void Restore_Click(object? sender, EventArgs e)
    {
        var backups = _backups.GetBackups();
        if (backups.Count == 0)
        {
            MessageBox.Show(this, I18n.T("No hay copias de seguridad disponibles.", "No backups available."), I18n.T("Restaurar", "Restore"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var picker = new Form
        {
            Text = I18n.T("Restaurar copia de seguridad", "Restore backup"),
            StartPosition = FormStartPosition.CenterParent,
            Size = new Size(760, 360),
            MinimizeBox = false,
            MaximizeBox = false,
            Font = new Font("Segoe UI", 9F)
        };

        var list = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, MultiSelect = false };
        list.Columns.Add(I18n.T("Fecha", "Date"), 170);
        list.Columns.Add(I18n.T("Descripci?n", "Description"), 220);
        list.Columns.Add(I18n.T("Archivos", "Files"), 320);

        foreach (var backup in backups)
        {
            var item = new ListViewItem(backup.CreatedAt.ToString("g")) { Tag = backup };
            item.SubItems.Add(backup.Description);
            item.SubItems.Add(string.Join("; ", backup.Files.Keys.Select(Path.GetFileName)));
            list.Items.Add(item);
        }
        if (list.Items.Count > 0) list.Items[0].Selected = true;

        var panel = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft };
        var cancel = new Button { Text = I18n.T("Cancelar", "Cancel"), DialogResult = DialogResult.Cancel, Width = 100 };
        var ok = new Button { Text = I18n.T("Restaurar", "Restore"), DialogResult = DialogResult.OK, Width = 100 };
        panel.Controls.Add(cancel);
        panel.Controls.Add(ok);
        picker.Controls.Add(list);
        picker.Controls.Add(panel);
        picker.AcceptButton = ok;
        picker.CancelButton = cancel;

        if (picker.ShowDialog(this) != DialogResult.OK || list.SelectedItems.Count == 0) return;
        var selected = (BackupEntry)list.SelectedItems[0].Tag!;

        try
        {
            _backups.Restore(selected);
            Log(I18n.T($"Copia restaurada: {selected.Id} ({selected.CreatedAt:g})", $"Backup restored: {selected.Id} ({selected.CreatedAt:g})"), Color.ForestGreen);
            UpdateDetails();
        }
        catch (Exception ex)
        {
            Log(I18n.T("Error al restaurar: ", "Restore error: ") + ex.Message, Color.Red);
        }
    }

    private void OpenBackups_Click(object? sender, EventArgs e)
    {
        try
        {
            Directory.CreateDirectory(_backups.BackupFolder);
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = _backups.BackupFolder,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            Log(I18n.T("No se pudo abrir la carpeta de backups: ", "Could not open backups folder: ") + ex.Message, Color.Red);
        }
    }

    private PlanResult? BuildPlan(bool previewOnly)
    {
        if (_scan is null || !_scanned)
        {
            Log(I18n.T("Primero escanea una instalaci?n v?lida.", "Scan a valid installation first."), Color.OrangeRed);
            return null;
        }

        var selected = _settings.Where(s => _checks.TryGetValue(s.Id, out var c) && c.Checked).ToList();
        if (selected.Count == 0)
        {
            Log(I18n.T("No hay optimizaciones seleccionadas.", "No optimizations selected."), Color.OrangeRed);
            return null;
        }

        var contents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var changes = new List<PlannedChange>();

        foreach (var setting in selected)
        {
            var path = _scan.GetPath(setting.Role);
            if (path is null)
            {
                Log(I18n.T($"Omitido '{setting.Title}': no se encontr? el archivo de {setting.Role}.",
                           $"Skipped '{setting.Title}': file for {SettingsCatalog.RoleName(setting.Role)} not found."), Color.OrangeRed);
                continue;
            }

            try
            {
                if (!contents.TryGetValue(path, out var text))
                {
                    text = File.ReadAllText(path);
                    if (setting.Role != ConfigRole.BootConfig)
                        JsonTextEditor.EnsureValidJson(text, path);
                }

                foreach (var action in setting.Actions)
                {
                    var effective = EffectiveAction(setting, action);
                    var oldValue = ReadValueText(text, effective, setting.Role);
                    var updated = setting.Role == ConfigRole.BootConfig
                        ? BootConfigEditor.SetValue(text, effective.Key, effective.IntegerValue.ToString(CultureInfo.InvariantCulture))
                        : effective.Kind switch
                        {
                            ActionKind.SetInteger => JsonTextEditor.SetInteger(text, effective.Key, effective.IntegerValue),
                            ActionKind.SetBoolean => JsonTextEditor.SetBoolean(text, effective.Key, effective.BooleanValue),
                            ActionKind.ScaleNumbers => JsonTextEditor.ScaleNumbers(text, effective.Key, effective.ScaleFactor),
                            _ => text
                        };

                    if (setting.Role != ConfigRole.BootConfig)
                        JsonTextEditor.EnsureValidJson(updated, path);

                    var newValue = ReadValueText(updated, effective, setting.Role);
                    if (!string.Equals(oldValue, newValue, StringComparison.Ordinal))
                    {
                        changes.Add(new PlannedChange(setting.Id, path, effective.Key, oldValue, newValue));
                        Log($"{Path.GetFileName(path)} :: {effective.Key}: {oldValue} -> {newValue}", Color.DimGray);
                    }
                    else
                    {
                        Log($"{Path.GetFileName(path)} :: {effective.Key}: {I18n.T("sin cambio", "no change")} ({oldValue})", Color.Gray);
                    }

                    contents[path] = updated;
                    text = updated;
                }
            }
            catch (Exception ex)
            {
                Log(I18n.T($"Error preparando '{setting.Title}': {ex.Message}", $"Error preparing '{setting.Title}': {ex.Message}"), Color.Red);
            }
        }

        if (previewOnly)
        {
            Log(changes.Count == 0
                ? I18n.T("Vista previa: no hay cambios pendientes.", "Preview: no pending changes.")
                : I18n.T($"Vista previa: {changes.Count} cambio(s) listos para aplicar.", $"Preview: {changes.Count} change(s) ready to apply."),
                changes.Count == 0 ? Color.OrangeRed : Color.DarkSlateBlue);
        }

        return new PlanResult(changes, contents);
    }

    private SettingAction EffectiveAction(SettingDefinition setting, SettingAction action)
    {
        if (!_combos.TryGetValue(setting.Id, out var combo)) return action;
        var text = combo.SelectedItem?.ToString() ?? string.Empty;

        if (setting.Id == SettingsCatalog.BootGfxJobsSettingId)
        {
            var standard = !text.StartsWith(I18n.T("Desactivados", "Disabled"), StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            var native = text.StartsWith(I18n.T("Activados", "Enabled"), StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            var value = action.Key == "gfx-enable-native-gfx-jobs" ? native : standard;
            return action with { IntegerValue = value };
        }

        if (setting.Id == SettingsCatalog.BootThreadsSettingId || setting.Id == SettingsCatalog.BootGcSettingId)
        {
            var match = Regex.Match(text, @"(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var value))
                return action with { IntegerValue = value };
        }

        if (setting.Id == SettingsCatalog.TextureResolutionSettingId && text.Length > 0 && char.IsDigit(text[0]))
        {
            return action with { IntegerValue = text[0] - '0' };
        }

        if (setting.Id == SettingsCatalog.AudioQualitySettingId)
        {
            var match = Regex.Match(text, @"(\d+)%");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var percent))
                return action with { ScaleFactor = percent / 100.0 };
        }

        return action;
    }

    private static string ReadValueText(string text, SettingAction action, ConfigRole role = ConfigRole.Graphics)
    {
        if (role == ConfigRole.BootConfig)
            return BootConfigEditor.ReadValue(text, action.Key) ?? "?";

        switch (action.Kind)
        {
            case ActionKind.SetInteger:
                return JsonTextEditor.ReadInteger(text, action.Key)?.ToString(CultureInfo.InvariantCulture) ?? "?";
            case ActionKind.SetBoolean:
                return JsonTextEditor.ReadBoolean(text, action.Key)?.ToString().ToLowerInvariant() ?? "?";
            default:
                var numbers = JsonTextEditor.ReadNumbers(text, action.Key);
                if (numbers.Count == 0) return "?";
                var sample = string.Join(", ", numbers.Take(3).Select(v => v.ToString("0.###", CultureInfo.InvariantCulture)));
                return numbers.Count > 3 ? sample + ", ..." : sample;
        }
    }

    private void SetControlsEnabled(bool enabled)
    {
        _previewButton.Enabled = enabled;
        _applyButton.Enabled = enabled;

        foreach (var (id, check) in _checks)
        {
            check.Enabled = enabled;
            if (_combos.TryGetValue(id, out var combo))
                combo.Enabled = enabled && check.Checked;
        }
    }

    private static void WriteFileAtomic(string path, string content)
    {
        var directory = Path.GetDirectoryName(path) ?? throw new InvalidOperationException(I18n.T("Ruta inv?lida.", "Invalid path."));
        Directory.CreateDirectory(directory);
        var temp = path + ".narakaopt.tmp";
        File.WriteAllText(temp, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Copy(temp, path, overwrite: true);
        File.Delete(temp);
    }

    private void Log(string message, Color? color = null)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.SelectionLength = 0;
        _logBox.SelectionColor = color ?? Color.Black;
        _logBox.AppendText(line + Environment.NewLine);
        _logBox.SelectionColor = _logBox.ForeColor;
        _logBox.ScrollToCaret();
    }

    private sealed record PlanResult(List<PlannedChange> Changes, Dictionary<string, string> Contents);
}

