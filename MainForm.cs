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

    private readonly BackupManager _backups = new();
    private readonly List<SettingDefinition> _settings = SettingsCatalog.GetAll();
    private const int DetailWidth = 620;

    private readonly Dictionary<string, CheckBox> _checks = new();
    private readonly Dictionary<string, ComboBox> _combos = new();
    private readonly Dictionary<string, Label> _titles = new();
    private readonly Dictionary<string, Label> _details = new();

    private ScanResult? _scan;
    private bool _scanned;

    public MainForm()
    {
        Text = "NARAKA: BLADEPOINT — Optimizador de calidad (sin ventajas competitivas)";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1000, 700);
        Size = new Size(1120, 820);
        Font = new Font("Segoe UI", 9F);
        BackColor = SystemColors.Control;

        BuildUi();
        Log("Bienvenido. Introduce la ruta de instalación del juego y pulsa 'Escanear'.", Color.DarkSlateBlue);
        Log("Solo se modifican ajustes gráficos, de audio y de boot.config. Claves competitivas protegidas.", Color.ForestGreen);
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

        // Fila 0: ruta.
        var pathPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = false, WrapContents = false };
        pathPanel.Controls.Add(new Label { Text = "Ruta de instalación:", AutoSize = true, Padding = new Padding(0, 10, 6, 0) });
        _pathBox.Width = 560;
        _pathBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _pathBox.Text = GameScanner.SuggestInstallPath();
        _pathBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) Scan(); };
        pathPanel.Controls.Add(_pathBox);
        _browseButton.Text = "Examinar…";
        _browseButton.Width = 92;
        _browseButton.Click += Browse_Click;
        pathPanel.Controls.Add(_browseButton);
        _scanButton.Text = "Escanear";
        _scanButton.Width = 92;
        _scanButton.Click += (_, _) => Scan();
        pathPanel.Controls.Add(_scanButton);
        root.Controls.Add(pathPanel, 0, 0);

        // Fila 1: estructura detectada.
        var structureGroup = new GroupBox
        {
            Text = "Estructura detectada",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };
        var structureLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        structureLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        structureLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        structureLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _statusLabel.Text = "Sin escanear.";
        _layoutLabel.Text = "Diseño: —";
        structureLayout.Controls.Add(_statusLabel, 0, 0);
        structureLayout.Controls.Add(_layoutLabel, 0, 1);

        _filesGrid.Dock = DockStyle.Fill;
        _filesGrid.ReadOnly = true;
        _filesGrid.AllowUserToAddRows = false;
        _filesGrid.AllowUserToDeleteRows = false;
        _filesGrid.RowHeadersVisible = false;
        _filesGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _filesGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _filesGrid.Columns.Add("Role", "Rol");
        _filesGrid.Columns.Add("Path", "Archivo detectado");
        _filesGrid.Columns.Add("Length", "Tamaño");
        _filesGrid.Columns.Add("Date", "Modificado");
        _filesGrid.Columns[1].FillWeight = 70;
        structureLayout.Controls.Add(_filesGrid, 0, 2);
        structureGroup.Controls.Add(structureLayout);
        root.Controls.Add(structureGroup, 0, 1);

        // Fila 2: optimizaciones.
        var settingsGroup = new GroupBox
        {
            Text = "Optimizaciones (calidad visual, audio y motor)",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };
        _settingsPanel.Dock = DockStyle.Fill;
        _settingsPanel.AutoScroll = true;
        BuildSettingsRows();
        settingsGroup.Controls.Add(_settingsPanel);
        root.Controls.Add(settingsGroup, 0, 2);

        // Fila 3: acciones.
        var actionsPanel = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false };
        _previewButton.Text = "Ver cambios";
        _previewButton.Width = 120;
        _previewButton.Click += (_, _) => BuildPlan(previewOnly: true);
        _applyButton.Text = "Aplicar optimizaciones";
        _applyButton.Width = 180;
        _applyButton.Click += Apply_Click;
        _restoreButton.Text = "Restaurar copia…";
        _restoreButton.Width = 140;
        _restoreButton.Click += Restore_Click;
        _openBackupsButton.Text = "Abrir backups";
        _openBackupsButton.Width = 120;
        _openBackupsButton.Click += OpenBackups_Click;
        actionsPanel.Controls.Add(_previewButton);
        actionsPanel.Controls.Add(_applyButton);
        actionsPanel.Controls.Add(_restoreButton);
        actionsPanel.Controls.Add(_openBackupsButton);
        root.Controls.Add(actionsPanel, 0, 3);

        // Fila 4: registro.
        var logGroup = new GroupBox { Text = "Registro", Dock = DockStyle.Fill, Padding = new Padding(8) };
        _logBox.Dock = DockStyle.Fill;
        _logBox.ReadOnly = true;
        _logBox.BackColor = Color.White;
        _logBox.Font = new Font("Consolas", 9F);
        logGroup.Controls.Add(_logBox);
        root.Controls.Add(logGroup, 0, 4);

        // Fila 5: aviso de seguridad.
        root.Controls.Add(new Label
        {
            Dock = DockStyle.Fill,
            ForeColor = Color.ForestGreen,
            Text = "Límites: no se tocan física de personajes, upscalers, Reflex/Anti-Lag, FPS ni red. " +
                   "boot.config: solo claves existentes. Cada aplicación crea una copia restaurable.",
            TextAlign = ContentAlignment.MiddleLeft
        }, 0, 5);

        SetControlsEnabled(false);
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
            var check = new CheckBox
            {
                AutoSize = true,
                Text = string.Empty,
                Tag = setting.Id
            };
            _checks[setting.Id] = check;
            _settingsPanel.Controls.Add(check);

            var title = new Label
            {
                Size = new Size(430, 20),
                Text = setting.Title,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            _titles[setting.Id] = title;
            _settingsPanel.Controls.Add(title);

            var detail = new Label
            {
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.DimGray
            };
            SetDetailText(detail, setting.Explanation);
            _details[setting.Id] = detail;
            _settingsPanel.Controls.Add(detail);

            if (setting.IsOptionalValue)
            {
                var combo = new ComboBox
                {
                    Size = new Size(220, 24),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Enabled = false,
                    Tag = setting.Id
                };
                combo.Items.AddRange(setting.ValueOptions);
                combo.SelectedIndex = setting.DefaultOptionIndex;
                combo.SelectedIndexChanged += (_, _) => LogOptionChanged(setting);
                _combos[setting.Id] = combo;
                _settingsPanel.Controls.Add(combo);
            }

            check.CheckedChanged += (_, _) =>
            {
                if (_combos.TryGetValue(setting.Id, out var combo))
                {
                    combo.Enabled = check.Checked && _scanned;
                }
            };
        }

        RelayoutSettings();
    }

    /// <summary>
    /// Ajusta la altura de la etiqueta al texto real para que ninguna descripción quede cortada.
    /// </summary>
    private static void SetDetailText(Label label, string text)
    {
        label.Text = text;
        var measured = TextRenderer.MeasureText(
            text, label.Font, new Size(DetailWidth - 4, int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding | TextFormatFlags.ExpandTabs);
        label.Size = new Size(DetailWidth, measured.Height + 4);
    }

    /// <summary>
    /// Recoloca las filas después de cualquier cambio de texto; cada fila usa la altura que necesita.
    /// </summary>
    private void RelayoutSettings()
    {
        var y = 4;
        foreach (var setting in _settings)
        {
            var rowHeight = 56;

            if (_checks.TryGetValue(setting.Id, out var check))
            {
                check.Location = new Point(6, y + 2);
            }

            if (_titles.TryGetValue(setting.Id, out var title))
            {
                title.Location = new Point(30, y);
                rowHeight = Math.Max(rowHeight, title.Height + 4);
            }

            if (_details.TryGetValue(setting.Id, out var detail))
            {
                detail.Location = new Point(30, y + 20);
                rowHeight = Math.Max(rowHeight, 20 + detail.Height + 6);
            }

            if (_combos.TryGetValue(setting.Id, out var combo))
            {
                combo.Location = new Point(672, y + 4);
                rowHeight = Math.Max(rowHeight, combo.Height + 8);
            }

            y += rowHeight + 8;
        }
    }

    private void Browse_Click(object? sender, EventArgs e)
    {
        using var dialog = new FolderBrowserDialog
        {
            Description = "Selecciona la carpeta raíz de NARAKA: BLADEPOINT",
            ShowNewFolderButton = false
        };

        if (!string.IsNullOrWhiteSpace(_pathBox.Text) && Directory.Exists(_pathBox.Text))
        {
            dialog.InitialDirectory = _pathBox.Text;
        }

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _pathBox.Text = dialog.SelectedPath;
            Scan();
        }
    }

    private void Scan()
    {
        try
        {
            _scan = GameScanner.Scan(_pathBox.Text);
            _filesGrid.Rows.Clear();

            foreach (var file in _scan.Files)
            {
                _filesGrid.Rows.Add(
                    RoleName(file.Role),
                    file.Path,
                    $"{file.Length / 1024.0:0.0} KB",
                    file.LastWriteTime.ToString("yyyy-MM-dd HH:mm"));
            }

            _statusLabel.Text = _scan.IsNarakaInstall
                ? $"Juego reconocido: {_scan.Root}"
                : "No se reconoce esta ruta como una instalación del juego.";
            _layoutLabel.Text = $"Diseño: {SettingsCatalog.LayoutName(_scan.Layout)}" +
                                (string.IsNullOrEmpty(_scan.DataFolder) ? "" : $"  |  Datos: {_scan.DataFolder}");

            _scanned = _scan.IsNarakaInstall;
            SetControlsEnabled(_scanned);
            UpdateDetails();

            if (_scan.Files.Count == 0)
            {
                Log("No se encontraron archivos configurables.", Color.OrangeRed);
            }
            else
            {
                Log($"Escaneo completado: {_scan.Files.Count} archivo(s) configurable(s) localizado(s).", Color.ForestGreen);
            }

            foreach (var warning in _scan.Warnings)
            {
                Log("Aviso: " + warning, Color.OrangeRed);
            }
        }
        catch (Exception ex)
        {
            Log("Error al escanear: " + ex.Message, Color.Red);
        }
    }

    private void UpdateDetails()
    {
        foreach (var setting in _settings)
        {
            var detail = _details[setting.Id];
            if (_scan is null || !_scanned)
            {
                SetDetailText(detail, setting.Explanation);
                continue;
            }

            var path = _scan.GetPath(setting.Role);
            if (path is null)
            {
                SetDetailText(detail, setting.Explanation + "  [archivo no encontrado]");
                continue;
            }

            try
            {
                var text = File.ReadAllText(path);
                var values = setting.Actions.Select(a => $"{a.Key} = {ReadValueText(text, a, setting.Role)}");
                SetDetailText(detail, setting.Explanation + "  |  Actual: " + string.Join(", ", values));
            }
            catch (Exception ex)
            {
                SetDetailText(detail, setting.Explanation + "  [no se pudo leer: " + ex.Message + "]");
            }
        }

        RelayoutSettings();
    }

    private void LogOptionChanged(SettingDefinition setting)
    {
        if (!_checks.TryGetValue(setting.Id, out var check) || !check.Checked)
        {
            return;
        }

        if (_combos.TryGetValue(setting.Id, out var combo))
        {
            Log($"{setting.Title}: {combo.SelectedItem}");
        }
    }

    private void Apply_Click(object? sender, EventArgs e)
    {
        var plan = BuildPlan(previewOnly: false);
        if (plan is null || plan.Contents.Count == 0)
        {
            return;
        }

        var message = $"Se van a modificar {plan.Changes.Count} valor(es) en {plan.Contents.Count} archivo(s).\n\n" +
                      string.Join("\n", plan.Changes.Select(c => $"• {c.Key}: {c.OldValue} → {c.NewValue}")) +
                      "\n\nSe creará una copia de seguridad antes de escribir. ¿Continuar?";

        if (MessageBox.Show(this, message, "Confirmar optimización",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            Log("Aplicación cancelada.", Color.OrangeRed);
            return;
        }

        try
        {
            var originalValues = plan.Changes.ToDictionary(
                c => c.FilePath + "|" + c.Key,
                c => c.OldValue,
                StringComparer.OrdinalIgnoreCase);

            var entry = _backups.CreateBackup("Optimización aplicada", plan.Contents.Keys, originalValues);
            Log($"Copia de seguridad creada: {entry.Id}", Color.DarkSlateBlue);

            foreach (var (path, content) in plan.Contents)
            {
                WriteFileAtomic(path, content);
                Log($"Escrito: {path}", Color.ForestGreen);
            }

            Log("Cambios aplicados. Reinicia el juego para que los ajustes surtan efecto.", Color.ForestGreen);
            UpdateDetails();
        }
        catch (Exception ex)
        {
            Log("Error al aplicar: " + ex.Message, Color.Red);
        }
    }

    private void Restore_Click(object? sender, EventArgs e)
    {
        var backups = _backups.GetBackups();
        if (backups.Count == 0)
        {
            MessageBox.Show(this, "No hay copias de seguridad disponibles.", "Restaurar",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var dialog = new Form
        {
            Text = "Selecciona una copia de seguridad",
            Size = new Size(640, 360),
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MinimizeBox = false,
            MaximizeBox = false
        };

        var list = new ListBox { Dock = DockStyle.Fill, DisplayMember = "Display" };
        var items = backups.Select(b => new BackupListItem(b)).ToList();
        list.Items.AddRange(items.Cast<object>().ToArray());
        if (items.Count > 0)
        {
            list.SelectedIndex = 0;
        }

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 44, FlowDirection = FlowDirection.RightToLeft };
        var ok = new Button { Text = "Restaurar", Width = 110, DialogResult = DialogResult.OK };
        var cancel = new Button { Text = "Cancelar", Width = 90, DialogResult = DialogResult.Cancel };
        var delete = new Button { Text = "Eliminar copia", Width = 130 };
        delete.Click += (_, _) =>
        {
            if (list.SelectedItem is not BackupListItem item)
            {
                return;
            }

            _backups.DeleteBackup(item.Entry.Id);
            items.Remove(item);
            list.Items.Remove(item);
            if (items.Count > 0)
            {
                list.SelectedIndex = 0;
            }
        };
        buttons.Controls.Add(cancel);
        buttons.Controls.Add(ok);
        buttons.Controls.Add(delete);
        dialog.Controls.Add(list);
        dialog.Controls.Add(buttons);
        dialog.AcceptButton = ok;
        dialog.CancelButton = cancel;

        if (dialog.ShowDialog(this) != DialogResult.OK || list.SelectedItem is not BackupListItem selected)
        {
            return;
        }

        try
        {
            var count = _backups.Restore(selected.Entry);
            Log($"Restauradas {count} copia(s) de {selected.Entry.Id}. Reinicia el juego.", Color.ForestGreen);
            UpdateDetails();
        }
        catch (Exception ex)
        {
            Log("Error al restaurar: " + ex.Message, Color.Red);
        }
    }

    private void OpenBackups_Click(object? sender, EventArgs e)
    {
        try
        {
            System.Diagnostics.Process.Start("explorer.exe", _backups.BackupFolder);
        }
        catch (Exception ex)
        {
            Log("No se pudo abrir la carpeta: " + ex.Message, Color.Red);
        }
    }

    private Plan? BuildPlan(bool previewOnly)
    {
        if (!_scanned || _scan is null)
        {
            Log("Primero escanea una instalación válida.", Color.OrangeRed);
            return null;
        }

        var selected = _settings.Where(s => _checks[s.Id].Checked).ToList();
        if (selected.Count == 0)
        {
            Log("No hay optimizaciones seleccionadas.", Color.OrangeRed);
            return null;
        }

        var contents = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var changes = new List<PlannedChange>();

        foreach (var setting in selected)
        {
            var path = _scan.GetPath(setting.Role);
            if (path is null)
            {
                Log($"Omitido '{setting.Title}': no se encontró el archivo de {setting.Role}.", Color.OrangeRed);
                continue;
            }

            try
            {
                if (!contents.TryGetValue(path, out var text))
                {
                    text = File.ReadAllText(path);
                    if (setting.Role != ConfigRole.BootConfig)
                    {
                        JsonTextEditor.EnsureValidJson(text, path);
                    }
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
                    {
                        JsonTextEditor.EnsureValidJson(updated, path);
                    }

                    var newValue = ReadValueText(updated, effective, setting.Role);
                    changes.Add(new PlannedChange(setting.Id, path, effective.Key, oldValue, newValue));
                    text = updated;
                }

                contents[path] = text;
            }
            catch (Exception ex)
            {
                Log($"Error en '{setting.Title}': {ex.Message}", Color.Red);
                return null;
            }
        }

        if (changes.Count == 0)
        {
            Log("No se generaron cambios.", Color.OrangeRed);
            return null;
        }

        foreach (var change in changes)
        {
            Log($"{change.Key}: {change.OldValue} → {change.NewValue}   [{Path.GetFileName(change.FilePath)}]");
        }

        if (previewOnly)
        {
            Log("Vista previa completada. No se ha modificado ningún archivo.", Color.DarkSlateBlue);
        }

        return new Plan(contents, changes);
    }

    private SettingAction EffectiveAction(SettingDefinition setting, SettingAction action)
    {
        if (!_combos.TryGetValue(setting.Id, out var combo))
        {
            return action;
        }

        var text = combo.SelectedItem?.ToString() ?? string.Empty;

        if (setting.Id == SettingsCatalog.BootGfxJobsSettingId)
        {
            var standard = !text.StartsWith("Desactivados", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            var native = text.StartsWith("Activados", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            var value = action.Key == "gfx-enable-native-gfx-jobs" ? native : standard;
            return action with { IntegerValue = value };
        }

        if (setting.Id == SettingsCatalog.BootThreadsSettingId || setting.Id == SettingsCatalog.BootGcSettingId)
        {
            var match = Regex.Match(text, @"(\d+)");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var value))
            {
                return action with { IntegerValue = value };
            }
        }

        if (setting.Id == SettingsCatalog.TextureResolutionSettingId && text.Length > 0 && char.IsDigit(text[0]))
        {
            return action with { IntegerValue = int.Parse(text[0].ToString(), CultureInfo.InvariantCulture) };
        }

        if (setting.Id == SettingsCatalog.AudioQualitySettingId)
        {
            var match = Regex.Match(text, @"(\d+)%");
            if (match.Success && int.TryParse(match.Groups[1].Value, out var percent))
            {
                return action with { ScaleFactor = percent / 100.0 };
            }
        }

        return action;
    }

    private static string ReadValueText(string text, SettingAction action, ConfigRole role = ConfigRole.Graphics)
    {
        if (role == ConfigRole.BootConfig)
        {
            return BootConfigEditor.ReadValue(text, action.Key) ?? "?";
        }

        switch (action.Kind)
        {
            case ActionKind.SetInteger:
                return JsonTextEditor.ReadInteger(text, action.Key)?.ToString(CultureInfo.InvariantCulture) ?? "?";

            case ActionKind.SetBoolean:
                return JsonTextEditor.ReadBoolean(text, action.Key)?.ToString().ToLowerInvariant() ?? "?";

            default:
                var numbers = JsonTextEditor.ReadNumbers(text, action.Key);
                if (numbers.Count == 0)
                {
                    return "?";
                }

                var sample = string.Join(", ", numbers.Take(3).Select(v => v.ToString("0.###", CultureInfo.InvariantCulture)));
                return numbers.Count > 3 ? $"{numbers.Count} valores ({sample}, …)" : sample;
        }
    }

    private static void WriteFileAtomic(string path, string content)
    {
        var temp = path + ".narakaopt.tmp";
        File.WriteAllText(temp, content, new UTF8Encoding(false));
        File.Copy(temp, path, overwrite: true);
        File.Delete(temp);
    }

    private void SetControlsEnabled(bool enabled)
    {
        _previewButton.Enabled = enabled;
        _applyButton.Enabled = enabled;
        _restoreButton.Enabled = true;

        foreach (var (id, check) in _checks)
        {
            check.Enabled = enabled;
            if (_combos.TryGetValue(id, out var combo))
            {
                combo.Enabled = enabled && check.Checked;
            }
        }
    }

    private static string RoleName(ConfigRole role) => role switch
    {
        ConfigRole.Graphics => "Gráficos",
        ConfigRole.Audio => "Audio",
        ConfigRole.BootConfig => "Motor (boot.config)",
        _ => "Launcher (solo lectura)"
    };

    private void Log(string message, Color? color = null)
    {
        _logBox.SelectionStart = _logBox.TextLength;
        _logBox.SelectionLength = 0;
        _logBox.SelectionColor = color ?? Color.Black;
        _logBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}{Environment.NewLine}");
        _logBox.SelectionColor = _logBox.ForeColor;
        _logBox.ScrollToCaret();
    }

    private sealed record Plan(Dictionary<string, string> Contents, List<PlannedChange> Changes);

    private sealed class BackupListItem
    {
        public BackupListItem(BackupEntry entry) => Entry = entry;
        public BackupEntry Entry { get; }
        public string Display => $"{Entry.CreatedAt:yyyy-MM-dd HH:mm:ss}  —  {Entry.Description}  ({Entry.Files.Count} archivo(s))";
        public override string ToString() => Display;
    }
}
