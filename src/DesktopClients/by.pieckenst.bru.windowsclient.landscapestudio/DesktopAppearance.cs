using System.ComponentModel;
using System.Runtime.CompilerServices;
using Microsoft.Win32;
using Krypton.Toolkit;

namespace by.pieckenst.bru.windowsclient.landscapestudio;

/// <summary>Presentation only: no API, selection, authorization or mutation changes.</summary>
internal static class DesktopAppearance
{
    internal const string FixedSidebar = "landscape.fixed-sidebar";
    private static readonly string PreferencePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LandscapeStudio", "appearance.txt");
    private static readonly ConditionalWeakTable<Control, Original> Originals = new();
    private static readonly Font GridFont = new("Segoe UI", 10.5f);
    private static readonly Font GridHeaderFont = new("Segoe UI Semibold", 10f, FontStyle.Bold);
    private static readonly Font ButtonFont = new("Segoe UI Semibold", 10f, FontStyle.Bold);
    private static bool _applying;
    private static readonly ConditionalWeakTable<Form, Action<bool>> FormRefreshers = new();
    public static string Preference { get; private set; } = LoadPreference();

    private static string LoadPreference()
    {
        try
        {
            var value = File.ReadAllText(PreferencePath).Trim();
            return value is "dark" or "light" ? value : "system";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return "system"; }
    }

    private static bool Dark
    {
        get
        {
            if (SystemInformation.HighContrast) return false;
            if (Preference != "system") return Preference == "dark";
            try
            {
                return Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                    "AppsUseLightTheme", 1) is int value && value == 0;
            }
            catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException) { return false; }
        }
    }

    public static int MeasureButtonWidth(string label, int minimum) =>
        Math.Max(minimum, TextRenderer.MeasureText(label, ButtonFont).Width + 32);

    private static Color Surface(bool dark) => dark ? Color.FromArgb(29, 42, 34) : Color.White;
    private static Color Canvas(bool dark) => dark ? Color.FromArgb(18, 28, 22) : Color.FromArgb(246, 248, 246);
    private static Color Ink(bool dark) => dark ? Color.FromArgb(232, 241, 234) : Color.FromArgb(33, 47, 40);
    private static Color Muted(bool dark) => dark ? Color.FromArgb(169, 191, 176) : Color.FromArgb(82, 103, 90);

    public static bool SetPreference(string value)
    {
        Preference = value is "dark" or "light" ? value : "system";
        var saved = true;
        var temporary = PreferencePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PreferencePath)!);
            File.WriteAllText(temporary, Preference);
            File.Move(temporary, PreferencePath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            saved = false;
            System.Diagnostics.Trace.TraceWarning("Appearance preference could not be saved: {0}", ex.Message);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        foreach (Form form in Application.OpenForms.Cast<Form>().ToArray())
        {
            if (FormRefreshers.TryGetValue(form, out var refresh)) refresh(true);
            else Refresh(form);
        }
        return saved;
    }

    public static void Install(Form form)
    {
        (bool Dark, bool HighContrast)? applied = null;
        void ApplyIfNeeded(bool force)
        {
            if (form.IsDisposed) return;
            var current = (Dark, SystemInformation.HighContrast);
            if (force || applied != current)
            {
                Refresh(form);
                applied = current;
            }
        }
        FormRefreshers.Add(form, ApplyIfNeeded);
        form.Load += (_, _) => ApplyIfNeeded(true);
        form.Activated += (_, _) => ApplyIfNeeded(false);
        UserPreferenceChangedEventHandler preferenceChanged = (_, _) =>
        {
            if (form.IsDisposed || !form.IsHandleCreated) return;
            try { form.BeginInvoke(new Action(() => ApplyIfNeeded(false))); }
            catch (InvalidOperationException) { /* Form closed during notification. */ }
        };
        SystemEvents.UserPreferenceChanged += preferenceChanged;
        form.Disposed += (_, _) =>
        {
            SystemEvents.UserPreferenceChanged -= preferenceChanged;
            FormRefreshers.Remove(form);
        };
    }

    private static void Refresh(Control control)
    {
        if (_applying || control.IsDisposed) return;
        _applying = true;
        try { Visit(control, Dark); }
        finally { _applying = false; }
    }

    private sealed class Original
    {
        public Color Back;
        public Color Fore;
        public bool BackExplicit;
        public bool ForeExplicit;
        public bool Primary;
        public bool Danger;
        public PaletteDrawBorders Borders;

        public Original(Control control)
        {
            Back = control.BackColor;
            Fore = control.ForeColor;
            BackExplicit = TypeDescriptor.GetProperties(control)["BackColor"]?.ShouldSerializeValue(control) == true;
            ForeExplicit = TypeDescriptor.GetProperties(control)["ForeColor"]?.ShouldSerializeValue(control) == true;
            if (control is KryptonButton b)
            {
                var back = b.StateCommon.Back.Color1;
                var fore = b.StateCommon.Content.ShortText.Color1;
                Primary = !back.IsEmpty && back.G > back.R + 20 && back.G > back.B + 15 && back.GetBrightness() < .55;
                Danger = IsDanger(fore);
                Borders = b.StateCommon.Border.DrawBorders;
            }
        }
    }

    private static bool IsDanger(Color color) => !color.IsEmpty && color.R > color.G + 40 && color.R > color.B + 25;
    private static bool IsGreen(Color color) => !color.IsEmpty && color.G > color.R + 15 && color.G > color.B + 10;

    private static void Visit(Control control, bool dark)
    {
        if (control.IsDisposed || Equals(control.Tag, FixedSidebar)) return;
        var state = Originals.GetValue(control, c =>
        {
            var original = new Original(c);
            if (c is not DataGridView && c is not KryptonButton)
                c.ControlAdded += (_, e) => { if (e.Control is not null) Refresh(e.Control); };
            if (c is Label)
            {
                // Async validation and connection-state colors remain semantic
                // instead of reverting to hard-coded light-theme colors.
                c.ForeColorChanged += (_, _) =>
                {
                    if (_applying) return;
                    original.Fore = c.ForeColor;
                    original.ForeExplicit = true;
                    Refresh(c);
                };
                c.BackColorChanged += (_, _) =>
                {
                    if (_applying) return;
                    original.Back = c.BackColor;
                    original.BackExplicit = true;
                    Refresh(c);
                };
            }
            return original;
        });

        if (control is KryptonButton button)
        {
            ApplyButton(button, state, dark);
            return;
        }
        if (control is DataGridView grid)
        {
            ApplyGridColors(grid, dark);
            return;
        }
        if (control is Form or Panel or GroupBox or Label or TextBoxBase or ComboBox or NumericUpDown or CheckBox or RadioButton or ListBox)
        {
            if (SystemInformation.HighContrast)
            {
                var editor = control is TextBoxBase or ComboBox or NumericUpDown or ListBox;
                control.BackColor = editor ? SystemColors.Window : SystemColors.Control;
                control.ForeColor = editor ? SystemColors.WindowText : SystemColors.ControlText;
            }
            else if (dark)
            {
                if (control is TextBoxBase or ComboBox or NumericUpDown or ListBox)
                    control.BackColor = Color.FromArgb(20, 32, 25);
                else if (state.BackExplicit && state.Back.GetBrightness() > .65)
                    control.BackColor = state.Back.R > state.Back.B + 25 ? Color.FromArgb(65, 47, 28)
                        : state.Back.G > state.Back.R + 10 ? Color.FromArgb(30, 59, 39)
                        : state.Back.ToArgb() == Color.FromArgb(246, 248, 246).ToArgb() ? Canvas(true) : Surface(true);
                else if (control is Form)
                    control.BackColor = Canvas(true);
                else if (!state.BackExplicit)
                    control.BackColor = Color.Empty;
                control.ForeColor = IsDanger(state.Fore) ? Color.FromArgb(255, 170, 161)
                    : IsGreen(state.Fore) ? Color.FromArgb(154, 222, 169) : Ink(true);
            }
            else
            {
                control.BackColor = state.BackExplicit ? state.Back : Color.Empty;
                control.ForeColor = state.ForeExplicit ? state.Fore : Color.Empty;
            }
        }
        foreach (Control child in control.Controls) Visit(child, dark);
    }

    private static void ApplyButton(KryptonButton button, Original state, bool dark)
    {
        var back = state.Danger ? (dark ? Color.FromArgb(65, 39, 36) : Color.FromArgb(255, 239, 236))
            : state.Primary ? Color.FromArgb(39, 102, 67)
            : dark ? Color.FromArgb(43, 62, 49) : Color.FromArgb(234, 243, 234);
        var fore = state.Danger ? (dark ? Color.FromArgb(255, 180, 171) : Color.FromArgb(142, 41, 36))
            : state.Primary ? Color.White : Ink(dark);
        var hover = state.Primary && !state.Danger ? Color.FromArgb(29, 83, 53)
            : dark ? ControlPaint.Light(back, .12f) : ControlPaint.Dark(back, .08f);
        var pressed = dark ? ControlPaint.Light(back, .22f) : ControlPaint.Dark(back, .16f);
        var disabled = dark ? Color.FromArgb(39, 47, 41) : Color.FromArgb(230, 233, 230);
        if (SystemInformation.HighContrast)
        {
            back = SystemColors.ButtonFace; fore = SystemColors.ControlText;
            hover = pressed = SystemColors.Highlight; disabled = SystemColors.ButtonFace;
        }
        button.StateCommon.Back.Color1 = button.StateCommon.Back.Color2 = back;
        button.StateCommon.Content.ShortText.Color1 = fore;
        button.StateCommon.Content.ShortText.Font = ButtonFont;
        button.StateCommon.Border.DrawBorders = SystemInformation.HighContrast ? PaletteDrawBorders.All : state.Primary ? state.Borders : PaletteDrawBorders.All;
        button.StateCommon.Border.Color1 = SystemInformation.HighContrast ? SystemColors.ControlText : dark ? Color.FromArgb(89, 119, 98) : Color.FromArgb(164, 190, 171);
        button.StateNormal.Back.Color1 = button.StateNormal.Back.Color2 = back;
        button.StateNormal.Content.ShortText.Color1 = fore;
        button.StateTracking.Back.Color1 = button.StateTracking.Back.Color2 = hover;
        button.StateTracking.Content.ShortText.Color1 = SystemInformation.HighContrast ? SystemColors.HighlightText : fore;
        button.StatePressed.Back.Color1 = button.StatePressed.Back.Color2 = pressed;
        button.StatePressed.Content.ShortText.Color1 = SystemInformation.HighContrast ? SystemColors.HighlightText : fore;
        button.StateDisabled.Back.Color1 = button.StateDisabled.Back.Color2 = disabled;
        button.StateDisabled.Content.ShortText.Color1 = SystemInformation.HighContrast ? SystemColors.GrayText : Muted(dark);
        // Keep explicitly docked/fixed dialog sizes; grow ordinary buttons to fit their labels.
        if (button.Dock == DockStyle.None && button.AutoSize == false)
            button.Width = Math.Max(button.Width, TextRenderer.MeasureText(button.Values.Text ?? string.Empty, ButtonFont).Width + 28);
    }

    public static DataGridView ConfigureGrid(DataGridView grid)
    {
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.DefaultCellStyle.Font = GridFont;
        grid.ColumnHeadersDefaultCellStyle.Font = GridHeaderFont;
        grid.DefaultCellStyle.Padding = new Padding(5, 3, 5, 3);
        grid.RowTemplate.MinimumHeight = 30;
        grid.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewColumn column in grid.Columns)
            {
                var name = column.Name.ToLowerInvariant();
                var longText = name.Contains("description") || name.Contains("notes") || name.Contains("address");
                var identity = name == "id" || name.EndsWith("id");
                var title = name.Contains("name") || name.Contains("title");
                column.MinimumWidth = longText ? 165 : identity ? 125 : title ? 130 : 84;
                column.FillWeight = longText ? 230 : title ? 170 : identity ? 120 : 85;
            }
        };
        ApplyGridColors(grid, Dark);
        return grid;
    }

    private static void ApplyGridColors(DataGridView grid, bool dark)
    {
        if (SystemInformation.HighContrast)
        {
            grid.BackgroundColor = SystemColors.Window;
            grid.GridColor = SystemColors.WindowText;
            foreach (var style in new[] { grid.DefaultCellStyle, grid.AlternatingRowsDefaultCellStyle, grid.ColumnHeadersDefaultCellStyle })
            {
                style.BackColor = SystemColors.Window;
                style.ForeColor = SystemColors.WindowText;
                style.SelectionBackColor = SystemColors.Highlight;
                style.SelectionForeColor = SystemColors.HighlightText;
            }
            return;
        }
        grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.Empty;
        grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = Color.Empty;
        var selected = dark ? Color.FromArgb(44, 80, 57) : Color.FromArgb(216, 236, 220);
        var header = dark ? Color.FromArgb(35, 54, 43) : Color.FromArgb(232, 240, 233);
        grid.BackgroundColor = Surface(dark);
        grid.GridColor = dark ? Color.FromArgb(61, 80, 67) : Color.FromArgb(212, 225, 214);
        grid.DefaultCellStyle.BackColor = Surface(dark);
        grid.DefaultCellStyle.ForeColor = Ink(dark);
        grid.DefaultCellStyle.SelectionBackColor = selected;
        grid.DefaultCellStyle.SelectionForeColor = Ink(dark);
        grid.AlternatingRowsDefaultCellStyle.BackColor = dark ? Color.FromArgb(25, 38, 30) : Color.FromArgb(248, 251, 248);
        grid.AlternatingRowsDefaultCellStyle.ForeColor = Ink(dark);
        grid.ColumnHeadersDefaultCellStyle.BackColor = header;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink(dark);
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = header;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink(dark);
    }
}
