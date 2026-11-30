// UsbWatch - live USB arrival/removal monitor (WinForms, single exe, no dependencies)
// Dracula-themed. Build: run Build.bat (uses the C# compiler that ships with Windows).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

// One color theme. Each fills the same slots, taken from the theme's published palette.
class ThemeDef
{
    public string Key, Name, Credit;
    public bool Light;
    public string[] Hex;   // Bg, Panel, Line, Comment, Dim, Fg, Cyan, Green, Orange, Pink, Purple, Red, PurpleHi (null = derived)

    public ThemeDef(string key, string name, string credit, bool light, params string[] hex)
    {
        Key = key; Name = name; Credit = credit; Light = light; Hex = hex;
    }
}

// The current colors. Every window reads these, so switching themes (gear > Theme) means swapping the
// values and remapping colors already set on open controls (see Remap).
static class Theme
{
    // Slot roles: Bg window, Panel bars and menus, Line selection and buttons, Comment muted text and
    // hover, Dim secondary text, Fg text, Cyan changed, Green arrived, Orange problems, Pink port column
    // and links, Purple accent, Red removed, PurpleHi accent hover.
    public static Color Bg, Panel, Line, Comment, Dim, Fg, Cyan, Green, Orange, Pink, Purple, Red, PurpleHi;
    public static bool Light;
    public static ThemeDef Current;   // the theme in use now

    // gear > Theme...: Mode "Fixed" uses Fixed; "System" follows Windows' app mode with DarkPick or LightPick.
    public static string Mode = "Fixed";
    public static ThemeDef Fixed, DarkPick, LightPick;

    // Palettes from each project's published colors (all MIT licensed). See README > Themes.
    public static readonly ThemeDef[] All = {
        new ThemeDef("dracula", "Dracula", "draculatheme.com", false,
            "#282a36", "#21222c", "#44475a", "#6272a4", "#8f9bc7", "#f8f8f2", "#8be9fd", "#50fa7b", "#ffb86c", "#ff79c6", "#bd93f9", "#ff5555", "#d3b8fb"),
        new ThemeDef("catppuccin-mocha", "Catppuccin Mocha", "catppuccin.com", false,
            "#1e1e2e", "#181825", "#45475a", "#6c7086", "#a6adc8", "#cdd6f4", "#89dceb", "#a6e3a1", "#fab387", "#f5c2e7", "#cba6f7", "#f38ba8", "#b4befe"),
        new ThemeDef("catppuccin-macchiato", "Catppuccin Macchiato", "catppuccin.com", false,
            "#24273a", "#1e2030", "#494d64", "#6e738d", "#a5adcb", "#cad3f5", "#91d7e3", "#a6da95", "#f5a97f", "#f5bde6", "#c6a0f6", "#ed8796", "#b7bdf8"),
        new ThemeDef("catppuccin-frappe", "Catppuccin Frappé", "catppuccin.com", false,
            "#303446", "#292c3c", "#51576d", "#737994", "#a5adce", "#c6d0f5", "#99d1db", "#a6d189", "#ef9f76", "#f4b8e4", "#ca9ee6", "#e78284", "#babbf1"),
        new ThemeDef("catppuccin-latte", "Catppuccin Latte (light)", "catppuccin.com", true,
            "#eff1f5", "#e6e9ef", "#ccd0da", "#9ca0b0", "#6c6f85", "#4c4f69", "#04a5e5", "#40a02b", "#fe640b", "#ea76cb", "#8839ef", "#d20f39", "#7287fd"),
        new ThemeDef("nord", "Nord", "nordtheme.com", false,
            "#2e3440", "#3b4252", "#434c5e", "#616e88", "#d8dee9", "#eceff4", "#88c0d0", "#a3be8c", "#d08770", "#b48ead", "#81a1c1", "#bf616a", null),
        new ThemeDef("gruvbox-dark", "Gruvbox Dark", "github.com/morhetz/gruvbox", false,
            "#282828", "#1d2021", "#504945", "#928374", "#a89984", "#ebdbb2", "#8ec07c", "#b8bb26", "#fe8019", "#fabd2f", "#d3869b", "#fb4934", null),
        new ThemeDef("gruvbox-light", "Gruvbox Light", "github.com/morhetz/gruvbox", true,
            "#fbf1c7", "#f2e5bc", "#d5c4a1", "#928374", "#7c6f64", "#3c3836", "#427b58", "#79740e", "#af3a03", "#b57614", "#8f3f71", "#9d0006", null),
        new ThemeDef("tokyo-night", "Tokyo Night", "github.com/enkia/tokyo-night-vscode-theme", false,
            "#1a1b26", "#16161e", "#292e42", "#565f89", "#a9b1d6", "#c0caf5", "#7dcfff", "#9ece6a", "#ff9e64", "#7aa2f7", "#bb9af7", "#f7768e", null),
        new ThemeDef("tokyo-night-storm", "Tokyo Night Storm", "github.com/enkia/tokyo-night-vscode-theme", false,
            "#24283b", "#1f2335", "#2f3549", "#565f89", "#a9b1d6", "#c0caf5", "#7dcfff", "#9ece6a", "#ff9e64", "#7aa2f7", "#bb9af7", "#f7768e", null),
        new ThemeDef("one-dark", "One Dark", "github.com/atom/atom (One Dark)", false,
            "#282c34", "#21252b", "#3e4451", "#5c6370", "#828997", "#abb2bf", "#56b6c2", "#98c379", "#d19a66", "#61afef", "#c678dd", "#e06c75", null),
        new ThemeDef("rose-pine", "Rosé Pine", "rosepinetheme.com", false,
            "#191724", "#1f1d2e", "#403d52", "#6e6a86", "#908caa", "#e0def4", "#ebbcba", "#9ccfd8", "#f6c177", "#31748f", "#c4a7e7", "#eb6f92", null),
        new ThemeDef("rose-pine-moon", "Rosé Pine Moon", "rosepinetheme.com", false,
            "#232136", "#2a273f", "#44415a", "#6e6a86", "#908caa", "#e0def4", "#ea9a97", "#9ccfd8", "#f6c177", "#3e8fb0", "#c4a7e7", "#eb6f92", null),
        new ThemeDef("rose-pine-dawn", "Rosé Pine Dawn (light)", "rosepinetheme.com", true,
            "#faf4ed", "#f2e9e1", "#dfdad9", "#9893a5", "#797593", "#575279", "#d7827e", "#56949f", "#ea9d34", "#286983", "#907aa9", "#b4637a", null),
        new ThemeDef("solarized-dark", "Solarized Dark", "ethanschoonover.com/solarized", false,
            "#002b36", "#00212b", "#073642", "#586e75", "#839496", "#93a1a1", "#2aa198", "#859900", "#cb4b16", "#d33682", "#6c71c4", "#dc322f", null),
        new ThemeDef("solarized-light", "Solarized Light", "ethanschoonover.com/solarized", true,
            "#fdf6e3", "#eee8d5", "#ddd6c1", "#93a1a1", "#657b83", "#586e75", "#2aa198", "#859900", "#cb4b16", "#d33682", "#6c71c4", "#dc322f", null),
    };

    static Theme()
    {
        Fixed = DarkPick = All[0];
        LightPick = All[IndexOf("catppuccin-latte")];
        Use(All[0]);
    }

    // The theme the settings ask for right now.
    public static ThemeDef Wanted()
    {
        if (Mode != "System") return Fixed;
        return SystemLight() ? LightPick : DarkPick;
    }

    // Windows' "Choose your app mode" (Settings > Personalization > Colors).
    public static bool SystemLight()
    {
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
            {
                object v = k != null ? k.GetValue("AppsUseLightTheme") : null;
                return v is int && (int)v != 0;
            }
        }
        catch { return false; }
    }

    public static int IndexOf(string key)
    {
        for (int i = 0; i < All.Length; i++) if (string.Equals(All[i].Key, key, StringComparison.OrdinalIgnoreCase)) return i;
        return -1;
    }

    static Color Blend(Color a, Color b, double t)
    {
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    public static Color[] Snapshot()
    {
        return new Color[] { Bg, Panel, Line, Comment, Dim, Fg, Cyan, Green, Orange, Pink, Purple, Red, PurpleHi };
    }

    // A theme's 13 slot colors, in Snapshot order.
    public static Color[] ColorsOf(ThemeDef t)
    {
        Color[] c = new Color[13];
        for (int i = 0; i < 12; i++) c[i] = ColorTranslator.FromHtml(t.Hex[i]);
        c[12] = t.Hex.Length > 12 && t.Hex[12] != null ? ColorTranslator.FromHtml(t.Hex[12])
            : Blend(c[10], t.Light ? Color.Black : Color.White, 0.28);
        return c;
    }

    public static void Use(ThemeDef t)
    {
        Color[] c = ColorsOf(t);
        Bg = c[0]; Panel = c[1]; Line = c[2]; Comment = c[3]; Dim = c[4]; Fg = c[5]; Cyan = c[6];
        Green = c[7]; Orange = c[8]; Pink = c[9]; Purple = c[10]; Red = c[11]; PurpleHi = c[12];
        Light = t.Light;
        Current = t;
    }

    // Reads the theme settings from UsbWatch.ini before any window is built, so everything starts in the right colors.
    public static void LoadSaved(string iniPath)
    {
        try
        {
            if (!File.Exists(iniPath)) return;
            foreach (string raw in File.ReadAllLines(iniPath))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq < 0) continue;
                string key = line.Substring(0, eq).Trim(), val = line.Substring(eq + 1).Trim();
                int i = IndexOf(val);
                if (key.Equals("ThemeMode", StringComparison.OrdinalIgnoreCase))
                    Mode = val.Equals("System", StringComparison.OrdinalIgnoreCase) ? "System" : "Fixed";
                else if (i < 0) continue;
                else if (key.Equals("Theme", StringComparison.OrdinalIgnoreCase)) Fixed = All[i];
                else if (key.Equals("ThemeDark", StringComparison.OrdinalIgnoreCase)) DarkPick = All[i];
                else if (key.Equals("ThemeLight", StringComparison.OrdinalIgnoreCase)) LightPick = All[i];
            }
        }
        catch { }
        Use(Wanted());
    }

    public static string ScrollTheme { get { return Light ? "Explorer" : "DarkMode_Explorer"; } }

    static Color Map(Color[] from, Color x)
    {
        if (x.IsEmpty) return x;
        int a = x.ToArgb();
        Color[] to = Snapshot();
        for (int i = 0; i < from.Length; i++) if (from[i].ToArgb() == a) return to[i];
        return x;
    }

    // Moves every color a control tree took from the old theme onto the matching slot of the new one.
    public static void Remap(Color[] from, Control c)
    {
        c.BackColor = Map(from, c.BackColor);
        c.ForeColor = Map(from, c.ForeColor);
        ButtonBase bb = c as ButtonBase;
        if (bb != null && bb.FlatStyle == FlatStyle.Flat)
        {
            bb.FlatAppearance.MouseOverBackColor = Map(from, bb.FlatAppearance.MouseOverBackColor);
            bb.FlatAppearance.MouseDownBackColor = Map(from, bb.FlatAppearance.MouseDownBackColor);
            bb.FlatAppearance.CheckedBackColor = Map(from, bb.FlatAppearance.CheckedBackColor);
        }
        LinkLabel ll = c as LinkLabel;
        if (ll != null)
        {
            ll.LinkColor = Map(from, ll.LinkColor);
            ll.ActiveLinkColor = Map(from, ll.ActiveLinkColor);
            ll.VisitedLinkColor = Map(from, ll.VisitedLinkColor);
        }
        ToolStrip ts = c as ToolStrip;
        if (ts != null) RemapItems(from, ts.Items);
        if (c.ContextMenuStrip != null) Remap(from, c.ContextMenuStrip);
        if ((c is ListView || c is RichTextBox || c is TextBoxBase) && c.IsHandleCreated) DarkUi.Scrollbars(c);
        foreach (Control child in c.Controls) Remap(from, child);
        c.Invalidate(true);
    }

    static void RemapItems(Color[] from, ToolStripItemCollection items)
    {
        foreach (ToolStripItem it in items)
        {
            it.BackColor = Map(from, it.BackColor);
            it.ForeColor = Map(from, it.ForeColor);
            ToolStripDropDownItem dd = it as ToolStripDropDownItem;
            if (dd != null && dd.HasDropDownItems) Remap(from, dd.DropDown);
            ToolStripControlHost host = it as ToolStripControlHost;
            if (host != null) Remap(from, host.Control);
        }
    }
}

class Dev
{
    public string Id, Name, Class;
    public int Code;
}

class RowInfo
{
    public string Id, Event;
    public string Name;   // the Windows name, so the row can be relabelled when its nickname changes
    public int Code;
}

// A user-given nickname for a device, keyed by its device instance ID (stable for a device with a
// serial number; tied to the USB port for one without). Saved as Nickname.N lines in UsbWatch.ini.
class PortLabel
{
    public string Id, Name, WinName, LastPort;
    public DateTime LastSeen;
}

// One line in the Device nicknames window: a nicknamed device, or a connected COM device without one.
class NameRow
{
    public string Id, Label, Port, WinName, Seen;
    public bool Connected;
}

// Dark title bar and flat buttons for the small dialogs.
static class DarkUi
{
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

    public static void TitleBar(IntPtr h)
    {
        try
        {
            int dark = Theme.Light ? 0 : 1;
            if (DwmSetWindowAttribute(h, 20, ref dark, 4) != 0) DwmSetWindowAttribute(h, 19, ref dark, 4);
            int cap = ColorRef(Theme.Panel);   // caption and caption text: Windows 11 only, ignored elsewhere
            DwmSetWindowAttribute(h, 35, ref cap, 4);
            int txt = ColorRef(Theme.Fg);
            DwmSetWindowAttribute(h, 36, ref txt, 4);
        }
        catch { }
    }

    static int ColorRef(Color c) { return c.R | (c.G << 8) | (c.B << 16); }

    public static void Scrollbars(Control c)
    {
        try { SetWindowTheme(c.Handle, Theme.ScrollTheme, null); } catch { }
    }

    public static Button MakeButton(string text, int width)
    {
        Button b = new Button();
        b.Text = text;
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.Comment;
        b.FlatAppearance.MouseDownBackColor = Theme.Purple;
        b.BackColor = Theme.Line;
        b.ForeColor = Theme.Fg;
        b.Size = new Size(width, 28);
        b.Cursor = Cursors.Hand;
        return b;
    }
}

// Asks for a device's nickname. Result: the new nickname, "" to remove it, or null when cancelled.
class NameForm : Form
{
    TextBox box;
    public string Result;

    public NameForm(string port, string winName, string vidpid, string current, bool hasSerial, bool isInterface)
    {
        Text = "Nickname " + (port ?? "device");
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Bg;
        ForeColor = Theme.Fg;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.CenterScreen;

        Label head = new Label();
        head.Text = "Nickname " + (port ?? "this device");
        head.Font = new Font("Segoe UI Semibold", 12f);
        head.ForeColor = Theme.Purple;
        head.AutoSize = true;
        head.Location = new Point(18, 14);
        Controls.Add(head);

        Label sub = new Label();
        sub.Text = winName + (vidpid.Length > 0 ? "   ·   " + vidpid : "");
        sub.ForeColor = Theme.Dim;
        sub.AutoEllipsis = true;
        sub.Size = new Size(384, 18);
        sub.Location = new Point(20, 44);
        Controls.Add(sub);

        box = new TextBox();
        box.Text = current ?? "";
        box.MaxLength = 40;
        box.BackColor = Theme.Panel;
        box.ForeColor = Theme.Fg;
        box.BorderStyle = BorderStyle.FixedSingle;
        box.Font = new Font("Segoe UI", 10.5f);
        box.Size = new Size(384, 26);
        box.Location = new Point(20, 72);
        Controls.Add(box);

        int y = 108;
        Label hint = new Label();
        hint.Text = port != null
            ? "Shown as \"nickname (" + port + ")\" in the list and popups. Leave empty to remove it."
            : "Shown instead of the Windows name in the list and popups. Leave empty to remove it.";
        hint.ForeColor = Theme.Comment;
        hint.Size = new Size(384, 18);
        hint.Location = new Point(20, y);
        Controls.Add(hint);
        y += 22;

        if (!hasSerial)
        {
            Label warn = new Label();
            warn.Text = "This device has no serial number, so Windows identifies it by the USB port it is in. "
                + "The nickname only applies while it is plugged into this same port.";
            warn.ForeColor = Theme.Orange;
            warn.Size = new Size(384, 36);
            warn.Location = new Point(20, y);
            Controls.Add(warn);
            y += 42;
        }

        if (isInterface)
        {
            Label part = new Label();
            part.Text = "This row is one interface of a composite device. The nickname labels this interface only, "
                + "not the device's other rows.";
            part.ForeColor = Theme.Dim;
            part.Size = new Size(384, 36);
            part.Location = new Point(20, y);
            Controls.Add(part);
            y += 42;
        }

        y += 8;
        Button save = DarkUi.MakeButton("Save", 88);
        save.Location = new Point(316, y);
        save.Click += delegate { Result = box.Text.Trim(); DialogResult = DialogResult.OK; };
        Controls.Add(save);

        Button cancel = DarkUi.MakeButton("Cancel", 88);
        cancel.Location = new Point(220, y);
        cancel.DialogResult = DialogResult.Cancel;
        Controls.Add(cancel);

        if (current != null)
        {
            Button remove = DarkUi.MakeButton("Remove nickname", 128);
            remove.Location = new Point(20, y);
            remove.Click += delegate { Result = ""; DialogResult = DialogResult.OK; };
            Controls.Add(remove);
        }

        AcceptButton = save;
        CancelButton = cancel;
        ClientSize = new Size(424, y + 28 + 16);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkUi.TitleBar(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        Activate();   // opened from a popup click while another app may be in front
        box.Focus();
        box.SelectAll();
    }
}

// One row in the COM cleanup window: an unplugged COM device, or a reserved number no device holds.
class ComEntry
{
    public string Id, Port, Name, Nick, Kind;
    public int Num;              // 0 when the device has no COMn PortName
    public DateTime Seen;        // last arrival or removal Windows recorded, or MinValue
    public bool CanRemove;       // USB serial devices and orphan numbers; Bluetooth and others are left alone
    public bool Orphan;          // a ComDB reservation with no device behind it
    public bool Check;
}

// Windows' side of COM numbers. Each serial device keeps its COM number (its PortName) for as long as
// Windows remembers the device, and the number stays marked in the COM Name Arbiter's ComDB bitmap.
// Scan only reads and needs no rights; Purge needs admin, so UsbWatch runs it in an elevated copy of
// itself (--purge-com <job file>).
static class ComPorts
{
    [StructLayout(LayoutKind.Sequential)]
    struct DevInfo { public int cbSize; public Guid ClassGuid; public int DevInst; public IntPtr Reserved; }

    [StructLayout(LayoutKind.Sequential)]
    struct PropKey { public Guid Fmt; public int Pid; }

    const int DIGCF_ALLCLASSES = 4, SPDRP_DEVICEDESC = 0, SPDRP_FRIENDLYNAME = 0x0C;
    const int DICS_FLAG_GLOBAL = 1, DIREG_DEV = 1, KEY_READ = 0x20019, CR_SUCCESS = 0;
    const int DEVPROP_TYPE_FILETIME = 0x10;
    static readonly IntPtr Invalid = new IntPtr(-1);
    static Guid PortsClass = new Guid("4d36e978-e325-11ce-bfc1-08002be10318");
    static readonly Guid DateProps = new Guid("83da6326-97a6-4088-9453-a1923f573b29");   // pid 102 last arrival, 103 last removal

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetClassDevsW")]
    static extern IntPtr GetClassDevs(ref Guid cls, string enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetClassDevsW")]
    static extern IntPtr GetAllDevs(IntPtr cls, string enumerator, IntPtr hwnd, int flags);
    [DllImport("setupapi.dll", SetLastError = true, EntryPoint = "SetupDiCreateDeviceInfoList")]
    static extern IntPtr CreateList(ref Guid cls, IntPtr hwnd);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiOpenDeviceInfoW")]
    static extern bool OpenInfo(IntPtr set, string id, IntPtr hwnd, int flags, ref DevInfo d);
    [DllImport("setupapi.dll", SetLastError = true, EntryPoint = "SetupDiEnumDeviceInfo")]
    static extern bool EnumDevice(IntPtr set, int index, ref DevInfo d);
    [DllImport("setupapi.dll", EntryPoint = "SetupDiDestroyDeviceInfoList")]
    static extern bool DestroyList(IntPtr set);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDeviceInstanceIdW")]
    static extern bool GetInstanceId(IntPtr set, ref DevInfo d, StringBuilder id, int size, out int need);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "SetupDiGetDeviceRegistryPropertyW")]
    static extern bool GetRegProp(IntPtr set, ref DevInfo d, int prop, out int type, byte[] buf, int size, out int need);
    [DllImport("setupapi.dll", SetLastError = true, EntryPoint = "SetupDiOpenDevRegKey")]
    static extern IntPtr OpenDevKey(IntPtr set, ref DevInfo d, int scope, int profile, int keyType, int access);
    [DllImport("setupapi.dll", SetLastError = true, EntryPoint = "SetupDiGetDevicePropertyW")]
    static extern bool GetDevProp(IntPtr set, ref DevInfo d, ref PropKey key, out int type, byte[] buf, int size, out int need, int flags);
    [DllImport("cfgmgr32.dll")]
    static extern int CM_Get_DevNode_Status(out int status, out int problem, int devInst, int flags);
    [DllImport("newdev.dll", SetLastError = true)]
    static extern bool DiUninstallDevice(IntPtr hwnd, IntPtr set, ref DevInfo d, int flags, out bool reboot);
    [DllImport("msports.dll")]
    static extern int ComDBOpen(out IntPtr db);
    [DllImport("msports.dll")]
    static extern int ComDBClose(IntPtr db);
    [DllImport("msports.dll")]
    static extern int ComDBReleasePort(IntPtr db, int port);

    delegate void Visit(IntPtr set, ref DevInfo d);

    static void ForEach(IntPtr set, Visit visit)
    {
        if (set == Invalid || set == IntPtr.Zero) return;
        try
        {
            DevInfo d = new DevInfo();
            d.cbSize = Marshal.SizeOf(typeof(DevInfo));
            for (int i = 0; EnumDevice(set, i, ref d); i++) visit(set, ref d);
        }
        finally { DestroyList(set); }
    }

    static string InstanceId(IntPtr set, ref DevInfo d)
    {
        StringBuilder sb = new StringBuilder(512);
        int need;
        return GetInstanceId(set, ref d, sb, sb.Capacity, out need) ? sb.ToString() : null;
    }

    static string RegText(IntPtr set, ref DevInfo d, int prop)
    {
        byte[] buf = new byte[2048];
        int type, need;
        if (!GetRegProp(set, ref d, prop, out type, buf, buf.Length, out need)) return null;
        string s = Encoding.Unicode.GetString(buf, 0, Math.Min(Math.Max(0, need), buf.Length)).TrimEnd('\0');
        return s.Length > 0 ? s : null;
    }

    static string PortName(IntPtr set, ref DevInfo d)
    {
        IntPtr h = OpenDevKey(set, ref d, DICS_FLAG_GLOBAL, 0, DIREG_DEV, KEY_READ);
        if (h == Invalid || h == IntPtr.Zero) return null;
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.RegistryKey.FromHandle(
                new Microsoft.Win32.SafeHandles.SafeRegistryHandle(h, true)))
                return k.GetValue("PortName") as string;
        }
        catch { return null; }
    }

    static DateTime DateProp(IntPtr set, ref DevInfo d, int pid)
    {
        PropKey key = new PropKey();
        key.Fmt = DateProps;
        key.Pid = pid;
        byte[] buf = new byte[8];
        int type, need;
        try
        {
            if (!GetDevProp(set, ref d, ref key, out type, buf, 8, out need, 0) || type != DEVPROP_TYPE_FILETIME) return DateTime.MinValue;
            long ft = BitConverter.ToInt64(buf, 0);
            return ft > 0 ? DateTime.FromFileTime(ft) : DateTime.MinValue;
        }
        catch { return DateTime.MinValue; }   // older Windows without these properties
    }

    static bool Present(ref DevInfo d)
    {
        int status, problem;
        return CM_Get_DevNode_Status(out status, out problem, d.DevInst, 0) == CR_SUCCESS;
    }

    public static int PortNum(string port)
    {
        int n;
        if (port == null || !port.StartsWith("COM", StringComparison.OrdinalIgnoreCase)) return 0;
        return int.TryParse(port.Substring(3), out n) && n >= 1 && n <= 2048 ? n : 0;
    }

    public static bool IsAdmin()
    {
        try
        {
            return new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent())
                .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }

    // COM numbers marked as taken in ComDB.
    public static HashSet<int> Reserved()
    {
        HashSet<int> r = new HashSet<int>();
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\COM Name Arbiter"))
            {
                byte[] db = k != null ? k.GetValue("ComDB") as byte[] : null;
                if (db != null)
                    for (int i = 0; i < db.Length * 8; i++)
                        if ((db[i / 8] & (1 << (i % 8))) != 0) r.Add(i + 1);
            }
        }
        catch { }
        return r;
    }

    // COM numbers some device still claims: any device of any class (plugged in or not) with a COMn
    // PortName, plus the live serial ports Windows lists in SERIALCOMM.
    public static HashSet<int> Holders()
    {
        HashSet<int> held = new HashSet<int>();
        ForEach(GetAllDevs(IntPtr.Zero, null, IntPtr.Zero, DIGCF_ALLCLASSES), delegate(IntPtr s, ref DevInfo d)
        {
            int n = PortNum(PortName(s, ref d));
            if (n > 0) held.Add(n);
        });
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM"))
                if (k != null)
                    foreach (string v in k.GetValueNames())
                    {
                        int n = PortNum(k.GetValue(v) as string);
                        if (n > 0) held.Add(n);
                    }
        }
        catch { }
        return held;
    }

    // Unplugged devices in the Ports class, then reserved numbers that no device holds.
    public static List<ComEntry> Scan(Func<string, string> nickOf)
    {
        List<ComEntry> list = new List<ComEntry>();
        ForEach(GetClassDevs(ref PortsClass, null, IntPtr.Zero, 0), delegate(IntPtr s, ref DevInfo d)
        {
            if (Present(ref d)) return;
            ComEntry e = new ComEntry();
            e.Id = InstanceId(s, ref d);
            if (e.Id == null) return;
            e.Port = PortName(s, ref d);
            e.Num = PortNum(e.Port);
            e.Name = RegText(s, ref d, SPDRP_FRIENDLYNAME) ?? RegText(s, ref d, SPDRP_DEVICEDESC) ?? e.Id;
            DateTime came = DateProp(s, ref d, 102), gone = DateProp(s, ref d, 103);
            e.Seen = gone > came ? gone : came;
            string bus = e.Id.Split('\\')[0].ToUpperInvariant();
            e.CanRemove = bus == "USB" || bus == "FTDIBUS";
            e.Kind = bus == "USB" ? "USB" : bus == "FTDIBUS" ? "USB (FTDI)" : bus == "BTHENUM" ? "Bluetooth: kept" : bus + ": kept";
            e.Nick = nickOf != null ? nickOf(e.Id) : null;
            e.Check = e.CanRemove && e.Nick == null;
            list.Add(e);
        });

        HashSet<int> held = Holders();
        foreach (int n in Reserved())
        {
            if (held.Contains(n)) continue;
            ComEntry e = new ComEntry();
            e.Port = "COM" + n;
            e.Num = n;
            e.Name = "(no device, number still reserved)";
            e.Kind = "number only";
            e.Seen = DateTime.MinValue;
            e.CanRemove = e.Orphan = e.Check = true;
            list.Add(e);
        }

        list.Sort(delegate(ComEntry a, ComEntry b)
        {
            int na = a.Num > 0 ? a.Num : int.MaxValue, nb = b.Num > 0 ? b.Num : int.MaxValue;
            return na != nb ? na.CompareTo(nb) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
        });
        return list;
    }

    // Needs admin. Removes each listed device (only if it is in the Ports class and still unplugged), the way
    // Device Manager's Uninstall device does, then releases every listed or just-freed number that no device
    // holds any more. Returns one result line per action.
    public static List<string> Purge(List<string> ids, List<int> ports)
    {
        List<string> res = new List<string>();
        List<int> freed = new List<int>(ports);
        foreach (string id in ids)
        {
            IntPtr set = CreateList(ref PortsClass, IntPtr.Zero);
            if (set == Invalid) { res.Add("failed|" + id + "|" + Marshal.GetLastWin32Error()); continue; }
            try
            {
                DevInfo d = new DevInfo();
                d.cbSize = Marshal.SizeOf(typeof(DevInfo));
                if (!OpenInfo(set, id, IntPtr.Zero, 0, ref d)) { res.Add("skipped|" + id + "|not found"); continue; }
                if (Present(ref d)) { res.Add("skipped|" + id + "|connected now"); continue; }
                int n = PortNum(PortName(set, ref d));
                bool reboot;
                if (DiUninstallDevice(IntPtr.Zero, set, ref d, 0, out reboot))
                {
                    res.Add("removed|" + id + "|" + n);
                    if (n > 0) freed.Add(n);
                    if (reboot) res.Add("reboot");
                }
                else res.Add("failed|" + id + "|" + Marshal.GetLastWin32Error());
            }
            finally { DestroyList(set); }
        }

        HashSet<int> held = Holders(), reserved = Reserved();
        List<int> release = new List<int>();
        foreach (int n in freed) if (reserved.Contains(n) && !held.Contains(n) && !release.Contains(n)) release.Add(n);
        if (release.Count > 0)
        {
            IntPtr db;
            int rc = ComDBOpen(out db);
            if (rc != 0) res.Add("dbfailed|" + rc);
            else
            {
                try
                {
                    foreach (int n in release)
                    {
                        rc = ComDBReleasePort(db, n);
                        res.Add(rc == 0 ? "released|" + n : "relfailed|" + n + "|" + rc);
                    }
                }
                finally { ComDBClose(db); }
            }
        }
        return res;
    }

    // The elevated side of --purge-com: reads the job file (D|instance id, P|number), purges, and
    // writes the result lines next to it.
    public static void RunJob(string path)
    {
        List<string> res;
        try
        {
            List<string> ids = new List<string>();
            List<int> ports = new List<int>();
            foreach (string line in File.ReadAllLines(path))
            {
                if (line.StartsWith("D|")) ids.Add(line.Substring(2));
                else if (line.StartsWith("P|")) { int n; if (int.TryParse(line.Substring(2), out n) && n > 0) ports.Add(n); }
            }
            res = Purge(ids, ports);
        }
        catch (Exception ex) { res = new List<string>(); res.Add("error|" + ex.Message); }
        try { File.WriteAllLines(path + ".result", res.ToArray()); } catch { }
    }
}

// gear > Clean up COM ports: lists unplugged COM devices and reserved numbers no device holds, and
// removes the checked ones in one admin step so new devices get low COM numbers again.
class ComCleanupForm : Form
{
    ListView view;
    Label intro, status;
    Button selAll, selNone, selOld, removeBtn;
    bool confirm, busy, fitting;
    Func<string, string> nickOf;
    List<ComEntry> rows = new List<ComEntry>();
    const int OldDays = 30;

    public ComCleanupForm(Func<string, string> nickOf)
    {
        this.nickOf = nickOf;

        Text = "Clean up COM ports";
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Bg;
        ForeColor = Theme.Fg;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(840, 440);
        MinimumSize = new Size(720, 320);

        intro = new Label();
        intro.Text = "Windows keeps a COM number reserved for every serial device it has seen, even unplugged ones, so new "
            + "devices get higher and higher numbers. Removing an unplugged device here frees its number, like Uninstall "
            + "device in Device Manager. Drivers stay installed, and a device that comes back gets the lowest free number "
            + "and keeps its nickname. Windows asks for admin rights when you click Remove.";
        intro.ForeColor = Theme.Dim;
        intro.Dock = DockStyle.Top;
        intro.Padding = new Padding(14, 10, 14, 10);

        view = new ListView();
        view.View = View.Details;
        view.FullRowSelect = true;
        view.MultiSelect = false;
        view.HideSelection = false;
        view.BorderStyle = BorderStyle.None;
        view.BackColor = Theme.Bg;
        view.ForeColor = Theme.Fg;
        view.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        view.OwnerDraw = true;
        view.ShowItemToolTips = true;
        view.Dock = DockStyle.Fill;
        view.Columns.Add("", 30);
        view.Columns.Add("Port", 70);
        view.Columns.Add("Device", 270);
        view.Columns.Add("Nickname", 130);
        view.Columns.Add("Last seen", 100);
        view.Columns.Add("Type", 120);
        view.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
            using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height),
                Theme.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        view.DrawItem += delegate(object s, DrawListViewItemEventArgs e) { };   // cells are drawn below
        view.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e) { DrawCell(e); };
        view.MouseDown += delegate(object s, MouseEventArgs e)
        {
            ListViewHitTestInfo hit = view.HitTest(e.Location);
            if (e.Button == MouseButtons.Left && hit.Item != null && e.X < view.Columns[0].Width) Toggle((ComEntry)hit.Item.Tag);
        };
        view.DoubleClick += delegate
        {
            Point p = view.PointToClient(Cursor.Position);
            if (p.X >= view.Columns[0].Width && view.SelectedItems.Count == 1) Toggle((ComEntry)view.SelectedItems[0].Tag);
        };
        view.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space && view.SelectedItems.Count == 1) { Toggle((ComEntry)view.SelectedItems[0].Tag); e.Handled = true; }
        };
        view.HandleCreated += delegate { DarkUi.Scrollbars(view); };
        view.Resize += delegate { FitColumns(); };
        view.ColumnWidthChanged += delegate(object s, ColumnWidthChangedEventArgs e) { if (e.ColumnIndex != 5) FitColumns(); };

        status = new Label();
        status.Dock = DockStyle.Bottom;
        status.Height = 30;
        status.Padding = new Padding(14, 7, 14, 0);
        status.ForeColor = Theme.Dim;
        status.AutoEllipsis = true;

        Panel foot = new Panel();
        foot.Dock = DockStyle.Bottom;
        foot.Height = 48;
        foot.BackColor = Theme.Panel;

        selAll = DarkUi.MakeButton("Select all", 90);
        selAll.Location = new Point(14, 10);
        selAll.Click += delegate { SelectWhere(delegate(ComEntry r) { return true; }); };
        foot.Controls.Add(selAll);

        selNone = DarkUi.MakeButton("Select none", 96);
        selNone.Location = new Point(110, 10);
        selNone.Click += delegate { SelectWhere(delegate(ComEntry r) { return false; }); };
        foot.Controls.Add(selNone);

        selOld = DarkUi.MakeButton("Unseen " + OldDays + "+ days", 128);
        selOld.Location = new Point(212, 10);
        selOld.Click += delegate
        {
            SelectWhere(delegate(ComEntry r)
            {
                return r.Orphan || (r.Nick == null && r.Seen != DateTime.MinValue && (DateTime.Now - r.Seen).TotalDays >= OldDays);
            });
        };
        foot.Controls.Add(selOld);

        Button close = DarkUi.MakeButton("Close", 88);
        close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        close.DialogResult = DialogResult.OK;
        foot.Controls.Add(close);
        CancelButton = close;

        removeBtn = DarkUi.MakeButton("Remove selected", 170);
        removeBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        removeBtn.Click += delegate { RemoveClicked(); };
        removeBtn.MouseLeave += delegate { ResetConfirm(); };
        foot.Controls.Add(removeBtn);

        Controls.Add(view);
        Controls.Add(intro);
        Controls.Add(status);
        Controls.Add(foot);
        close.Location = new Point(ClientSize.Width - 88 - 14, 10);
        removeBtn.Location = new Point(ClientSize.Width - 88 - 14 - 8 - 170, 10);
        Resize += delegate { FitIntro(); };
        FitIntro();
        UpdateButtons();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkUi.TitleBar(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Owner != null) Icon = Owner.Icon;
        Rescan();
        FitColumns();
    }

    void FitIntro()
    {
        int w = Math.Max(100, ClientSize.Width - intro.Padding.Horizontal);
        Size t = TextRenderer.MeasureText(intro.Text, Font, new Size(w, 0), TextFormatFlags.WordBreak);
        intro.Height = t.Height + intro.Padding.Vertical + 6;
    }

    void FitColumns()
    {
        if (fitting || view.Columns.Count < 6) return;
        fitting = true;
        int used = 0;
        for (int i = 0; i < 5; i++) used += view.Columns[i].Width;
        view.Columns[5].Width = Math.Max(100, view.ClientSize.Width - used);
        fitting = false;
    }

    void SetStatus(string text, Color c)
    {
        status.Text = text;
        status.ForeColor = c;
    }

    void Rescan()
    {
        Cursor = Cursors.WaitCursor;
        try { rows = ComPorts.Scan(nickOf); }
        catch (Exception ex) { rows = new List<ComEntry>(); SetStatus("Could not read the COM port list: " + ex.Message, Theme.Orange); return; }
        finally { Cursor = Cursors.Default; }

        view.BeginUpdate();
        view.Items.Clear();
        int ghosts = 0, orphans = 0;
        foreach (ComEntry r in rows)
        {
            if (r.Orphan) orphans++; else ghosts++;
            ListViewItem it = new ListViewItem(new string[] {
                "", r.Port ?? "-", r.Name, r.Nick ?? "", r.Seen == DateTime.MinValue ? "-" : r.Seen.ToString("yyyy-MM-dd"), r.Kind });
            it.Tag = r;
            it.ToolTipText = r.Id ?? "";
            view.Items.Add(it);
        }
        view.EndUpdate();

        if (rows.Count == 0) SetStatus("Nothing to clean up: no unplugged COM devices and no stray reserved numbers.", Theme.Green);
        else
        {
            string text = ghosts + " unplugged COM device" + (ghosts == 1 ? "" : "s");
            if (orphans > 0) text += ", " + orphans + " reserved number" + (orphans == 1 ? "" : "s") + " with no device";
            SetStatus(text + ". Nicknamed devices start unchecked.", Theme.Dim);
        }
        ResetConfirm();
        UpdateButtons();
    }

    void DrawCell(DrawListViewSubItemEventArgs e)
    {
        using (SolidBrush b = new SolidBrush(e.Item.Selected ? Theme.Line : Theme.Bg)) e.Graphics.FillRectangle(b, e.Bounds);
        ComEntry r = (ComEntry)e.Item.Tag;
        if (e.ColumnIndex == 0)
        {
            if (!r.CanRemove) return;
            Rectangle box = new Rectangle(e.Bounds.X + 9, e.Bounds.Y + (e.Bounds.Height - 13) / 2, 13, 13);
            if (r.Check)
            {
                using (SolidBrush b = new SolidBrush(busy ? Theme.Comment : Theme.Purple)) e.Graphics.FillRectangle(b, box);
                SmoothingMode old = e.Graphics.SmoothingMode;
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen p = new Pen(Theme.Bg, 2f))
                    e.Graphics.DrawLines(p, new Point[] {
                        new Point(box.X + 3, box.Y + 7), new Point(box.X + 5, box.Y + 10), new Point(box.X + 10, box.Y + 3) });
                e.Graphics.SmoothingMode = old;
            }
            else using (Pen p = new Pen(Theme.Dim)) e.Graphics.DrawRectangle(p, box.X, box.Y, box.Width - 1, box.Height - 1);
            return;
        }
        Color c = Theme.Fg;
        if (!r.CanRemove) c = Theme.Comment;
        else if (e.ColumnIndex == 1) c = r.Orphan ? Theme.Orange : Theme.Cyan;
        else if (e.ColumnIndex == 2) c = r.Orphan ? Theme.Dim : Theme.Fg;
        else if (e.ColumnIndex == 3) c = Theme.Purple;
        else c = Theme.Dim;
        TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height),
            c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    void Toggle(ComEntry r)
    {
        if (busy || r == null || !r.CanRemove) return;
        r.Check = !r.Check;
        ResetConfirm();
        view.Invalidate();
        UpdateButtons();
    }

    void SelectWhere(Predicate<ComEntry> want)
    {
        if (busy) return;
        foreach (ComEntry r in rows) if (r.CanRemove) r.Check = want(r);
        ResetConfirm();
        view.Invalidate();
        UpdateButtons();
    }

    int CheckedCount()
    {
        int n = 0;
        foreach (ComEntry r in rows) if (r.CanRemove && r.Check) n++;
        return n;
    }

    void UpdateButtons()
    {
        int n = CheckedCount();
        bool any = false;
        foreach (ComEntry r in rows) if (r.CanRemove) any = true;
        selAll.Enabled = selNone.Enabled = selOld.Enabled = any && !busy;
        removeBtn.Enabled = n > 0 && !busy;
        if (!confirm) removeBtn.Text = n > 0 ? "Remove " + n + " selected" : "Remove selected";
    }

    // Two clicks, like Clear all nicknames: the first arms it, the second runs. Moving off disarms it.
    void RemoveClicked()
    {
        if (busy || CheckedCount() == 0) return;
        if (!confirm)
        {
            confirm = true;
            removeBtn.Text = "Click again to remove";
            removeBtn.BackColor = Theme.Red;
            removeBtn.ForeColor = Theme.Bg;
            return;
        }
        ResetConfirm();
        Run();
    }

    void ResetConfirm()
    {
        confirm = false;
        removeBtn.BackColor = Theme.Line;
        removeBtn.ForeColor = Theme.Fg;
        UpdateButtonsText();
    }

    void UpdateButtonsText()
    {
        int n = CheckedCount();
        removeBtn.Text = n > 0 ? "Remove " + n + " selected" : "Remove selected";
    }

    void Run()
    {
        List<string> lines = new List<string>();
        foreach (ComEntry r in rows)
            if (r.CanRemove && r.Check) lines.Add(r.Orphan ? "P|" + r.Num : "D|" + r.Id);
        string job = Path.Combine(Path.GetTempPath(), "UsbWatch-com-" + Guid.NewGuid().ToString("N") + ".txt");
        try { File.WriteAllLines(job, lines.ToArray()); }
        catch (Exception ex) { SetStatus("Could not write the job file: " + ex.Message, Theme.Orange); return; }

        busy = true;
        view.Invalidate();
        UpdateButtons();
        Cursor = Cursors.AppStarting;

        if (ComPorts.IsAdmin())
        {
            SetStatus("Removing...", Theme.Dim);
            StartWait(delegate { ComPorts.RunJob(job); }, job);
            return;
        }

        SetStatus("Waiting for the Windows admin prompt...", Theme.Dim);
        System.Diagnostics.Process proc;
        try
        {
            System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(
                Application.ExecutablePath, "--purge-com \"" + job + "\"");
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            proc = System.Diagnostics.Process.Start(psi);
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            Done(job, ex.NativeErrorCode == 1223 ? "Cancelled at the admin prompt: nothing was changed." : "Could not start the admin step: " + ex.Message);
            return;
        }
        if (proc == null) { Done(job, "Could not start the admin step."); return; }
        StartWait(delegate { using (proc) proc.WaitForExit(); }, job);
    }

    void StartWait(ThreadStart work, string job)
    {
        Thread t = new Thread(delegate()
        {
            try { work(); } catch { }
            try { BeginInvoke((MethodInvoker)delegate { Done(job, null); }); } catch { }   // window closed meanwhile
        });
        t.IsBackground = true;
        t.Start();
    }

    // Reads the result lines, rescans, and says what changed. fail is set when the admin step never ran.
    void Done(string job, string fail)
    {
        string[] res = null;
        try { if (fail == null && File.Exists(job + ".result")) res = File.ReadAllLines(job + ".result"); } catch { }
        try { File.Delete(job); } catch { }
        try { File.Delete(job + ".result"); } catch { }

        busy = false;
        Cursor = Cursors.Default;
        Rescan();

        if (fail != null) { SetStatus(fail, Theme.Orange); return; }
        if (res == null) { SetStatus("The admin step ended without a result. Nothing may have changed.", Theme.Orange); return; }

        int removed = 0, failed = 0, skipped = 0;
        bool reboot = false;
        List<int> asked = new List<int>();
        string error = null;
        foreach (string line in res)
        {
            string[] p = line.Split('|');
            if (p[0] == "removed") { removed++; int n; if (p.Length > 2 && int.TryParse(p[2], out n) && n > 0) asked.Add(n); }
            else if (p[0] == "failed" || p[0] == "relfailed" || p[0] == "dbfailed") failed++;
            else if (p[0] == "skipped") skipped++;
            else if (p[0] == "released") { int n; if (int.TryParse(p[1], out n)) asked.Add(n); }
            else if (p[0] == "reboot") reboot = true;
            else if (p[0] == "error") error = line.Substring(6);
        }
        if (error != null) { SetStatus("The admin step failed: " + error, Theme.Orange); return; }

        HashSet<int> reserved = ComPorts.Reserved();
        List<int> freed = new List<int>();
        foreach (int n in asked) if (!reserved.Contains(n) && !freed.Contains(n)) freed.Add(n);
        freed.Sort();

        List<string> bits = new List<string>();
        if (removed > 0) bits.Add("Removed " + removed + " device" + (removed == 1 ? "" : "s"));
        if (freed.Count > 0) bits.Add("freed " + string.Join(", ", freed.ConvertAll(delegate(int n) { return "COM" + n; }).ToArray()));
        if (skipped > 0) bits.Add(skipped + " skipped (plugged back in or already gone)");
        if (failed > 0) bits.Add(failed + " failed");
        string msg = bits.Count > 0 ? string.Join(", ", bits.ToArray()) + "." : "Nothing changed.";
        if (reboot) msg += " Windows says a restart finishes the job.";
        SetStatus(msg, failed > 0 ? Theme.Orange : Theme.Green);
    }
}

// Opening a COM port in the user's serial terminal. The command is a template saved in UsbWatch.ini
// (TerminalCommand), where {port} becomes COM7, {num} becomes 7 and {baud} the saved baud rate.
static class Terminal
{
    public static readonly int[] Bauds = { 9600, 19200, 38400, 57600, 115200, 230400, 460800, 921600 };

    static string Find(params string[] paths)
    {
        foreach (string p in paths)
        {
            try
            {
                string full = Environment.ExpandEnvironmentVariables(p);
                if (File.Exists(full)) return full;
            }
            catch { }
        }
        return null;
    }

    static string Quote(string path) { return path.IndexOf(' ') >= 0 ? "\"" + path + "\"" : path; }

    public static string PuttyPath()
    {
        return Find(@"%ProgramFiles%\PuTTY\putty.exe", @"%ProgramFiles(x86)%\PuTTY\putty.exe", @"%LocalAppData%\Programs\PuTTY\putty.exe");
    }

    public static string TeraTermPath()
    {
        return Find(@"%ProgramFiles(x86)%\teraterm5\ttermpro.exe", @"%ProgramFiles%\teraterm5\ttermpro.exe",
            @"%ProgramFiles(x86)%\teraterm\ttermpro.exe", @"%ProgramFiles%\teraterm\ttermpro.exe");
    }

    // Presets for the setup dialog: { label, command }. Found programs get their full path.
    public static List<string[]> Presets()
    {
        List<string[]> l = new List<string[]>();
        string putty = PuttyPath();
        string tt = TeraTermPath();
        l.Add(new string[] { "PuTTY" + (putty != null ? "" : " (not found: install it or edit the path)"),
            (putty != null ? Quote(putty) : "putty.exe") + " -serial {port} -sercfg {baud},8,n,1,N" });
        string plink = putty != null ? Path.Combine(Path.GetDirectoryName(putty), "plink.exe") : null;
        l.Add(new string[] { "PuTTY plink in Windows Terminal",
            "wt.exe " + (plink != null && File.Exists(plink) ? Quote(plink) : "plink.exe") + " -serial {port} -sercfg {baud},8,n,1,N" });
        l.Add(new string[] { "Tera Term" + (tt != null ? "" : " (not found: install it or edit the path)"),
            (tt != null ? Quote(tt) : "ttermpro.exe") + " /C={num} /BAUD={baud}" });
        l.Add(new string[] { "Custom", "" });
        return l;
    }

    public static string Expand(string template, string port, int baud)
    {
        int num = ComPorts.PortNum(port);
        return template.Replace("{port}", port).Replace("{num}", num.ToString()).Replace("{baud}", baud.ToString());
    }

    // Splits "prog args" or "\"C:\path with spaces\prog.exe\" args" and starts it. Returns an error or null.
    public static string Launch(string template, string port, int baud)
    {
        string cmd = Expand(template ?? "", port, baud).Trim();
        if (cmd.Length == 0) return "No terminal command is set.";
        string exe, args;
        if (cmd.StartsWith("\""))
        {
            int end = cmd.IndexOf('"', 1);
            if (end < 0) return "The command has an unmatched quote.";
            exe = cmd.Substring(1, end - 1);
            args = cmd.Substring(end + 1).Trim();
        }
        else
        {
            int sp = cmd.IndexOf(' ');
            exe = sp < 0 ? cmd : cmd.Substring(0, sp);
            args = sp < 0 ? "" : cmd.Substring(sp + 1).Trim();
        }
        try
        {
            System.Diagnostics.ProcessStartInfo psi = new System.Diagnostics.ProcessStartInfo(exe, args);
            psi.UseShellExecute = true;
            System.Diagnostics.Process.Start(psi);
            return null;
        }
        catch (Exception ex) { return "Could not start " + exe + ": " + ex.Message; }
    }
}

// gear > Theme...: preview cards for every theme. Use one theme, or match Windows: one theme for dark
// mode and one for light mode. Picking a card applies it right away.
class ThemeForm : Form
{
    RadioButton rbOne, rbSystem;
    Button slotDark, slotLight, close;
    Label head, note;
    FlowLayoutPanel grid;
    bool editLight;   // in Match Windows mode: whether the cards pick the light mode theme
    Action<ThemeDef> show;   // applies a theme to the app and saves the settings

    // While this window is open the app shows the theme being picked, even the light mode theme while
    // Windows is dark. Closing it returns to the theme the settings call for.
    public ThemeForm(Action<ThemeDef> apply)
    {
        show = apply;
        Text = "Theme";
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Bg;
        ForeColor = Theme.Fg;
        MinimizeBox = false;
        MaximizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(724, 640);
        MinimumSize = new Size(500, 420);

        head = new Label();
        head.Text = "Theme";
        head.Font = new Font("Segoe UI Semibold", 12f);
        head.ForeColor = Theme.Purple;
        head.AutoSize = true;
        head.Location = new Point(18, 14);
        Controls.Add(head);

        rbOne = MakeRadio("Use one theme", 46);
        rbSystem = MakeRadio("Match Windows: one theme for dark mode, one for light mode", 72);

        slotDark = DarkUi.MakeButton("", 300);
        slotLight = DarkUi.MakeButton("", 300);
        slotDark.Click += delegate { editLight = false; show(Selected()); Fill(true); };
        slotLight.Click += delegate { editLight = true; show(Selected()); Fill(true); };
        Controls.Add(slotDark);
        Controls.Add(slotLight);

        note = new Label();
        note.ForeColor = Theme.Dim;
        note.AutoSize = true;
        Controls.Add(note);

        grid = new FlowLayoutPanel();
        grid.AutoScroll = true;
        grid.BackColor = Theme.Bg;
        grid.Padding = new Padding(6, 0, 0, 6);
        grid.HandleCreated += delegate { DarkUi.Scrollbars(grid); };
        Controls.Add(grid);

        close = DarkUi.MakeButton("Close", 88);
        close.DialogResult = DialogResult.Cancel;
        Controls.Add(close);
        CancelButton = close;

        rbOne.Checked = Theme.Mode != "System";
        rbSystem.Checked = Theme.Mode == "System";
        editLight = Theme.SystemLight();
        rbOne.CheckedChanged += delegate { if (rbOne.Checked) SetMode("Fixed"); };
        rbSystem.CheckedChanged += delegate { if (rbSystem.Checked) SetMode("System"); };
        Fill(true);
    }

    RadioButton MakeRadio(string text, int y)
    {
        RadioButton r = new RadioButton();
        r.Text = text;
        r.AutoSize = true;
        r.FlatStyle = FlatStyle.Flat;
        r.ForeColor = Theme.Fg;
        r.Location = new Point(20, y);
        r.Cursor = Cursors.Hand;
        Controls.Add(r);
        return r;
    }

    void SetMode(string mode)
    {
        Theme.Mode = mode;
        editLight = Theme.SystemLight();
        show(Selected());
        Fill(true);
    }

    // Called when Windows switches between light and dark while the dialog is open.
    public void Refill()
    {
        Fill(false);
    }

    ThemeDef Selected()
    {
        if (!rbSystem.Checked) return Theme.Fixed;
        return editLight ? Theme.LightPick : Theme.DarkPick;
    }

    void Fill(bool rebuild)
    {
        bool sys = rbSystem.Checked;
        bool winLight = Theme.SystemLight();
        slotDark.Visible = slotLight.Visible = sys;
        slotDark.Text = "Dark mode:  " + Theme.DarkPick.Name + (winLight ? "" : "   (now)");
        slotLight.Text = "Light mode:  " + Theme.LightPick.Name + (winLight ? "   (now)" : "");
        StyleSlot(slotDark, sys && !editLight);
        StyleSlot(slotLight, sys && editLight);
        note.Text = !sys ? "Click a theme to use it. It applies right away."
            : editLight == winLight ? "Pick the theme for " + (editLight ? "light" : "dark") + " mode. Windows is in that mode now."
            : "Previewing the " + (editLight ? "light" : "dark") + " mode theme. Windows is in " + (winLight ? "light" : "dark")
                + " mode, so its theme comes back when you close this window.";

        ThemeDef sel = Selected();
        if (rebuild)
        {
            grid.SuspendLayout();
            List<Control> old = new List<Control>();
            foreach (Control c in grid.Controls) old.Add(c);
            grid.Controls.Clear();
            foreach (Control c in old) c.Dispose();
            foreach (ThemeDef t in Theme.All)
            {
                if (sys && t.Light != editLight) continue;
                ThemeCard card = new ThemeCard(t);
                card.Click += delegate { Pick(card.Def); };
                grid.Controls.Add(card);
            }
            grid.ResumeLayout();
        }
        foreach (Control c in grid.Controls)
        {
            ThemeCard card = c as ThemeCard;
            if (card == null) continue;
            card.Selected = card.Def == sel;
            card.Invalidate();
        }
        grid.BackColor = Theme.Bg;
        if (grid.IsHandleCreated) DarkUi.Scrollbars(grid);
        LayoutAll();
    }

    void StyleSlot(Button b, bool on)
    {
        b.BackColor = on ? Theme.Line : Theme.Panel;
        b.ForeColor = on ? Theme.Fg : Theme.Dim;
        b.FlatAppearance.BorderSize = 1;
        b.FlatAppearance.BorderColor = on ? Theme.Purple : Theme.Line;
        b.TextAlign = ContentAlignment.MiddleLeft;
        b.Padding = new Padding(8, 0, 0, 0);
    }

    void Pick(ThemeDef t)
    {
        if (!rbSystem.Checked) Theme.Fixed = t;
        else if (editLight) Theme.LightPick = t;
        else Theme.DarkPick = t;
        show(t);
        Fill(false);
    }

    void LayoutAll()
    {
        if (grid == null) return;
        int w = ClientSize.Width;
        int y = 102;
        if (rbSystem.Checked)   // not slotDark.Visible: that reads false until the form is shown
        {
            int bw = (w - 40 - 10) / 2;
            slotDark.SetBounds(20, y, bw, 30);
            slotLight.SetBounds(30 + bw, y, bw, 30);
            y += 40;
        }
        note.Location = new Point(18, y);
        y += 26;
        close.Location = new Point(w - 20 - close.Width, ClientSize.Height - 16 - close.Height);
        grid.SetBounds(12, y, w - 24, close.Top - 12 - y);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutAll();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkUi.TitleBar(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Owner != null) Icon = Owner.Icon;
        Activate();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        base.OnFormClosed(e);
        show(Theme.Wanted());   // end any preview of the mode Windows is not in
    }
}

// A small mock-up of UsbWatch drawn in one theme's colors, with its name underneath.
class ThemeCard : Control
{
    public ThemeDef Def;
    public bool Selected;
    bool hot;
    Color[] c;

    static readonly Font Mono = new Font("Consolas", 8.5f);
    static readonly Font Small = new Font("Segoe UI", 8f);
    static readonly Font NameFont = new Font("Segoe UI Semibold", 9f);

    public ThemeCard(ThemeDef t)
    {
        Def = t;
        c = Theme.ColorsOf(t);
        Size = new Size(206, 150);
        Margin = new Padding(0, 0, 8, 8);
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hot = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hot = false; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        // slots: 0 Bg, 1 Panel, 2 Line, 3 Comment, 4 Dim, 5 Fg, 6 Cyan, 7 Green, 8 Orange, 9 Pink, 10 Purple, 11 Red
        using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, ClientRectangle);
        Rectangle r = new Rectangle(3, 3, Width - 6, Height - 6);
        TextFormatFlags left = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix
            | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        TextFormatFlags right = TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        using (SolidBrush b = new SolidBrush(c[0])) g.FillRectangle(b, r);
        // title bar
        Rectangle bar = new Rectangle(r.X, r.Y, r.Width, 22);
        using (SolidBrush b = new SolidBrush(c[1])) g.FillRectangle(b, bar);
        using (SolidBrush b = new SolidBrush(c[7])) g.FillEllipse(b, bar.X + 8, bar.Y + 7, 8, 8);
        TextRenderer.DrawText(g, "UsbWatch", Small, new Rectangle(bar.X + 20, bar.Y, 80, bar.Height), c[5], left);
        TextRenderer.DrawText(g, "4 devices", Small, new Rectangle(bar.Right - 80, bar.Y, 74, bar.Height), c[4], right);

        // device rows; the second is selected
        string[] names = { "+ Dev board", "+ Keyboard", "- Flash drive", "! Unknown USB" };
        string[] ports = { "COM7", "", "", "err 43" };
        int[] cols = { 7, 7, 11, 8 };
        int y = bar.Bottom + 4;
        for (int i = 0; i < names.Length; i++)
        {
            Rectangle row = new Rectangle(r.X, y, r.Width, 17);
            if (i == 1) using (SolidBrush b = new SolidBrush(c[2])) g.FillRectangle(b, row);
            TextRenderer.DrawText(g, names[i], Mono, new Rectangle(row.X + 8, row.Y, 120, row.Height), c[cols[i]], left);
            if (ports[i].Length > 0)
                TextRenderer.DrawText(g, ports[i], Mono, new Rectangle(row.Right - 66, row.Y, 58, row.Height), i == 3 ? c[8] : c[9], right);
            y += 17;
        }

        // name strip
        Rectangle foot = new Rectangle(r.X, r.Bottom - 30, r.Width, 30);
        using (SolidBrush b = new SolidBrush(c[1])) g.FillRectangle(b, foot);
        using (SolidBrush b = new SolidBrush(c[10])) g.FillRectangle(b, foot.X, foot.Y, 4, foot.Height);
        TextRenderer.DrawText(g, Def.Name, NameFont, new Rectangle(foot.X + 12, foot.Y, foot.Width - 20, foot.Height), c[5], left);

        Color edge = Selected ? Theme.Purple : hot ? Theme.Comment : Theme.Line;
        using (Pen p = new Pen(edge, Selected ? 3f : 1f))
        {
            if (Selected) g.DrawRectangle(p, 1, 1, Width - 3, Height - 3);
            else g.DrawRectangle(p, r.X, r.Y, r.Width - 1, r.Height - 1);
        }
        if (Selected)
        {
            Rectangle tick = new Rectangle(r.Right - 22, foot.Y + 7, 16, 16);
            using (SolidBrush b = new SolidBrush(Theme.Purple)) g.FillEllipse(b, tick);
            using (Pen p = new Pen(Theme.Bg, 2f))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                g.DrawLines(p, new Point[] { new Point(tick.X + 4, tick.Y + 8), new Point(tick.X + 7, tick.Y + 11), new Point(tick.X + 12, tick.Y + 5) });
            }
        }
    }
}

// gear > Serial terminal: pick a preset or type a command, and a baud rate.
class TerminalForm : Form
{
    ComboBox preset, baud;
    TextBox cmd;
    List<string[]> presets;
    bool filling;
    public string Command;
    public int Baud;

    public TerminalForm(string current, int currentBaud, string openPort, string error)
    {
        Text = "Serial terminal";
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Bg;
        ForeColor = Theme.Fg;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 10);

        int y = 16;
        if (error != null)
        {
            Label err = new Label();
            err.Text = error;
            err.ForeColor = Theme.Orange;
            err.Location = new Point(20, y);
            err.Size = new Size(520, 34);
            Controls.Add(err);
            y += 40;
        }

        Label head = new Label();
        head.Text = "Open COM ports in your serial terminal";
        head.Font = new Font("Segoe UI Semibold", 10.5f);
        head.ForeColor = Theme.Purple;
        head.AutoSize = true;
        head.Location = new Point(18, y);
        Controls.Add(head);
        y += 30;

        Controls.Add(MakeLabel("Program", 20, y + 4));
        presets = Terminal.Presets();
        preset = new ComboBox();
        preset.DropDownStyle = ComboBoxStyle.DropDownList;
        preset.FlatStyle = FlatStyle.Flat;
        preset.BackColor = Theme.Line;
        preset.ForeColor = Theme.Fg;
        preset.Location = new Point(100, y);
        preset.Width = 440;
        foreach (string[] p in presets) preset.Items.Add(p[0]);
        Controls.Add(preset);
        y += 34;

        Controls.Add(MakeLabel("Command", 20, y + 3));
        cmd = new TextBox();
        cmd.BorderStyle = BorderStyle.FixedSingle;
        cmd.BackColor = Theme.Line;
        cmd.ForeColor = Theme.Fg;
        cmd.Location = new Point(100, y);
        cmd.Width = 440;
        Controls.Add(cmd);
        y += 30;

        Label hint = new Label();
        hint.Text = "{port} becomes COM7, {num} becomes 7, {baud} the baud rate below.";
        hint.ForeColor = Theme.Dim;
        hint.AutoSize = true;
        hint.Location = new Point(98, y);
        Controls.Add(hint);
        y += 30;

        Controls.Add(MakeLabel("Baud rate", 20, y + 4));
        baud = new ComboBox();
        baud.DropDownStyle = ComboBoxStyle.DropDown;
        baud.FlatStyle = FlatStyle.Flat;
        baud.BackColor = Theme.Line;
        baud.ForeColor = Theme.Fg;
        baud.Location = new Point(100, y);
        baud.Width = 120;
        foreach (int b in Terminal.Bauds) baud.Items.Add(b.ToString());
        baud.Text = currentBaud.ToString();
        Controls.Add(baud);
        y += 44;

        Button ok = DarkUi.MakeButton(openPort != null ? "Save and open " + openPort : "Save", openPort != null ? 150 : 88);
        Button cancel = DarkUi.MakeButton("Cancel", 88);
        cancel.Location = new Point(ClientSize.Width - 20 - 88, y);
        ok.Location = new Point(cancel.Left - 8 - ok.Width, y);
        ok.Click += delegate { Save(); };
        cancel.DialogResult = DialogResult.Cancel;
        Controls.Add(ok);
        Controls.Add(cancel);
        AcceptButton = ok;
        CancelButton = cancel;
        ClientSize = new Size(560, y + 28 + 18);

        preset.SelectedIndexChanged += delegate
        {
            if (filling || preset.SelectedIndex < 0) return;
            string c = presets[preset.SelectedIndex][1];
            if (c.Length > 0) cmd.Text = c;
            else cmd.Focus();
        };
        cmd.TextChanged += delegate { MatchPreset(); };

        filling = true;
        cmd.Text = string.IsNullOrEmpty(current) ? presets[0][1] : current;
        filling = false;
        MatchPreset();
    }

    Label MakeLabel(string text, int x, int y)
    {
        Label l = new Label();
        l.Text = text;
        l.ForeColor = Theme.Dim;
        l.AutoSize = true;
        l.Location = new Point(x, y);
        return l;
    }

    // Shows which preset the typed command matches, or Custom.
    void MatchPreset()
    {
        int idx = presets.Count - 1;
        for (int i = 0; i < presets.Count - 1; i++) if (presets[i][1] == cmd.Text) idx = i;
        filling = true;
        preset.SelectedIndex = idx;
        filling = false;
    }

    void Save()
    {
        int b;
        if (!int.TryParse(baud.Text.Trim(), out b) || b < 50 || b > 20000000)
        {
            baud.Focus();
            baud.SelectAll();
            return;
        }
        if (cmd.Text.Trim().Length == 0) { cmd.Focus(); return; }
        Command = cmd.Text.Trim();
        Baud = b;
        DialogResult = DialogResult.OK;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkUi.TitleBar(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Owner != null) Icon = Owner.Icon;
        Activate();
        cmd.Focus();
        cmd.SelectionStart = cmd.Text.Length;
    }
}

// A quiet check for a newer release: one small request to GitHub at startup and once a day.
// A newer version only marks the gear button and adds a menu item; nothing pops up.
static class UpdateCheck
{
    public const string Repo = "oodles44/UsbWatch";

    // Returns the newest release tag (like "1.6.0") or null on any failure.
    public static string Latest()
    {
        try
        {
            System.Net.ServicePointManager.SecurityProtocol |= (System.Net.SecurityProtocolType)3072;   // TLS 1.2
            using (System.Net.WebClient wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "UsbWatch-update-check");
                wc.Headers.Add("Accept", "application/vnd.github+json");
                string json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
                Match m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9]+(\\.[0-9]+){1,3})\"");
                return m.Success ? m.Groups[1].Value : null;
            }
        }
        catch { return null; }
    }

    public static bool IsNewer(string latest, string current)
    {
        try { return latest != null && new Version(latest) > new Version(current); }
        catch { return false; }
    }

    public static string ReleaseUrl(string tag) { return "https://github.com/" + Repo + "/releases/tag/v" + tag; }
}

// gear > Device nicknames: every nicknamed device plus the COM devices connected now, with edit,
// remove and clear all. Talks to the main window through the callbacks it is given.
class PortNamesForm : Form
{
    ListView view;
    Label intro;
    Button rename, remove, clearAll;
    bool confirmClear, fitting;
    Func<List<NameRow>> getRows;
    Func<string, string, bool> nameDevice;   // (id, windows name) -> changed
    Action<string> removeName;
    Action clearNames;

    public PortNamesForm(Func<List<NameRow>> getRows, Func<string, string, bool> nameDevice,
        Action<string> removeName, Action clearNames)
    {
        this.getRows = getRows;
        this.nameDevice = nameDevice;
        this.removeName = removeName;
        this.clearNames = clearNames;

        Text = "Device nicknames";
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Bg;
        ForeColor = Theme.Fg;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(720, 400);
        MinimumSize = new Size(560, 300);

        intro = new Label();
        intro.Text = "A nickname is just a label for you: UsbWatch shows it in place of the Windows name, with the current "
            + "COM number. It follows the device, not the number, and changes nothing in Windows.";
        intro.ForeColor = Theme.Dim;
        intro.Dock = DockStyle.Top;
        intro.Padding = new Padding(14, 10, 14, 10);

        view = new ListView();
        view.View = View.Details;
        view.FullRowSelect = true;
        view.MultiSelect = false;
        view.HideSelection = false;
        view.BorderStyle = BorderStyle.None;
        view.BackColor = Theme.Bg;
        view.ForeColor = Theme.Fg;
        view.HeaderStyle = ColumnHeaderStyle.Nonclickable;
        view.OwnerDraw = true;
        view.Dock = DockStyle.Fill;
        view.Columns.Add("Nickname", 180);
        view.Columns.Add("Port", 70);
        view.Columns.Add("Windows name", 260);
        view.Columns.Add("Last seen", 150);
        view.DrawColumnHeader += delegate(object s, DrawListViewColumnHeaderEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
            using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, e.Bounds.Left, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height),
                Theme.Dim, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        view.DrawItem += delegate(object s, DrawListViewItemEventArgs e) { };   // cells are drawn below
        view.DrawSubItem += delegate(object s, DrawListViewSubItemEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(e.Item.Selected ? Theme.Line : Theme.Bg)) e.Graphics.FillRectangle(b, e.Bounds);
            NameRow r = (NameRow)e.Item.Tag;
            Color c = Theme.Fg;
            if (e.ColumnIndex == 0) c = r.Label != null ? Theme.Purple : Theme.Comment;
            else if (e.ColumnIndex == 1) c = r.Connected ? Theme.Green : Theme.Dim;
            else if (e.ColumnIndex >= 2) c = Theme.Dim;
            TextRenderer.DrawText(e.Graphics, e.SubItem.Text, Font, new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height),
                c, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
        view.SelectedIndexChanged += delegate { UpdateButtons(); };
        view.DoubleClick += delegate { RenameSelected(); };
        view.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F2 || e.KeyCode == Keys.Enter) { RenameSelected(); e.Handled = true; }
            if (e.KeyCode == Keys.Delete) { RemoveSelected(); e.Handled = true; }
        };
        view.HandleCreated += delegate { DarkUi.Scrollbars(view); };
        view.Resize += delegate { FitColumns(); };
        view.ColumnWidthChanged += delegate(object s, ColumnWidthChangedEventArgs e) { if (e.ColumnIndex != 3) FitColumns(); };

        Panel foot = new Panel();
        foot.Dock = DockStyle.Bottom;
        foot.Height = 48;
        foot.BackColor = Theme.Panel;

        rename = DarkUi.MakeButton("Nickname...", 96);
        rename.Location = new Point(14, 10);
        rename.Click += delegate { RenameSelected(); };
        foot.Controls.Add(rename);

        remove = DarkUi.MakeButton("Remove nickname", 128);
        remove.Location = new Point(118, 10);
        remove.Click += delegate { RemoveSelected(); };
        foot.Controls.Add(remove);

        clearAll = DarkUi.MakeButton("Clear all nicknames", 150);
        clearAll.Location = new Point(254, 10);
        clearAll.Click += delegate { ClearAllClicked(); };
        clearAll.MouseLeave += delegate { ResetClear(); };
        foot.Controls.Add(clearAll);

        Button close = DarkUi.MakeButton("Close", 88);
        close.Location = new Point(foot.Width - 88 - 14, 10);
        close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        close.DialogResult = DialogResult.OK;
        foot.Controls.Add(close);
        CancelButton = close;

        Controls.Add(view);
        Controls.Add(intro);
        Controls.Add(foot);
        close.Location = new Point(ClientSize.Width - 88 - 14, 10);
        Resize += delegate { FitIntro(); };
        FitIntro();

        Reload(null);
        FitColumns();
    }

    // The intro grows to however many lines it wraps to, with room above and below.
    void FitIntro()
    {
        int w = Math.Max(100, ClientSize.Width - intro.Padding.Horizontal);
        Size t = TextRenderer.MeasureText(intro.Text, Font, new Size(w, 0), TextFormatFlags.WordBreak);
        intro.Height = t.Height + intro.Padding.Vertical + 6;
    }

    // The last column stretches to the right edge, so no unpainted header shows past it.
    void FitColumns()
    {
        if (fitting || view.Columns.Count < 4) return;
        fitting = true;
        int used = view.Columns[0].Width + view.Columns[1].Width + view.Columns[2].Width;
        view.Columns[3].Width = Math.Max(110, view.ClientSize.Width - used);
        fitting = false;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkUi.TitleBar(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Owner != null) Icon = Owner.Icon;
    }

    // Called by the main window when devices come or go, so ports and last-seen times stay live.
    public void RefreshRows()
    {
        NameRow r = Selected();
        int top = view.TopItem != null ? view.TopItem.Index : 0;
        Reload(r != null ? r.Id : null);
        if (view.Items.Count > 0) view.TopItem = view.Items[Math.Min(top, view.Items.Count - 1)];
    }

    NameRow Selected()
    {
        return view.SelectedItems.Count == 1 ? (NameRow)view.SelectedItems[0].Tag : null;
    }

    void Reload(string selectId)
    {
        view.BeginUpdate();
        view.Items.Clear();
        int named = 0;
        foreach (NameRow r in getRows())
        {
            if (r.Label != null) named++;
            ListViewItem it = new ListViewItem(new string[] { r.Label ?? "(no nickname)", r.Port, r.WinName, r.Seen });
            it.Tag = r;
            view.Items.Add(it);
            if (selectId != null && string.Equals(r.Id, selectId, StringComparison.OrdinalIgnoreCase)) it.Selected = true;
        }
        view.EndUpdate();
        clearAll.Enabled = named > 0;
        ResetClear();
        UpdateButtons();
    }

    void UpdateButtons()
    {
        NameRow r = Selected();
        rename.Enabled = r != null;
        rename.Text = r != null && r.Label != null ? "Edit..." : "Nickname...";
        remove.Enabled = r != null && r.Label != null;
    }

    void RenameSelected()
    {
        NameRow r = Selected();
        if (r == null) return;
        if (nameDevice(r.Id, r.WinName)) Reload(r.Id);
    }

    void RemoveSelected()
    {
        NameRow r = Selected();
        if (r == null || r.Label == null) return;
        removeName(r.Id);
        Reload(r.Id);
    }

    // Two clicks: the first arms it, the second clears. Moving off the button disarms it.
    void ClearAllClicked()
    {
        if (!confirmClear)
        {
            confirmClear = true;
            clearAll.Text = "Click again to clear";
            clearAll.BackColor = Theme.Red;
            clearAll.ForeColor = Theme.Bg;
            return;
        }
        clearNames();
        Reload(null);
    }

    void ResetClear()
    {
        confirmClear = false;
        clearAll.Text = "Clear all nicknames";
        clearAll.BackColor = Theme.Line;
        clearAll.ForeColor = Theme.Fg;
    }
}

class NoteItem
{
    public string Kind;   // Connected, Reconnected, Disconnected, Changed, Problem, Recovered
    public Dev D;
    public double Secs;   // Recovered: how long the device was in error
    public int Extra;     // interface rows (&MI_xx) folded into this composite device
}

// A small borderless Dracula popup shown in a screen corner instead of the Windows balloon. It never takes
// focus, fades in and out, pauses its timer while hovered, and a problem stays until it is clicked.
class ToastForm : Form
{
    const int WS_EX_NOACTIVATE = 0x08000000;
    const int WS_EX_TOOLWINDOW = 0x00000080;
    const int CS_DROPSHADOW = 0x00020000;
    const int WM_MOUSEACTIVATE = 0x0021;
    public const int BoxWidth = 360;   // at 100% text size

    // Text size (gear > Text size): popups scale their fonts and layout by this.
    public static float TextScale = 1f;
    static int S(int v) { return (int)Math.Round(v * TextScale); }
    static int BoxW { get { return S(BoxWidth); } }

    public static void SetScale(float s)
    {
        TextScale = s;
        HeadFont = new Font("Segoe UI", 8f * s, FontStyle.Bold);
        TitleFont = new Font("Segoe UI", 10.5f * s, FontStyle.Bold);
        LineFont = new Font("Consolas", 9f * s);
        SmallFont = new Font("Segoe UI", 8f * s);
    }

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    static Font HeadFont = new Font("Segoe UI", 8f, FontStyle.Bold);
    static Font TitleFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);
    static Font LineFont = new Font("Consolas", 9f);
    static Font SmallFont = new Font("Segoe UI", 8f);

    public Color Accent = Theme.Purple;
    public string Head = "", Title = "", Stamp = "";
    public string DevId;      // set on problems: removal or recovery of this device dismisses the popup
    public string RowId;      // list row to select when the popup is clicked
    public string CopyText;   // e.g. "COM7": adds a copy chip
    public string NameText;   // "nickname" or "edit nickname": adds a chip that calls OnName (COM devices)
    public Dev NameDev;       // the device that chip names
    public Action<ToastForm> OnName;
    public string TermPort;   // e.g. "COM7": adds a "terminal" chip that calls OnTerm
    public Action<ToastForm> OnTerm;
    public bool Sticky;       // stays until clicked
    public int DurationMs = 6000;
    public Action<ToastForm> OnOpen;
    public List<string> Lines = new List<string>();
    public List<Color> LineColors = new List<Color>();
    public List<NoteItem> Items;   // set on the activity card: the devices it currently shows
    public string ComId;           // set on a COM device's own popup: that device's ID
    public NoteItem ComItem;       // and the event it shows

    public bool IsClosing { get { return closing || IsDisposed; } }

    // Clears the content so the popup can be refilled while it is on screen (the activity card).
    // The countdown restarts; call Prepare() and Invalidate() after refilling.
    public void ResetContent()
    {
        Lines.Clear();
        LineColors.Clear();
        CopyText = null;
        NameText = null;
        NameDev = null;
        OnName = null;
        hotName = false;
        nameRect = Rectangle.Empty;
        TermPort = null;
        OnTerm = null;
        hotTerm = false;
        termRect = Rectangle.Empty;
        chipRow = false;
        RowId = null;
        DevId = null;
        Sticky = false;
        DurationMs = 6000;
        copied = false;
        hotChip = false;
        chipRect = Rectangle.Empty;
        elapsed = 0;
    }

    Rectangle closeRect, chipRect, nameRect, termRect;
    bool chipRow;   // the chips get a row of their own when they would crowd the last line
    System.Windows.Forms.Timer timer;
    int elapsed;
    bool hover, closing, hotClose, hotChip, hotName, hotTerm, copied;

    public ToastForm()
    {
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        BackColor = Theme.Bg;
        DoubleBuffered = true;
        Cursor = Cursors.Hand;
        Opacity = 0;
        timer = new System.Windows.Forms.Timer();
        timer.Interval = 30;
        timer.Tick += delegate { Step(); };
    }

    public void AddLine(string text, Color c)
    {
        Lines.Add(text);
        LineColors.Add(c);
    }

    // Call once all fields are set: sizes the popup and lays out the close button and copy chip.
    public void Prepare()
    {
        int h = S(50) + S(17) * Lines.Count + S(12);
        int cw = CopyText != null ? TextRenderer.MeasureText("copy " + CopyText, SmallFont).Width + S(14) : 0;
        int tw = TermPort != null ? TextRenderer.MeasureText("terminal", SmallFont).Width + S(14) : 0;
        int nw = NameText != null ? TextRenderer.MeasureText(NameText, SmallFont).Width + S(14) : 0;
        chipRow = cw + tw + nw > S(170);
        if (chipRow) h += S(22);
        ClientSize = new Size(BoxW, h);
        closeRect = new Rectangle(BoxW - S(26), S(5), S(20), S(20));
        int right = BoxW - S(12);   // chips sit on the last line, right to left: copy, terminal, nickname
        int top = h - S(32), ch = S(20);
        if (cw > 0)
        {
            chipRect = new Rectangle(right - cw, top, cw, ch);
            right = chipRect.Left - S(6);
        }
        if (tw > 0)
        {
            termRect = new Rectangle(right - tw, top, tw, ch);
            right = termRect.Left - S(6);
        }
        if (nw > 0) nameRect = new Rectangle(right - nw, top, nw, ch);
    }

    // Left edge of the chips, so the last text line stops short of them.
    int ChipsLeft()
    {
        if (chipRow) return BoxW;
        if (NameText != null) return nameRect.Left;
        if (TermPort != null) return termRect.Left;
        if (CopyText != null) return chipRect.Left;
        return BoxW;
    }

    protected override bool ShowWithoutActivation { get { return true; } }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW;
            cp.ClassStyle |= CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            int round = 2;   // DWMWCP_ROUND: rounded corners on Windows 11, ignored elsewhere
            DwmSetWindowAttribute(Handle, 33, ref round, 4);
        }
        catch { }
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        timer.Start();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        timer.Stop();
        timer.Dispose();
        base.OnFormClosed(e);
    }

    public void Dismiss()
    {
        closing = true;
        timer.Start();
    }

    void Step()
    {
        if (closing)
        {
            Opacity = Math.Max(0.0, Opacity - 0.2);
            if (Opacity <= 0.05) { timer.Stop(); Close(); }
            return;
        }
        if (Opacity < 1.0) Opacity = Math.Min(1.0, Opacity + 0.2);
        if (hover || Sticky || DurationMs <= 0) return;
        elapsed += timer.Interval;
        if (elapsed >= DurationMs) { Dismiss(); return; }
        Invalidate(new Rectangle(0, Height - 3, Width, 3));   // countdown bar
    }

    // Clicks must not steal focus from whatever the user is typing in.
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE) { m.Result = (IntPtr)3; return; }   // MA_NOACTIVATE
        base.WndProc(ref m);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        hover = true;
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = false;
        hotClose = false;
        hotChip = false;
        hotName = false;
        hotTerm = false;
        if (!Sticky && DurationMs > 0) elapsed = Math.Min(elapsed, Math.Max(0, DurationMs - 2500));
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        bool c = closeRect.Contains(e.Location);
        bool k = CopyText != null && chipRect.Contains(e.Location);
        bool n = NameText != null && nameRect.Contains(e.Location);
        bool tm = TermPort != null && termRect.Contains(e.Location);
        if (c != hotClose || k != hotChip || n != hotName || tm != hotTerm)
        {
            hotClose = c;
            hotChip = k;
            hotName = n;
            hotTerm = tm;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Right) { Dismiss(); return; }
        if (e.Button != MouseButtons.Left) return;
        if (closeRect.Contains(e.Location)) { Dismiss(); return; }
        if (CopyText != null && chipRect.Contains(e.Location))
        {
            try { Clipboard.SetText(CopyText); } catch { }
            copied = true;
            Invalidate();
            return;
        }
        if (TermPort != null && termRect.Contains(e.Location))
        {
            Action<ToastForm> term = OnTerm;
            Dismiss();
            if (term != null) term(this);
            return;
        }
        if (NameText != null && nameRect.Contains(e.Location))
        {
            Action<ToastForm> name = OnName;
            Dismiss();
            if (name != null) name(this);
            return;
        }
        Action<ToastForm> open = OnOpen;
        Dismiss();
        if (open != null) open(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        TextFormatFlags tf = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        using (Pen p = new Pen(Theme.Line)) g.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        using (SolidBrush b = new SolidBrush(Accent)) g.FillRectangle(b, 0, 0, 5, Height);

        TextRenderer.DrawText(g, Head, HeadFont, new Rectangle(S(16), S(6), S(200), S(18)), Accent, tf);
        TextRenderer.DrawText(g, Stamp, SmallFont, new Rectangle(BoxW - S(106), S(6), S(76), S(18)), Theme.Comment,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

        using (Pen xp = new Pen(hotClose ? Theme.Fg : Theme.Comment, 1.5f))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int cx = closeRect.X + S(6), cy = closeRect.Y + S(6), xs = S(8);
            g.DrawLine(xp, cx, cy, cx + xs, cy + xs);
            g.DrawLine(xp, cx + xs, cy, cx, cy + xs);
            g.SmoothingMode = SmoothingMode.Default;
        }

        TextRenderer.DrawText(g, Title, TitleFont, new Rectangle(S(16), S(26), BoxW - S(30), S(22)), Theme.Fg, tf);

        for (int i = 0; i < Lines.Count; i++)
        {
            Rectangle lr = new Rectangle(S(16), S(50) + S(17) * i, BoxW - S(30), S(17));
            if (i == Lines.Count - 1 && ChipsLeft() < BoxW) lr.Width = ChipsLeft() - lr.Left - S(8);
            TextRenderer.DrawText(g, Lines[i], LineFont, lr, LineColors[i], tf);
        }

        if (CopyText != null)
        {
            Color cc = copied ? Theme.Green : (hotChip ? Theme.PurpleHi : Theme.Purple);
            using (Pen cp = new Pen(cc)) g.DrawRectangle(cp, chipRect.X, chipRect.Y, chipRect.Width - 1, chipRect.Height - 1);
            TextRenderer.DrawText(g, copied ? "copied" : "copy " + CopyText, SmallFont, chipRect, cc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        if (TermPort != null)
        {
            Color tc = hotTerm ? Theme.PurpleHi : Theme.Purple;
            using (Pen tp = new Pen(tc)) g.DrawRectangle(tp, termRect.X, termRect.Y, termRect.Width - 1, termRect.Height - 1);
            TextRenderer.DrawText(g, "terminal", SmallFont, termRect, tc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        if (NameText != null)
        {
            Color nc = hotName ? Theme.PurpleHi : Theme.Purple;
            using (Pen np = new Pen(nc)) g.DrawRectangle(np, nameRect.X, nameRect.Y, nameRect.Width - 1, nameRect.Height - 1);
            TextRenderer.DrawText(g, NameText, SmallFont, nameRect, nc,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
        }

        if (!Sticky && DurationMs > 0)
        {
            double frac = Math.Max(0.0, 1.0 - (double)elapsed / DurationMs);
            using (SolidBrush pb = new SolidBrush(Color.FromArgb(150, Accent)))
                g.FillRectangle(pb, 0, Height - 2, (int)(Width * frac), 2);
        }
    }
}

class DarkColors : ProfessionalColorTable
{
    public override Color MenuItemSelected { get { return Theme.Line; } }
    public override Color MenuItemSelectedGradientBegin { get { return Theme.Line; } }
    public override Color MenuItemSelectedGradientEnd { get { return Theme.Line; } }
    public override Color MenuItemBorder { get { return Theme.Line; } }
    public override Color MenuBorder { get { return Theme.Line; } }
    public override Color ToolStripDropDownBackground { get { return Theme.Panel; } }
    public override Color ImageMarginGradientBegin { get { return Theme.Panel; } }
    public override Color ImageMarginGradientMiddle { get { return Theme.Panel; } }
    public override Color ImageMarginGradientEnd { get { return Theme.Panel; } }
    public override Color SeparatorDark { get { return Theme.Line; } }
    public override Color SeparatorLight { get { return Theme.Line; } }
}

class DarkRenderer : ToolStripProfessionalRenderer
{
    public DarkRenderer() : base(new DarkColors()) { RoundedEdges = false; }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        using (SolidBrush b = new SolidBrush(e.BackColor)) e.Graphics.FillRectangle(b, e.AffectedBounds);
    }

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        if (!(e.ToolStrip is StatusStrip)) base.OnRenderToolStripBorder(e);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Theme.Dim;
        base.OnRenderArrow(e);
    }

    // Custom check mark so toggled menu items read clearly on the dark background.
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        Rectangle r = e.ImageRectangle;
        Graphics g = e.Graphics;
        SmoothingMode old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen p = new Pen(Theme.Green, 2f))
        {
            p.StartCap = LineCap.Round;
            p.EndCap = LineCap.Round;
            p.LineJoin = LineJoin.Round;
            g.DrawLines(p, new Point[] {
                new Point(r.X + 5, r.Y + r.Height / 2),
                new Point(r.X + r.Width / 2 - 1, r.Y + r.Height - 6),
                new Point(r.X + r.Width - 5, r.Y + 5)
            });
        }
        g.SmoothingMode = old;
    }
}

class DarkList : ListView
{
    public DarkList()
    {
        DoubleBuffered = true;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint, true);
    }
}

class AboutForm : Form
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    RichTextBox rt;

    public AboutForm()
    {
        Text = "About UsbWatch";
        Font = new Font("Segoe UI", 9f);
        BackColor = Theme.Bg;
        ForeColor = Theme.Fg;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 542);

        Panel head = new Panel();
        head.Dock = DockStyle.Top;
        head.Height = 98;
        head.BackColor = Theme.Panel;
        head.Paint += delegate(object s, PaintEventArgs e)
        {
            using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, head.Height - 1, head.Width, head.Height - 1);
        };

        Label title = new Label();
        title.Text = "UsbWatch";
        title.AutoSize = true;
        title.Font = new Font("Segoe UI Semibold", 16f);
        title.ForeColor = Theme.Purple;
        title.Location = new Point(20, 8);
        head.Controls.Add(title);

        Label ver = new Label();
        ver.Text = "Live USB device monitor   \u00B7   v" + BuildInfo.Version + "  (build " + BuildInfo.Stamp + ")";
        ver.AutoSize = true;
        ver.ForeColor = Theme.Cyan;
        ver.Location = new Point(23, 46);
        head.Controls.Add(ver);

        // Author credit with a clickable link to the project page.
        const string RepoUrl = "https://github.com/oodles44/UsbWatch";
        string creditPrefix = "Created by Dakota M   \u00B7   ";
        string creditLink = "github.com/oodles44/UsbWatch";
        LinkLabel credit = new LinkLabel();
        credit.Text = creditPrefix + creditLink;
        credit.LinkArea = new LinkArea(creditPrefix.Length, creditLink.Length);
        credit.AutoSize = true;
        credit.ForeColor = Theme.Dim;
        credit.LinkColor = Theme.Cyan;
        credit.ActiveLinkColor = Theme.Pink;
        credit.VisitedLinkColor = Theme.Cyan;
        credit.LinkBehavior = LinkBehavior.HoverUnderline;
        credit.BackColor = Theme.Panel;
        credit.Location = new Point(23, 70);
        credit.LinkClicked += delegate
        {
            try { System.Diagnostics.Process.Start(RepoUrl); } catch { }
        };
        head.Controls.Add(credit);

        Panel foot = new Panel();
        foot.Dock = DockStyle.Bottom;
        foot.Height = 48;
        foot.BackColor = Theme.Panel;

        // Support link on the left of the footer (the Close button sits on the right).
        const string SupportUrl = "https://buymeacoffee.com/oodles44";
        string supportPrefix = "Enjoying UsbWatch?  ";
        string supportLink = "Buy me a coffee";
        LinkLabel support = new LinkLabel();
        support.Text = supportPrefix + supportLink;
        support.LinkArea = new LinkArea(supportPrefix.Length, supportLink.Length);
        support.AutoSize = true;
        support.ForeColor = Theme.Dim;
        support.LinkColor = Theme.Cyan;
        support.ActiveLinkColor = Theme.Pink;
        support.VisitedLinkColor = Theme.Cyan;
        support.LinkBehavior = LinkBehavior.HoverUnderline;
        support.BackColor = Theme.Panel;
        support.Location = new Point(20, 16);
        support.LinkClicked += delegate
        {
            try { System.Diagnostics.Process.Start(SupportUrl); } catch { }
        };
        foot.Controls.Add(support);

        Button close = new Button();
        close.Text = "Close";
        close.FlatStyle = FlatStyle.Flat;
        close.FlatAppearance.BorderSize = 0;
        close.FlatAppearance.MouseOverBackColor = Theme.Comment;
        close.FlatAppearance.MouseDownBackColor = Theme.Purple;
        close.BackColor = Theme.Line;
        close.ForeColor = Theme.Fg;
        close.Size = new Size(88, 28);
        close.Location = new Point(foot.Width - close.Width - 16, 10);
        close.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        close.Cursor = Cursors.Hand;
        close.DialogResult = DialogResult.OK;
        foot.Controls.Add(close);
        AcceptButton = close;
        CancelButton = close;

        Panel body = new Panel();
        body.Dock = DockStyle.Fill;
        body.BackColor = Theme.Bg;
        body.Padding = new Padding(20, 14, 10, 10);

        rt = new RichTextBox();
        rt.Dock = DockStyle.Fill;
        rt.ReadOnly = true;
        rt.BorderStyle = BorderStyle.None;
        rt.BackColor = Theme.Bg;
        rt.ForeColor = Theme.Fg;
        rt.Font = new Font("Segoe UI", 9.5f);
        rt.ScrollBars = RichTextBoxScrollBars.Vertical;
        rt.DetectUrls = false;
        rt.TabStop = false;
        rt.HandleCreated += delegate
        {
            try { SetWindowTheme(rt.Handle, Theme.ScrollTheme, null); } catch { }
        };
        body.Controls.Add(rt);

        // Dock order: Fill first, then the edges.
        Controls.Add(body);
        Controls.Add(head);
        Controls.Add(foot);

        FillChangelog();
    }

    void AppendRun(string text, Color color, Font font, int indent, int hanging)
    {
        rt.SelectionStart = rt.TextLength;
        rt.SelectionLength = 0;
        rt.SelectionColor = color;
        rt.SelectionFont = font;
        rt.SelectionIndent = indent;
        rt.SelectionHangingIndent = hanging;
        rt.SelectedText = text;
    }

    // CHANGELOG.md is embedded into the exe by Build.bat (resource name UsbWatch.CHANGELOG.md).
    static string[] ReadChangelogLines()
    {
        try
        {
            using (Stream s = System.Reflection.Assembly.GetExecutingAssembly()
                       .GetManifestResourceStream("UsbWatch.CHANGELOG.md"))
            {
                if (s == null) return null;
                using (StreamReader r = new StreamReader(s, Encoding.UTF8))
                    return r.ReadToEnd().Replace("\r", "").Split('\n');
            }
        }
        catch { return null; }
    }

    // Format: "## <version>" starts an entry and "- " lines are its bullets. Anything else in the
    // file (the title, intro text, blank lines) is for GitHub readers and is skipped here.
    void FillChangelog()
    {
        Font head = new Font("Segoe UI Semibold", 10.5f);
        Font body = new Font("Segoe UI", 9.5f);
        AppendRun("Changelog\n\n", Theme.Pink, new Font("Segoe UI Semibold", 12f), 0, 0);

        string[] lines = ReadChangelogLines();
        if (lines == null)
        {
            AppendRun("The changelog is not available in this build.\n", Theme.Dim, body, 0, 0);
            rt.Select(0, 0);
            return;
        }

        bool inEntry = false;
        foreach (string raw in lines)
        {
            string line = raw.TrimEnd();
            if (line.StartsWith("## "))
            {
                if (inEntry) AppendRun("\n", Theme.Fg, body, 0, 0);   // gap between entries
                // "## [1.0.0] - 2026-11-11" is shown as "1.0.0 - 2026-11-11"
                string title = line.Substring(3).Trim().Replace("[", "").Replace("]", "");
                AppendRun(title + "\n", Theme.Purple, head, 0, 0);
                inEntry = true;
            }
            else if (line.StartsWith("- ") || line.StartsWith("* "))
            {
                AppendRun("\u2022  " + line.Substring(2).Trim() + "\n", Theme.Fg, body, 6, 16);
            }
        }
        rt.Select(0, 0);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkUi.TitleBar(Handle);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        if (Owner != null) Icon = Owner.Icon;
        rt.Select(0, 0);
        ActiveControl = null;
    }
}

// "Start with Windows": a per-user Run-key value (no admin rights needed) that launches the exe with
// --tray. The registry is the source of truth, so this is deliberately NOT stored in UsbWatch.ini:
// that way the checkmark stays correct if the user turns it off in Task Manager > Startup apps.
static class Startup
{
    const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ApprovedPath = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";
    const string ValueName = "UsbWatch";

    static string Command()
    {
        return "\"" + Application.ExecutablePath + "\" --tray";
    }

    public static bool IsEnabled()
    {
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunPath))
                if (k == null || k.GetValue(ValueName) == null) return false;
            // Windows records "disabled in Task Manager / Settings" here: first byte 03 (or 07).
            using (Microsoft.Win32.RegistryKey a = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ApprovedPath))
            {
                if (a != null)
                {
                    byte[] b = a.GetValue(ValueName) as byte[];
                    if (b != null && b.Length > 0 && (b[0] & 1) == 1) return false;
                }
            }
            return true;
        }
        catch { return false; }
    }

    public static bool Set(bool on)
    {
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunPath))
            {
                if (on) k.SetValue(ValueName, Command());
                else k.DeleteValue(ValueName, false);
            }
            // Clear any "disabled" flag so the choice made here wins.
            using (Microsoft.Win32.RegistryKey a = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(ApprovedPath, true))
                if (a != null) a.DeleteValue(ValueName, false);
            return true;
        }
        catch { return false; }
    }

    // If autostart is on but points at an old location (exe moved or rebuilt elsewhere), repoint it.
    public static void Refresh()
    {
        try
        {
            using (Microsoft.Win32.RegistryKey k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunPath, true))
            {
                if (k == null) return;
                string cur = k.GetValue(ValueName) as string;
                if (cur != null && cur != Command()) k.SetValue(ValueName, Command());
            }
        }
        catch { }
    }
}

class MainForm : Form
{
    const int WM_DEVICECHANGE = 0x0219;
    const int MaxRows = 2000;

    // A second launch broadcasts this registered message so the running copy comes to the front.
    static readonly int ShowMsg = (int)RegisterWindowMessage("UsbWatch.ShowWindow");

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern uint RegisterWindowMessage(string name);

    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    static extern int SetWindowTheme(IntPtr hWnd, string appName, string idList);

    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    static readonly Dictionary<int, string> Problems = new Dictionary<int, string> {
        {1, "not configured"}, {10, "cannot start"}, {12, "resource conflict"},
        {14, "restart required"}, {18, "reinstall drivers"}, {22, "disabled"},
        {24, "not present or drivers missing"}, {41, "driver loaded but device not found"},
        {48, "blocked from starting"}, {51, "waiting on another device"},
        {28, "drivers not installed"}, {31, "not working properly"},
        {37, "driver returned failure"},
        {43, "reported problems (enumeration failure)"},
        {52, "driver signature problem"}
    };

    ListView list;
    Label hint, lblDot;
    ToolStripStatusLabel lblCount, lblProblems, lblLast;
    // Settings-menu toggles (saved to the ini). Pause stays a toolbar chip: it's used live.
    ToolStripMenuItem cbUsbOnly, cbHideIf, cbNotify, cbAuto, cbLog, cbTop, cbTray;
    ToolStripMenuItem cbStartup;    // not in SavedItems(): its state lives in the registry
    // Notification options (gear > Notification options)
    ToolStripMenuItem cbPopup, cbInFront, cbSticky, cbSound, nConn, nDisc, nProb, notifyMenuItem, miClearMuted, miTest;
    ToolStripDropDownMenu notifySub;
    ToolStripItem muteItem;
    HashSet<string> muted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);   // muted VID:PIDs (notifications only)
    Dictionary<string, PortLabel> labels = new Dictionary<string, PortLabel>(StringComparer.OrdinalIgnoreCase);   // device nicknames by instance ID
    ToolStripItem nameItem;
    PortNamesForm namesForm;   // the open Device nicknames window, refreshed as devices change
    bool nameDialogOpen, namesWindowOpen, cleanupOpen, termDialogOpen;
    string termCmd;                  // serial terminal command template (gear > Serial terminal)
    int termBaud = 115200;
    ToolStripItem termItem;
    ContextMenuStrip trayMenuRef;
    ToolStripMenuItem cbUpdates, miUpdate;
    ToolStripSeparator updateSep;
    string updateTag;                // newer release found by the update check, or null
    Button gearButton;
    ToolTip gearTip;
    System.Windows.Forms.Timer updateTimer;   // the tray menu and popups stay clickable while a dialog is up
    List<ToastForm> toasts = new List<ToastForm>();
    const int MaxToasts = 4;
    const int MaxCardLines = 6;   // device lines on the activity card before "+N more"
    ToastForm liveCard;           // the activity card on screen, if any: new non-error events join it
    // Popup duration and placement (gear > Notification options). Saved as PopupSeconds, PopupPosition
    // and PopupScreen in UsbWatch.ini.
    static readonly int[] DurationChoices = { 3, 5, 8, 15, 30 };
    static readonly string[] CornerKeys = { "BottomRight", "BottomLeft", "TopRight", "TopLeft" };
    int popupSecs = 5;
    int popupCorner = 2;              // index into CornerKeys; top right by default
    static readonly int[] TextSizes = { 100, 115, 130, 150, 175 };   // gear > Text size, in percent
    int textSize = 100;
    bool popupOnMouseScreen;          // false = primary screen
    ToolStripMenuItem miDuration, miPosition, miCustomDur;
    ToolStripDropDownMenu durSub;
    ToolStripTextBox customBox;       // Popup duration > Custom: type seconds, Enter applies
    const int MinPopupSecs = 1, MaxPopupSecs = 120;
    int PopupMs { get { return popupSecs * 1000; } }
    Dictionary<string, DateTime> problemSince = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, double> recoveredSecs = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, List<DateTime>> arrivalTimes = new Dictionary<string, List<DateTime>>(StringComparer.OrdinalIgnoreCase);
    Dictionary<string, DateTime> flapAlerted = new Dictionary<string, DateTime>(StringComparer.OrdinalIgnoreCase);
    const int FlapCount = 3, FlapWindowSec = 20;
    System.Media.SoundPlayer soundPlayer;
    bool syncingStartup;
    bool startHidden;               // launched with --tray: start with only the tray icon
    CheckBox cbPause;
    ContextMenuStrip settingsMenu;
    ToolStripMenuItem colMenuItem;
    ToolStripDropDownMenu colSub;
    ToolStripMenuItem[] colItems;

    // Column model. List column 0 is a slim gutter that carries the colored accent bar; columns
    // 1..7 are the data columns below, each of which can be shown or hidden from Settings > Columns.
    static readonly string[] ColNames = { "Time", "Event", "Device", "Class", "VID:PID", "Port", "Status" };
    static readonly int[] ColDefaultW = { 100, 110, 330, 95, 135, 70, 260 };
    static readonly bool[] ColDefaultOn = { true, true, true, false, false, true, true };
    const int GutterW = 16;
    int[] colW = (int[])ColDefaultW.Clone();
    bool[] colOn = (bool[])ColDefaultOn.Clone();
    bool applyingCols;
    bool wasMaximized;
    NotifyIcon tray;
    bool exiting;          // true only when the user picks Exit from the tray menu
    bool trayHintShown;    // the "still running" balloon is shown once per session
    System.Windows.Forms.Timer debounce, poll;
    Dictionary<string, Dev> prev;

    // Notification throttle (Windows balloons only; UsbWatch popups merge into the activity card instead):
    // the first change notifies immediately and starts a holdoff. Changes
    // that arrive during the holdoff are collected and sent as ONE summary toast when it ends
    // (which starts another holdoff, so a long burst keeps collapsing). A dock or hub can emit
    // events for ~4 s with ~2 s gaps, so keep this above that. List rows are never suppressed.
    const int NotifyHoldoffMs = 5000;
    bool inHoldoff;
    List<Dev> pArrived = new List<Dev>(), pRemoved = new List<Dev>(), pChanged = new List<Dev>();
    System.Windows.Forms.Timer holdoffTimer;

    int busy;
    bool pending;
    Font uiFont = new Font("Segoe UI", 9f);
    Font listFont = new Font("Consolas", 10f);
    Font listBold = new Font("Consolas", 10f, FontStyle.Bold);
    Font headFont = new Font("Segoe UI", 8.25f, FontStyle.Bold);
    string logPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UsbWatch.log");

    public MainForm(bool startInTray)
    {
        startHidden = startInTray;
        Text = "UsbWatch";
        Font = uiFont;
        BackColor = Theme.Bg;
        ForeColor = Theme.Fg;
        Size = new Size(1120, 560);
        MinimumSize = new Size(520, 260);
        StartPosition = FormStartPosition.CenterScreen;
        Icon = MakeIcon();

        // ---- list ----
        list = new DarkList();
        list.Dock = DockStyle.Fill;
        list.View = View.Details;
        list.FullRowSelect = true;
        list.GridLines = false;
        list.HideSelection = false;
        list.BorderStyle = BorderStyle.None;
        list.BackColor = Theme.Bg;
        list.ForeColor = Theme.Fg;
        list.Font = listFont;
        list.OwnerDraw = true;
        list.ShowItemToolTips = true;
        // A 1x26 image list is the classic trick for taller rows.
        ImageList rowHeight = new ImageList();
        rowHeight.ImageSize = new Size(1, 26);
        list.SmallImageList = rowHeight;
        list.Columns.Add("", GutterW);
        for (int ci = 0; ci < ColNames.Length; ci++) list.Columns.Add(ColNames[ci], ColDefaultW[ci]);
        list.ColumnWidthChanging += OnColWidthChanging;
        list.ColumnWidthChanged += OnColWidthChanged;
        list.DrawColumnHeader += DrawHeader;
        list.DrawItem += delegate(object s, DrawListViewItemEventArgs e) { };
        list.DrawSubItem += DrawCell;
        list.Resize += delegate { FitColumns(); PlaceHint(); };
        list.HandleCreated += delegate
        {
            try { SetWindowTheme(list.Handle, Theme.ScrollTheme, null); } catch { }
            // LVM_SETEXTENDEDLISTVIEWSTYLE: explicitly clear LVS_EX_GRIDLINES (0x1).
            try { SendMessage(list.Handle, 0x1036, (IntPtr)0x1, IntPtr.Zero); } catch { }
        };
        list.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.C) { CopyRows(false); e.Handled = true; }
            if (e.Control && e.KeyCode == Keys.A) { foreach (ListViewItem i in list.Items) i.Selected = true; }
        };

        ContextMenuStrip menu = new ContextMenuStrip();
        menu.Renderer = new DarkRenderer();
        menu.BackColor = Theme.Panel;
        menu.ForeColor = Theme.Fg;
        menu.ShowImageMargin = false;
        menu.Items.Add("Copy row(s)", null, delegate { CopyRows(false); });
        menu.Items.Add("Copy instance ID(s)", null, delegate { CopyRows(true); });
        menu.Items.Add(new ToolStripSeparator());
        muteItem = menu.Items.Add("Mute notifications for this device", null, delegate { MuteSelected(); });
        nameItem = menu.Items.Add("Nickname this device...", null, delegate
        {
            RowInfo ri = SelectedDeviceRow();
            if (ri != null) NameDevice(ri.Id, ri.Name);
        });
        termItem = menu.Items.Add("Open in serial terminal", null, delegate
        {
            RowInfo ri = SelectedDeviceRow();
            string lp = ri != null ? LivePort(ri.Id) : null;
            if (lp != null) OpenTerminal(lp);
        });
        menu.Opening += delegate
        {
            RowInfo nr = SelectedDeviceRow();
            string live = nr != null ? LivePort(nr.Id) : null;
            termItem.Enabled = live != null;
            termItem.Text = live != null ? "Open " + live + " in serial terminal" : "Open in serial terminal";
            nameItem.Enabled = nr != null;
            if (nr == null) nameItem.Text = "Nickname this device...";
            else
            {
                Dev nd = new Dev();
                nd.Id = nr.Id;
                nd.Name = nr.Name;
                string cur = LabelOf(nr.Id), port = PortOf(nd);
                if (cur != null) nameItem.Text = "Edit nickname" + (port != null ? " for " + port : "") + " (" + cur + ")...";
                else nameItem.Text = port != null ? "Nickname " + port + "..." : "Nickname this device...";
            }
            List<string> vps = SelectedVidPids();
            muteItem.Enabled = vps.Count > 0;
            muteItem.Text = vps.Count == 1 ? "Mute notifications for " + vps[0] : "Mute notifications for this device";
        };
        foreach (ToolStripItem mi in menu.Items) { mi.BackColor = Theme.Panel; mi.ForeColor = Theme.Fg; }
        list.ContextMenuStrip = menu;

        hint = new Label();
        hint.Text = "Waiting for USB activity. Plug something in.";
        hint.AutoSize = true;
        hint.Font = new Font("Segoe UI", 11f);
        hint.ForeColor = Theme.Comment;
        hint.BackColor = Theme.Bg;
        list.Controls.Add(hint);

        // ---- header bar ----
        // Fixed-height bar (no wrapping, so buttons can never overlap): the live controls sit on
        // the left and a gear on the right opens the settings menu.
        Panel top = new Panel();
        top.Dock = DockStyle.Top;
        top.Height = 44;
        top.BackColor = Theme.Panel;
        top.Padding = new Padding(0, 0, 0, 1);   // leaves room for the bottom hairline
        top.Paint += delegate(object s, PaintEventArgs e)
        {
            using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, 0, top.Height - 1, top.Width, top.Height - 1);
        };

        FlowLayoutPanel left = new FlowLayoutPanel();
        left.Dock = DockStyle.Fill;
        left.WrapContents = false;
        left.BackColor = Theme.Panel;
        left.Padding = new Padding(14, 9, 0, 0);

        lblDot = new Label();
        lblDot.Text = "\u25CF";
        lblDot.AutoSize = true;
        lblDot.Font = new Font("Segoe UI", 12f);
        lblDot.ForeColor = Theme.Green;
        lblDot.Margin = new Padding(0, 1, 2, 0);
        left.Controls.Add(lblDot);

        Label brand = new Label();
        brand.Text = "UsbWatch";
        brand.AutoSize = true;
        brand.Font = new Font("Segoe UI Semibold", 12f);
        brand.ForeColor = Theme.Purple;
        brand.Margin = new Padding(0, 1, 18, 0);
        left.Controls.Add(brand);

        cbPause = MakeChip(left, "Pause", false);
        Button btnCurrent = MakeButton(left, "List current");
        Button btnClear = MakeButton(left, "Clear");
        btnCurrent.Click += delegate { ListCurrent(); };
        btnClear.Click += delegate { list.Items.Clear(); UpdateHint(); };

        Button btnGear = new Button();
        btnGear.Dock = DockStyle.Right;
        btnGear.Width = 48;
        btnGear.FlatStyle = FlatStyle.Flat;
        btnGear.FlatAppearance.BorderSize = 0;
        btnGear.FlatAppearance.MouseOverBackColor = Theme.Line;
        btnGear.FlatAppearance.MouseDownBackColor = Theme.Comment;
        btnGear.BackColor = Theme.Panel;
        btnGear.ForeColor = Theme.Fg;
        btnGear.Font = new Font("Segoe UI Symbol", 14f);
        btnGear.Text = "\u2699";
        btnGear.Cursor = Cursors.Hand;
        btnGear.TabStop = false;
        gearTip = new ToolTip();
        gearTip.SetToolTip(btnGear, "Settings");
        gearButton = btnGear;
        btnGear.Paint += delegate(object s, PaintEventArgs e)
        {
            if (updateTag == null) return;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(Theme.Green)) e.Graphics.FillEllipse(b, btnGear.Width - 15, 9, 7, 7);
        };
        btnGear.Click += delegate
        {
            settingsMenu.Show(btnGear, new Point(btnGear.Width, btnGear.Height), ToolStripDropDownDirection.BelowLeft);
        };

        // Dock order: the Fill panel is added first so the gear claims its edge before it.
        top.Controls.Add(left);
        top.Controls.Add(btnGear);

        // ---- settings menu (gear) ----
        settingsMenu = new ContextMenuStrip();
        settingsMenu.Renderer = new DarkRenderer();
        settingsMenu.BackColor = Theme.Panel;
        settingsMenu.ForeColor = Theme.Fg;
        settingsMenu.ShowImageMargin = false;
        settingsMenu.ShowCheckMargin = true;
        miUpdate = new ToolStripMenuItem("Update available");
        miUpdate.BackColor = Theme.Panel;
        miUpdate.ForeColor = Theme.Green;
        miUpdate.Visible = false;
        miUpdate.Click += delegate
        {
            if (updateTag == null) return;
            try { System.Diagnostics.Process.Start(UpdateCheck.ReleaseUrl(updateTag)); } catch { }
        };
        settingsMenu.Items.Add(miUpdate);
        updateSep = new ToolStripSeparator();
        updateSep.Visible = false;
        settingsMenu.Items.Add(updateSep);
        cbUsbOnly = AddToggle(settingsMenu.Items, "USB devices only", true);
        cbHideIf = AddToggle(settingsMenu.Items, "Hide sub-interfaces", false);
        cbNotify = AddToggle(settingsMenu.Items, "Notifications", true);
        cbAuto = AddToggle(settingsMenu.Items, "Auto-scroll", true);
        cbLog = AddToggle(settingsMenu.Items, "Log to file", false);
        cbTop = AddToggle(settingsMenu.Items, "Always on top", false);
        cbTray = AddToggle(settingsMenu.Items, "Close to tray", true);
        cbStartup = AddToggle(settingsMenu.Items, "Start with Windows (in tray)", false);
        cbUpdates = AddToggle(settingsMenu.Items, "Check for updates", true);

        notifyMenuItem = new ToolStripMenuItem("Notification options");
        notifyMenuItem.BackColor = Theme.Panel;
        notifyMenuItem.ForeColor = Theme.Fg;
        notifySub = (ToolStripDropDownMenu)notifyMenuItem.DropDown;
        notifySub.Renderer = new DarkRenderer();
        notifySub.BackColor = Theme.Panel;
        notifySub.ForeColor = Theme.Fg;
        notifySub.ShowImageMargin = false;
        notifySub.ShowCheckMargin = true;
        cbPopup = AddToggle(notifySub.Items, "UsbWatch popups (off = Windows balloons)", true);
        cbInFront = AddToggle(notifySub.Items, "Show popups while UsbWatch is open", false);
        cbSticky = AddToggle(notifySub.Items, "Problems stay until clicked", true);
        cbSound = AddToggle(notifySub.Items, "Play a sound", false);

        string[] durLabels = new string[DurationChoices.Length];
        for (int i = 0; i < DurationChoices.Length; i++)
            durLabels[i] = DurationChoices[i] + " seconds" + (DurationChoices[i] == 5 ? " (default)" : "");
        miDuration = NewSubmenu("Popup duration");
        AddChoices((ToolStripDropDownMenu)miDuration.DropDown, durLabels,
            delegate { return Array.IndexOf(DurationChoices, popupSecs); },
            delegate(int i)
            {
                popupSecs = DurationChoices[i];
                PreviewPopup("Popups stay " + popupSecs + " seconds", "Hover a popup to keep it open.");
            });
        durSub = (ToolStripDropDownMenu)miDuration.DropDown;
        durSub.Items.Add(new ToolStripSeparator());
        miCustomDur = new ToolStripMenuItem("Custom...");
        miCustomDur.BackColor = Theme.Panel;
        miCustomDur.ForeColor = Theme.Fg;
        miCustomDur.Click += delegate { customBox.Focus(); customBox.SelectAll(); };   // KeepMenuOpen keeps it open
        durSub.Items.Add(miCustomDur);
        customBox = new ToolStripTextBox();
        customBox.AutoSize = false;
        customBox.Width = 90;
        customBox.MaxLength = 3;
        customBox.BackColor = Theme.Bg;
        customBox.ForeColor = Theme.Fg;
        customBox.BorderStyle = BorderStyle.FixedSingle;
        customBox.ToolTipText = "Seconds, " + MinPopupSecs + " to " + MaxPopupSecs + ". Press Enter to apply.";
        customBox.KeyDown += OnCustomDurationKey;
        customBox.TextChanged += delegate { customBox.ForeColor = Theme.Fg; };
        durSub.Items.Add(customBox);
        durSub.Opening += delegate
        {
            bool custom = Array.IndexOf(DurationChoices, popupSecs) < 0;
            miCustomDur.Checked = custom;
            miCustomDur.Text = custom ? "Custom: " + popupSecs + " seconds" : "Custom...";
            customBox.Text = popupSecs.ToString();
            customBox.ForeColor = Theme.Fg;
        };
        durSub.Closing += KeepMenuOpen;
        notifySub.Items.Add(miDuration);

        miPosition = NewSubmenu("Popup position");
        ToolStripDropDownMenu posSub = (ToolStripDropDownMenu)miPosition.DropDown;
        AddChoices(posSub, new string[] { "Bottom right", "Bottom left", "Top right (default)", "Top left" },
            delegate { return popupCorner; },
            delegate(int i) { popupCorner = i; PreviewPopup("Popups appear here", "Newest nearest the corner."); });
        posSub.Items.Add(new ToolStripSeparator());
        AddChoices(posSub, new string[] { "Primary screen", "Screen with the mouse" },
            delegate { return popupOnMouseScreen ? 1 : 0; },
            delegate(int i) { popupOnMouseScreen = i == 1; PreviewPopup("Popups appear here", popupOnMouseScreen ? "On whichever screen the mouse is on." : "Always on the primary screen."); });
        notifySub.Items.Add(miPosition);
        notifySub.Opening += delegate
        {
            miDuration.Enabled = cbPopup.Checked;   // Windows balloons decide their own time and place
            miPosition.Enabled = cbPopup.Checked;
        };
        notifySub.Items.Add(new ToolStripSeparator());
        nConn = AddToggle(notifySub.Items, "Notify on connect", true);
        nDisc = AddToggle(notifySub.Items, "Notify on disconnect", true);
        nProb = AddToggle(notifySub.Items, "Notify on problems and changes", true);
        notifySub.Items.Add(new ToolStripSeparator());
        miClearMuted = new ToolStripMenuItem("Clear muted devices");
        miClearMuted.BackColor = Theme.Panel;
        miClearMuted.ForeColor = Theme.Fg;
        miClearMuted.Click += delegate { muted.Clear(); SaveSettings(); };
        miTest = new ToolStripMenuItem("Send test notification");
        miTest.BackColor = Theme.Panel;
        miTest.ForeColor = Theme.Fg;
        miTest.Click += delegate { TestNotifications(); };
        notifySub.Items.Add(miTest);
        notifySub.Items.Add(miClearMuted);
        settingsMenu.Items.Insert(settingsMenu.Items.IndexOf(cbNotify) + 1, notifyMenuItem);
        settingsMenu.Items.Add(new ToolStripSeparator());

        colMenuItem = new ToolStripMenuItem("Columns");
        colMenuItem.BackColor = Theme.Panel;
        colMenuItem.ForeColor = Theme.Fg;
        colSub = (ToolStripDropDownMenu)colMenuItem.DropDown;
        colSub.Renderer = new DarkRenderer();
        colSub.BackColor = Theme.Panel;
        colSub.ForeColor = Theme.Fg;
        colSub.ShowImageMargin = false;
        colSub.ShowCheckMargin = true;
        colItems = new ToolStripMenuItem[ColNames.Length];
        for (int ci = 0; ci < ColNames.Length; ci++)
        {
            int idx = ci;
            colItems[ci] = AddToggle(colSub.Items, ColNames[ci], ColDefaultOn[ci]);
            colItems[ci].CheckedChanged += delegate { OnColumnToggled(idx); };
        }
        settingsMenu.Items.Add(colMenuItem);
        ToolStripMenuItem miTheme = new ToolStripMenuItem("Theme...");
        miTheme.BackColor = Theme.Panel;
        miTheme.ForeColor = Theme.Fg;
        miTheme.Click += delegate { ShowThemeDialog(); };
        settingsMenu.Items.Add(miTheme);
        string[] sizeLabels = new string[TextSizes.Length];
        for (int i = 0; i < TextSizes.Length; i++) sizeLabels[i] = TextSizes[i] + "%" + (TextSizes[i] == 100 ? " (default)" : "");
        ToolStripMenuItem miSize = NewSubmenu("Text size");
        AddChoices((ToolStripDropDownMenu)miSize.DropDown, sizeLabels,
            delegate { return Array.IndexOf(TextSizes, textSize); },
            delegate(int i)
            {
                ApplyTextSize(TextSizes[i]);
                PreviewPopup("Text size " + textSize + "%", "Popups and the device list use this size.");
            });
        settingsMenu.Items.Add(miSize);
        ToolStripMenuItem miNames = new ToolStripMenuItem("Device nicknames...");
        miNames.BackColor = Theme.Panel;
        miNames.ForeColor = Theme.Fg;
        miNames.Click += delegate { ShowPortNames(); };
        settingsMenu.Items.Add(miNames);
        ToolStripMenuItem miCom = new ToolStripMenuItem("Clean up COM ports...");
        miCom.BackColor = Theme.Panel;
        miCom.ForeColor = Theme.Fg;
        miCom.Click += delegate { ShowComCleanup(); };
        settingsMenu.Items.Add(miCom);
        ToolStripMenuItem miTerm = new ToolStripMenuItem("Serial terminal...");
        miTerm.BackColor = Theme.Panel;
        miTerm.ForeColor = Theme.Fg;
        miTerm.Click += delegate { ShowTerminalSetup(null, null); };
        settingsMenu.Items.Add(miTerm);
        settingsMenu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem miCopyAll = new ToolStripMenuItem("Copy all rows");
        miCopyAll.BackColor = Theme.Panel;
        miCopyAll.ForeColor = Theme.Fg;
        miCopyAll.Click += delegate { CopyRows(false, true); };
        settingsMenu.Items.Add(miCopyAll);
        settingsMenu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem miAbout = new ToolStripMenuItem("About UsbWatch...");
        miAbout.BackColor = Theme.Panel;
        miAbout.ForeColor = Theme.Fg;
        miAbout.Click += delegate { ShowAbout(); };
        settingsMenu.Items.Add(miAbout);

        // Keep the menu open while toggling checkable items so several can be changed in one visit.
        settingsMenu.Closing += KeepMenuOpen;
        colSub.Closing += KeepMenuOpen;
        notifySub.Closing += KeepMenuOpen;

        // Start with Windows: re-read the registry each time the menu opens, write it on change.
        settingsMenu.Opening += delegate
        {
            syncingStartup = true;
            cbStartup.Checked = Startup.IsEnabled();
            syncingStartup = false;
            miClearMuted.Text = muted.Count > 0 ? "Clear muted devices (" + muted.Count + ")" : "Clear muted devices";
            miClearMuted.Enabled = muted.Count > 0;
        };
        cbStartup.CheckedChanged += delegate
        {
            if (syncingStartup) return;
            if (!Startup.Set(cbStartup.Checked))
            {
                syncingStartup = true;
                cbStartup.Checked = Startup.IsEnabled();   // write failed: show the real state
                syncingStartup = false;
            }
        };

        cbUsbOnly.CheckedChanged += delegate { prev = null; RequestRefresh(); };
        cbTop.CheckedChanged += delegate { TopMost = cbTop.Checked; };
        cbAuto.CheckedChanged += delegate { if (cbAuto.Checked && list.Items.Count > 0) list.EnsureVisible(0); };
        cbPause.CheckedChanged += delegate { if (!cbPause.Checked) RequestRefresh(); SetPausedState(); };

        // ---- status bar ----
        StatusStrip status = new StatusStrip();
        status.Renderer = new DarkRenderer();
        status.BackColor = Theme.Panel;
        status.SizingGrip = false;
        status.Padding = new Padding(8, 0, 8, 0);
        lblCount = new ToolStripStatusLabel("Starting...");
        lblCount.ForeColor = Theme.Cyan;
        lblProblems = new ToolStripStatusLabel("");
        lblProblems.ForeColor = Theme.Orange;
        lblProblems.Margin = new Padding(16, 3, 0, 2);
        lblLast = new ToolStripStatusLabel("");
        lblLast.ForeColor = Theme.Dim;
        lblLast.Spring = true;
        lblLast.TextAlign = ContentAlignment.MiddleRight;
        status.Items.Add(lblCount);
        status.Items.Add(lblProblems);
        status.Items.Add(lblLast);

        // Release version (from CHANGELOG.md) plus the exact build date/time, both written into
        // BuildInfo.cs by Build.bat on every build.
        ToolStripStatusLabel lblVer = new ToolStripStatusLabel("v" + BuildInfo.Version + " (build " + BuildInfo.Stamp + ")");
        lblVer.ForeColor = Theme.Comment;
        lblVer.Margin = new Padding(16, 3, 0, 2);
        status.Items.Add(lblVer);

        // Dock order: status (bottom), header bar (top), then the list fills the rest.
        Controls.Add(list);
        Controls.Add(top);
        Controls.Add(status);

        tray = new NotifyIcon();
        tray.Icon = Icon;
        tray.Text = "UsbWatch";
        tray.Visible = true;
        tray.DoubleClick += delegate { BringToView(); };
        tray.BalloonTipClicked += delegate { BringToView(); };

        // Right-click menu: reopen the window, or really quit (the X button only hides to the
        // tray while "Close to tray" is on).
        ContextMenuStrip trayMenu = new ContextMenuStrip();
        trayMenu.Renderer = new DarkRenderer();
        trayMenu.BackColor = Theme.Panel;
        trayMenu.ForeColor = Theme.Fg;
        trayMenu.ShowImageMargin = false;
        trayMenu.Items.Add("Show UsbWatch", null, delegate { BringToView(); });
        trayMenu.Items.Add("Device nicknames...", null, delegate { ShowPortNames(); });
        trayMenu.Items.Add("Clean up COM ports...", null, delegate { ShowComCleanup(); });
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add("Exit", null, delegate { ExitApp(); });
        foreach (ToolStripItem ti in trayMenu.Items) { ti.BackColor = Theme.Panel; ti.ForeColor = Theme.Fg; }
        tray.ContextMenuStrip = trayMenu;
        trayMenuRef = trayMenu;

        debounce = new System.Windows.Forms.Timer();
        debounce.Interval = 300;
        debounce.Tick += delegate { debounce.Stop(); RequestRefresh(); };

        holdoffTimer = new System.Windows.Forms.Timer();
        holdoffTimer.Interval = NotifyHoldoffMs;
        holdoffTimer.Tick += delegate { OnHoldoffElapsed(); };


        // Safety net: catches status changes (e.g. a driver finishing install) after the event.
        poll = new System.Windows.Forms.Timer();
        poll.Interval = 2000;
        poll.Tick += delegate { RequestRefresh(); };
        poll.Start();

        // Restore saved toggles, columns and window geometry first (the toggles' handlers apply
        // their effects), then start saving changes.
        LoadSettings();
        Microsoft.Win32.SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
        Startup.Refresh();
        ApplyColumns();
        foreach (KeyValuePair<string, ToolStripMenuItem> kv in SavedItems())
            kv.Value.CheckedChanged += delegate { SaveSettings(); };
        Resize += delegate
        {
            if (WindowState == FormWindowState.Minimized) return;
            bool max = WindowState == FormWindowState.Maximized;
            if (max != wasMaximized) { wasMaximized = max; SaveSettings(); }
        };
        ResizeEnd += delegate { SaveSettings(); };   // fires after a resize or a move drag

        Shown += delegate { FitColumns(); PlaceHint(); };
        RequestRefresh();

        updateTimer = new System.Windows.Forms.Timer();
        updateTimer.Interval = 15000;
        updateTimer.Tick += delegate
        {
            updateTimer.Interval = 24 * 60 * 60 * 1000;
            if (cbUpdates.Checked) CheckForUpdate();
        };
        updateTimer.Start();
        cbUpdates.CheckedChanged += delegate
        {
            if (cbUpdates.Checked) CheckForUpdate();
            else ShowUpdate(null);
        };
    }

    void CheckForUpdate()
    {
        Thread t = new Thread(delegate()
        {
            string tag = UpdateCheck.Latest();
            try { BeginInvoke((MethodInvoker)delegate { if (cbUpdates.Checked) ShowUpdate(tag); }); } catch { }
        });
        t.IsBackground = true;
        t.Start();
    }

    // A newer release marks the gear with a dot and adds the first menu item; nothing pops up.
    void ShowUpdate(string tag)
    {
        updateTag = UpdateCheck.IsNewer(tag, BuildInfo.Version) ? tag : null;
        miUpdate.Visible = updateSep.Visible = updateTag != null;
        if (updateTag != null) miUpdate.Text = "Update available: v" + updateTag + " (open release page)";
        gearTip.SetToolTip(gearButton, updateTag != null ? "Settings (update available: v" + updateTag + ")" : "Settings");
        gearButton.Invalidate();
    }

    // gear > Text size: scales popups and the device list (fonts and row height).
    void ApplyTextSize(int pct)
    {
        textSize = pct;
        float s = pct / 100f;
        ToastForm.SetScale(s);
        listFont = new Font("Consolas", 10f * s);
        listBold = new Font("Consolas", 10f * s, FontStyle.Bold);
        headFont = new Font("Segoe UI", 8.25f * s, FontStyle.Bold);
        list.Font = listFont;
        ImageList rowHeight = new ImageList();   // the row-height trick, as in the constructor
        rowHeight.ImageSize = new Size(1, (int)Math.Round(26 * s));
        list.SmallImageList = rowHeight;
        list.Invalidate();
    }

    // Switches every open window, menu and popup to another theme without a restart.
    void ApplyTheme(ThemeDef t)
    {
        if (t == null || t == Theme.Current) return;
        Color[] old = Theme.Snapshot();
        Theme.Use(t);
        List<Form> forms = new List<Form>();
        foreach (Form f in Application.OpenForms) forms.Add(f);
        foreach (Form f in forms)
        {
            Theme.Remap(old, f);
            if (f.IsHandleCreated) DarkUi.TitleBar(f.Handle);
        }
        Theme.Remap(old, settingsMenu);
        if (trayMenuRef != null) Theme.Remap(old, trayMenuRef);
        Icon = MakeIcon();
        tray.Icon = Icon;
    }

    ThemeForm themeForm;

    void ShowThemeDialog()
    {
        if (themeForm != null) { themeForm.Activate(); return; }
        try
        {
            using (ThemeForm f = new ThemeForm(delegate(ThemeDef t) { ApplyTheme(t); SaveSettings(); }))
            {
                themeForm = f;
                if (!Visible)
                {
                    f.StartPosition = FormStartPosition.CenterScreen;
                    f.TopMost = true;
                }
                f.ShowDialog(Visible ? this : null);
            }
        }
        finally { themeForm = null; }
    }

    // Windows switched between light and dark app mode (or another user setting changed).
    void OnUserPreferenceChanged(object sender, Microsoft.Win32.UserPreferenceChangedEventArgs e)
    {
        if (Theme.Mode != "System" || !IsHandleCreated) return;
        BeginInvoke((Action)delegate
        {
            if (themeForm != null) themeForm.Refill();   // the picker shows its own preview until it closes
            else ApplyTheme(Theme.Wanted());
        });
    }

    // The COM port of a device that is connected now, or null.
    string LivePort(string id)
    {
        Dev d;
        return prev != null && prev.TryGetValue(id, out d) ? PortOf(d) : null;
    }

    void OpenTerminal(string port)
    {
        if (port == null) return;
        if (string.IsNullOrEmpty(termCmd)) { ShowTerminalSetup(port, null); return; }
        string err = Terminal.Launch(termCmd, port, termBaud);
        if (err != null) ShowTerminalSetup(port, err);
    }

    // gear > Serial terminal, also shown the first time a port is opened, or when the command fails.
    void ShowTerminalSetup(string openPort, string error)
    {
        if (termDialogOpen) return;
        termDialogOpen = true;
        bool saved;
        try
        {
            using (TerminalForm f = new TerminalForm(termCmd, termBaud, openPort, error))
            {
                if (!Visible)
                {
                    f.StartPosition = FormStartPosition.CenterScreen;
                    f.TopMost = true;
                }
                saved = f.ShowDialog(Visible ? this : null) == DialogResult.OK;
                if (saved)
                {
                    termCmd = f.Command;
                    termBaud = f.Baud;
                    SaveSettings();
                }
            }
        }
        finally { termDialogOpen = false; }
        if (saved && openPort != null)
        {
            string err = Terminal.Launch(termCmd, openPort, termBaud);
            if (err != null) ShowTerminalSetup(openPort, err);
        }
    }

    // ---- settings (UsbWatch.ini next to the exe) ----

    string iniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UsbWatch.ini");

    // The checkable items that persist across runs: the settings toggles and the column choices.
    // Pause is deliberately left out: starting a fresh session already paused would look like a bug.
    KeyValuePair<string, ToolStripMenuItem>[] SavedItems()
    {
        List<KeyValuePair<string, ToolStripMenuItem>> l = new List<KeyValuePair<string, ToolStripMenuItem>>();
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("UsbOnly", cbUsbOnly));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("HideSubInterfaces", cbHideIf));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("Notifications", cbNotify));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("AutoScroll", cbAuto));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("LogToFile", cbLog));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("AlwaysOnTop", cbTop));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("CloseToTray", cbTray));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("Popups", cbPopup));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("PopupsWhenInFront", cbInFront));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("PlaySound", cbSound));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("Notify.Connect", nConn));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("Notify.Disconnect", nDisc));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("Notify.Problems", nProb));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("StickyProblems", cbSticky));
        l.Add(new KeyValuePair<string, ToolStripMenuItem>("CheckUpdates", cbUpdates));
        for (int i = 0; i < ColNames.Length; i++)
            l.Add(new KeyValuePair<string, ToolStripMenuItem>("Col." + ColNames[i].Replace(":", ""), colItems[i]));
        return l.ToArray();
    }

    static bool TryInt(Dictionary<string, string> kv, string key, out int v)
    {
        v = 0;
        string s;
        return kv.TryGetValue(key, out s) && int.TryParse(s, out v);
    }

    // Restore the saved window rectangle, but only if enough of its title bar is on a screen that
    // is still connected (otherwise keep the default centered placement).
    void RestoreGeometry(Dictionary<string, string> kv)
    {
        int x, y, w, h;
        if (!TryInt(kv, "WindowLeft", out x) || !TryInt(kv, "WindowTop", out y) ||
            !TryInt(kv, "WindowWidth", out w) || !TryInt(kv, "WindowHeight", out h)) return;
        w = Math.Max(w, MinimumSize.Width);
        h = Math.Max(h, MinimumSize.Height);
        Rectangle r = new Rectangle(x, y, w, h);
        Rectangle titleBar = new Rectangle(r.X, r.Y, r.Width, 40);
        bool onScreen = false;
        foreach (Screen sc in Screen.AllScreens)
        {
            Rectangle inter = Rectangle.Intersect(sc.WorkingArea, titleBar);
            if (inter.Width >= 100 && inter.Height >= 20) onScreen = true;
        }
        if (!onScreen) return;
        StartPosition = FormStartPosition.Manual;
        Bounds = r;
        string m;
        if (kv.TryGetValue("WindowMaximized", out m) && m == "1")
        {
            WindowState = FormWindowState.Maximized;
            wasMaximized = true;
        }
    }

    void LoadSettings()
    {
        try
        {
            if (!File.Exists(iniPath)) return;   // first run: keep the built-in defaults
            Dictionary<string, string> vals = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string raw in File.ReadAllLines(iniPath))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#") || line.StartsWith(";")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                vals[line.Substring(0, eq).Trim()] = line.Substring(eq + 1).Trim();
            }
            foreach (KeyValuePair<string, ToolStripMenuItem> kv in SavedItems())
            {
                string v;
                if (!vals.TryGetValue(kv.Key, out v)) continue;
                v = v.ToLowerInvariant();
                if (v == "1" || v == "true") kv.Value.Checked = true;        // handlers apply the effect
                else if (v == "0" || v == "false") kv.Value.Checked = false;
            }
            string mv;
            // Before 1.6.1 this was "Skip while this window is in front" (the opposite).
            if (!vals.ContainsKey("PopupsWhenInFront") && vals.TryGetValue("QuietWhenInFront", out mv))
                cbInFront.Checked = mv.Trim() == "0" || mv.Trim().ToLowerInvariant() == "false";
            if (vals.TryGetValue("MutedDevices", out mv))
            {
                foreach (string part in mv.Split(','))
                {
                    string vp = part.Trim().ToUpperInvariant();
                    if (vp.Length > 0) muted.Add(vp);
                }
            }
            int secs;
            if (TryInt(vals, "PopupSeconds", out secs)) popupSecs = Math.Max(MinPopupSecs, Math.Min(MaxPopupSecs, secs));
            string pv;
            if (vals.TryGetValue("PopupPosition", out pv))
            {
                for (int i = 0; i < CornerKeys.Length; i++)
                    if (string.Equals(CornerKeys[i], pv, StringComparison.OrdinalIgnoreCase)) popupCorner = i;
            }
            if (vals.TryGetValue("TerminalCommand", out pv) && pv.Length > 0) termCmd = pv;
            int ts;
            if (TryInt(vals, "TextSize", out ts) && ts >= 75 && ts <= 200) ApplyTextSize(ts);
            int tb;
            if (TryInt(vals, "TerminalBaud", out tb) && tb >= 50) termBaud = tb;
            if (vals.TryGetValue("PopupScreen", out pv)) popupOnMouseScreen = string.Equals(pv, "Mouse", StringComparison.OrdinalIgnoreCase);
            foreach (KeyValuePair<string, string> kv in vals)
            {
                if (!kv.Key.StartsWith("Nickname.", StringComparison.OrdinalIgnoreCase)) continue;
                string[] p = kv.Value.Split(new char[] { '|' }, 5);
                if (p.Length < 5 || p[0].Trim().Length == 0 || CleanName(p[4]).Length == 0) continue;
                PortLabel l = new PortLabel();
                l.Id = p[0].Trim();
                l.LastPort = p[1].Trim().Length > 0 ? p[1].Trim() : null;
                DateTime seen;
                if (DateTime.TryParseExact(p[2].Trim(), "yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture,
                    System.Globalization.DateTimeStyles.None, out seen)) l.LastSeen = seen;
                l.WinName = p[3].Trim();
                l.Name = CleanName(p[4]);
                labels[l.Id] = l;
            }
            RestoreGeometry(vals);
        }
        catch { }   // unreadable or garbled file: fall back to defaults
    }

    void SaveSettings()
    {
        try
        {
            List<string> lines = new List<string>();
            lines.Add("# UsbWatch settings (1 = on, 0 = off). Safe to edit while the app is closed.");
            foreach (KeyValuePair<string, ToolStripMenuItem> kv in SavedItems())
                lines.Add(kv.Key + "=" + (kv.Value.Checked ? "1" : "0"));
            // While maximized, remember the normal (restored) rectangle plus a maximized flag.
            Rectangle b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            lines.Add("WindowLeft=" + b.X);
            lines.Add("WindowTop=" + b.Y);
            lines.Add("WindowWidth=" + b.Width);
            lines.Add("WindowHeight=" + b.Height);
            lines.Add("WindowMaximized=" + (wasMaximized ? "1" : "0"));
            lines.Add("MutedDevices=" + string.Join(",", new List<string>(muted).ToArray()));
            lines.Add("PopupSeconds=" + popupSecs);
            lines.Add("PopupPosition=" + CornerKeys[popupCorner]);
            lines.Add("PopupScreen=" + (popupOnMouseScreen ? "Mouse" : "Primary"));
            lines.Add("Theme=" + Theme.Fixed.Key);
            lines.Add("ThemeMode=" + Theme.Mode);
            lines.Add("ThemeDark=" + Theme.DarkPick.Key);
            lines.Add("ThemeLight=" + Theme.LightPick.Key);
            lines.Add("TerminalCommand=" + (termCmd ?? ""));
            lines.Add("TerminalBaud=" + termBaud);
            lines.Add("TextSize=" + textSize);
            lines.Add("# Device nicknames: Nickname.N = device instance ID|last COM port|last seen|Windows name|nickname");
            int ln = 0;
            foreach (PortLabel l in labels.Values)
                lines.Add("Nickname." + (ln++) + "=" + l.Id + "|" + (l.LastPort ?? "") + "|"
                    + (l.LastSeen == DateTime.MinValue ? "" : l.LastSeen.ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture))
                    + "|" + (l.WinName ?? "").Replace("|", "/") + "|" + l.Name);
            File.WriteAllLines(iniPath, lines.ToArray());
        }
        catch { }   // read-only folder etc.: settings just won't persist
    }

    // ---- theming helpers ----

    static Icon MakeIcon()
    {
        using (Bitmap bmp = new Bitmap(32, 32))
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                using (SolidBrush b = new SolidBrush(Theme.Purple)) g.FillEllipse(b, 1, 1, 30, 30);
                using (SolidBrush b = new SolidBrush(Theme.Bg)) g.FillEllipse(b, 9, 9, 14, 14);
                using (SolidBrush b = new SolidBrush(Theme.Green)) g.FillEllipse(b, 12, 12, 8, 8);
            }
            return Icon.FromHandle(bmp.GetHicon());
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        DarkUi.TitleBar(Handle);
    }

    CheckBox MakeChip(Control parent, string text, bool isChecked)
    {
        CheckBox c = new CheckBox();
        c.Appearance = Appearance.Button;
        c.FlatStyle = FlatStyle.Flat;
        c.FlatAppearance.BorderSize = 0;
        c.Text = text;
        // Fixed size from measured text: AutoSize clips text on flat toggle buttons.
        c.AutoSize = false;
        c.Size = new Size(TextRenderer.MeasureText(text, uiFont).Width + 24, 26);
        c.Margin = new Padding(0, 0, 8, 0);
        c.TextAlign = ContentAlignment.MiddleCenter;
        c.Cursor = Cursors.Hand;
        c.Checked = isChecked;
        ApplyChip(c);
        c.CheckedChanged += delegate { ApplyChip(c); };
        parent.Controls.Add(c);
        return c;
    }

    static void ApplyChip(CheckBox c)
    {
        bool on = c.Checked;
        c.BackColor = on ? Theme.Purple : Theme.Line;
        c.ForeColor = on ? Theme.Bg : Theme.Fg;
        c.FlatAppearance.CheckedBackColor = Theme.Purple;
        c.FlatAppearance.MouseOverBackColor = on ? Theme.PurpleHi : Theme.Comment;
        c.FlatAppearance.MouseDownBackColor = on ? Theme.PurpleHi : Theme.Comment;
    }

    Button MakeButton(Control parent, string text)
    {
        Button b = new Button();
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.Comment;
        b.FlatAppearance.MouseDownBackColor = Theme.Purple;
        b.BackColor = Theme.Line;
        b.ForeColor = Theme.Fg;
        b.Text = text;
        b.AutoSize = false;
        b.Size = new Size(TextRenderer.MeasureText(text, uiFont).Width + 24, 26);
        b.Margin = new Padding(0, 0, 8, 0);
        b.Cursor = Cursors.Hand;
        parent.Controls.Add(b);
        return b;
    }

    ToolStripMenuItem NewSubmenu(string text)
    {
        ToolStripMenuItem root = new ToolStripMenuItem(text);
        root.BackColor = Theme.Panel;
        root.ForeColor = Theme.Fg;
        ToolStripDropDownMenu sub = (ToolStripDropDownMenu)root.DropDown;
        sub.Renderer = new DarkRenderer();
        sub.BackColor = Theme.Panel;
        sub.ForeColor = Theme.Fg;
        sub.ShowImageMargin = false;
        sub.ShowCheckMargin = true;
        return root;
    }

    // A group of mutually exclusive choices in a submenu. get() gives the current index (the check mark
    // is refreshed each time the submenu opens); picking one calls set() and saves.
    void AddChoices(ToolStripDropDownMenu sub, string[] labels, Func<int> get, Action<int> set)
    {
        List<ToolStripMenuItem> opts = new List<ToolStripMenuItem>();
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            ToolStripMenuItem m = new ToolStripMenuItem(labels[i]);
            m.BackColor = Theme.Panel;
            m.ForeColor = Theme.Fg;
            m.Click += delegate { set(idx); SaveSettings(); };
            sub.Items.Add(m);
            opts.Add(m);
        }
        sub.Opening += delegate
        {
            int cur = get();
            for (int i = 0; i < opts.Count; i++) opts[i].Checked = i == cur;
        };
    }

    // Shows where and for how long popups will appear after changing those options.
    void PreviewPopup(string title, string line)
    {
        if (!cbPopup.Checked) return;
        ToastForm t = new ToastForm();
        t.Head = "NOTIFICATIONS";
        t.Accent = Theme.Purple;
        t.Title = title;
        t.Stamp = DateTime.Now.ToString("HH:mm:ss");
        t.AddLine(line, Theme.Dim);
        t.DurationMs = PopupMs;
        ShowToast(t);   // also moves any popups already on screen
    }

    ToolStripMenuItem AddToggle(ToolStripItemCollection items, string text, bool isOn)
    {
        ToolStripMenuItem m = new ToolStripMenuItem(text);
        m.CheckOnClick = true;
        m.Checked = isOn;
        m.BackColor = Theme.Panel;
        m.ForeColor = Theme.Fg;
        items.Add(m);
        return m;
    }

    // Which settings item is under the mouse (checks the Columns submenu too).
    ToolStripItem ItemUnderCursor()
    {
        Point p = Cursor.Position;
        if (durSub.Visible)
        {
            ToolStripItem d = durSub.GetItemAt(durSub.PointToClient(p));
            if (d != null) return d;
        }
        ToolStripItem it = settingsMenu.GetItemAt(settingsMenu.PointToClient(p));
        if (it == null || it == colMenuItem || it == notifyMenuItem)
        {
            ToolStripItem sub = null;
            if (colSub.Visible) sub = colSub.GetItemAt(colSub.PointToClient(p));
            if (sub == null && notifySub.Visible) sub = notifySub.GetItemAt(notifySub.PointToClient(p));
            if (sub != null) it = sub;
        }
        return it;
    }

    void KeepMenuOpen(object sender, ToolStripDropDownClosingEventArgs e)
    {
        if (e.CloseReason != ToolStripDropDownCloseReason.ItemClicked) return;
        ToolStripMenuItem m = ItemUnderCursor() as ToolStripMenuItem;
        if (m != null && (m.CheckOnClick || m == miCustomDur)) e.Cancel = true;
    }

    // Popup duration > Custom: Enter applies a value in range and closes the menu; anything else
    // turns the text red and keeps the menu open so it can be fixed.
    void OnCustomDurationKey(object sender, KeyEventArgs e)
    {
        if (e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;
        int secs;
        if (!int.TryParse(customBox.Text.Trim(), out secs) || secs < MinPopupSecs || secs > MaxPopupSecs)
        {
            customBox.ForeColor = Theme.Red;
            customBox.SelectAll();
            return;
        }
        popupSecs = secs;
        SaveSettings();
        settingsMenu.Close(ToolStripDropDownCloseReason.CloseCalled);
        PreviewPopup("Popups stay " + popupSecs + " seconds", "Hover a popup to keep it open.");
    }

    // ---- columns ----

    void OnColumnToggled(int idx)
    {
        int n = 0;
        foreach (ToolStripMenuItem m in colItems) if (m.Checked) n++;
        if (n == 0) { colItems[idx].Checked = true; return; }   // always keep one column visible
        colOn[idx] = colItems[idx].Checked;
        ApplyColumns();
    }

    // Hidden columns get width 0; list column 0 is the fixed accent-bar gutter.
    void ApplyColumns()
    {
        if (list == null || list.Columns.Count != ColNames.Length + 1) return;
        applyingCols = true;
        try
        {
            list.BeginUpdate();
            list.Columns[0].Width = GutterW;
            for (int i = 0; i < ColNames.Length; i++)
                list.Columns[i + 1].Width = colOn[i] ? colW[i] : 0;
            FitColumns();
            list.EndUpdate();
        }
        finally { applyingCols = false; }
        list.Invalidate();
    }

    void OnColWidthChanging(object sender, ColumnWidthChangingEventArgs e)
    {
        if (applyingCols) return;
        if (e.ColumnIndex == 0) { e.NewWidth = GutterW; e.Cancel = true; return; }
        if (!colOn[e.ColumnIndex - 1]) { e.NewWidth = 0; e.Cancel = true; }
    }

    void OnColWidthChanged(object sender, ColumnWidthChangedEventArgs e)
    {
        if (applyingCols || e.ColumnIndex == 0) return;
        int i = e.ColumnIndex - 1;
        if (colOn[i]) colW[i] = Math.Max(40, list.Columns[e.ColumnIndex].Width);
        FitColumns();
    }

    // Restore the window if minimized and pull it to the front (used by notification click
    // and tray-icon double-click).
    void BringToView()
    {
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        bool wasTop = TopMost;
        TopMost = true;          // momentary topmost toggle forces it above other windows
        TopMost = wasTop;
        Activate();
        list.Focus();
    }

    void ShowAbout()
    {
        using (AboutForm f = new AboutForm()) f.ShowDialog(this);
    }

    void SetPausedState()
    {
        Text = cbPause.Checked ? "UsbWatch (paused)" : "UsbWatch";
        lblDot.ForeColor = cbPause.Checked ? Theme.Orange : Theme.Green;
    }

    void FitColumns()
    {
        if (list == null || list.Columns.Count != ColNames.Length + 1) return;
        // The last visible column stretches to fill whatever width is left over.
        int last = -1;
        for (int i = 0; i < ColNames.Length; i++) if (colOn[i]) last = i;
        if (last < 0) return;
        int used = GutterW;
        for (int i = 0; i < ColNames.Length; i++) if (colOn[i] && i != last) used += colW[i];
        bool was = applyingCols;
        applyingCols = true;
        list.Columns[last + 1].Width = Math.Max(100, list.ClientSize.Width - used);
        applyingCols = was;
    }

    void PlaceHint()
    {
        hint.Location = new Point(Math.Max(10, (list.ClientSize.Width - hint.Width) / 2), 70);
    }

    void UpdateHint()
    {
        hint.Visible = list.Items.Count == 0;
        PlaceHint();
    }

    // ---- owner drawing ----

    static Color EventColor(RowInfo r)
    {
        if (r.Event == "PRESENT") return Theme.Comment;
        if (r.Event == "REMOVED") return Theme.Red;
        if (r.Code != 0) return Theme.Orange;
        if (r.Event == "ARRIVED") return Theme.Green;
        return Theme.Cyan;
    }

    static string Glyph(string ev)
    {
        switch (ev)
        {
            case "ARRIVED": return "+";
            case "REMOVED": return "-";
            case "CHANGED": return "~";
            default: return "\u00B7";
        }
    }

    void DrawHeader(object sender, DrawListViewColumnHeaderEventArgs e)
    {
        using (SolidBrush b = new SolidBrush(Theme.Panel)) e.Graphics.FillRectangle(b, e.Bounds);
        using (Pen p = new Pen(Theme.Line)) e.Graphics.DrawLine(p, e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        if (e.ColumnIndex == 0 || e.Bounds.Width <= 0) return;   // gutter and hidden columns: no label
        Rectangle tb = new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height);
        TextRenderer.DrawText(e.Graphics, e.Header.Text.ToUpper(), headFont, tb, Theme.Purple,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
    }

    void DrawCell(object sender, DrawListViewSubItemEventArgs e)
    {
        if (e.ColumnIndex > 0 && e.Bounds.Width <= 0) return;   // hidden column
        RowInfo r = (RowInfo)e.Item.Tag;
        Rectangle b = e.Bounds;
        if (e.ColumnIndex == 0) b = new Rectangle(b.X, b.Y, list.Columns[0].Width, b.Height);

        using (SolidBrush bg = new SolidBrush(e.Item.Selected ? Theme.Line : Theme.Bg))
            e.Graphics.FillRectangle(bg, b);

        Color ec = EventColor(r);
        if (e.ColumnIndex == 0)
        {
            using (SolidBrush ab = new SolidBrush(ec)) e.Graphics.FillRectangle(ab, b.X, b.Y + 3, 3, b.Height - 6);
        }

        if (e.ColumnIndex == 0)
        {
            using (Pen gp = new Pen(Color.FromArgb(70, Theme.Line)))
                e.Graphics.DrawLine(gp, b.X, b.Bottom - 1, b.Right, b.Bottom - 1);
            return;   // the gutter only carries the accent bar
        }

        Color fg = Theme.Fg;
        Font f = listFont;
        string text = e.SubItem.Text;
        switch (e.ColumnIndex)   // 1 = Time ... 7 = Status (0 is the gutter)
        {
            case 1: fg = Theme.Dim; break;
            case 2: fg = ec; f = listBold; text = Glyph(r.Event) + " " + text; break;
            case 3: fg = r.Event == "REMOVED" ? Theme.Dim : Theme.Fg; break;
            case 4: fg = Theme.Dim; break;
            case 5: fg = Theme.Purple; break;
            case 6: fg = Theme.Pink; f = listBold; break;
            case 7:
                if (r.Code != 0) { fg = Theme.Orange; f = listBold; }
                else fg = r.Event == "REMOVED" ? Theme.Dim : Theme.Green;
                break;
        }

        Rectangle tb = new Rectangle(b.X + 6, b.Y, b.Width - 10, b.Height);
        TextRenderer.DrawText(e.Graphics, text, f, tb, fg,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);

        using (Pen p = new Pen(Color.FromArgb(70, Theme.Line)))
            e.Graphics.DrawLine(p, b.X, b.Bottom - 1, b.Right, b.Bottom - 1);
    }

    // ---- window plumbing ----

    // With --tray the form is never shown at startup, but it still needs a window handle (for
    // device-change messages, timers and invokes), so create it and swallow the first Show.
    protected override void SetVisibleCore(bool value)
    {
        if (startHidden)
        {
            startHidden = false;
            if (!IsHandleCreated) CreateHandle();
            value = false;
        }
        base.SetVisibleCore(value);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WM_DEVICECHANGE && debounce != null)
        {
            debounce.Stop();
            debounce.Start();
        }
        else if (m.Msg == ShowMsg && ShowMsg != 0)
        {
            BringToView();   // another launch asked the running copy to come forward
        }
    }

    void ExitApp()
    {
        exiting = true;
        Close();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Only intercept the user clicking X / Alt+F4. Windows shutdown, task-manager close and
        // the tray "Exit" item all go through untouched.
        if (!exiting && cbTray.Checked && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();   // the window and its taskbar button disappear; monitoring and toasts keep running
            if (!trayHintShown)
            {
                trayHintShown = true;
                tray.ShowBalloonTip(2500, "UsbWatch is still running",
                    "Double-click the tray icon to reopen it, or right-click it and choose Exit.",
                    ToolTipIcon.Info);
            }
            return;
        }
        SaveSettings();   // really exiting: record the final window geometry
        base.OnFormClosing(e);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        Microsoft.Win32.SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        foreach (ToastForm t in new List<ToastForm>(toasts)) { try { t.Close(); } catch { } }
        toasts.Clear();
        tray.Visible = false;
        tray.Dispose();
        base.OnFormClosed(e);
    }

    // ---- device querying (background thread) ----

    static Dictionary<string, Dev> Query(bool all)
    {
        Dictionary<string, Dev> result = new Dictionary<string, Dev>(StringComparer.OrdinalIgnoreCase);
        string q = "SELECT Name, PNPClass, PNPDeviceID, ConfigManagerErrorCode FROM Win32_PnPEntity";
        // Keep the WQL simple (no backslashes to escape); the exact prefix check happens below.
        if (!all) q += " WHERE PNPDeviceID LIKE 'USB%' OR PNPDeviceID LIKE 'FTDIBUS%'";
        using (ManagementObjectSearcher s = new ManagementObjectSearcher(q))
        {
            foreach (ManagementBaseObject o in s.Get())
            {
                object id = o["PNPDeviceID"];
                if (id == null) continue;
                string sid = id.ToString();
                if (!all && !(sid.StartsWith("USB\\", StringComparison.OrdinalIgnoreCase)
                           || sid.StartsWith("FTDIBUS\\", StringComparison.OrdinalIgnoreCase))) continue;
                Dev d = new Dev();
                d.Id = sid;
                d.Name = o["Name"] != null ? o["Name"].ToString() : "(unnamed)";
                d.Class = o["PNPClass"] != null ? o["PNPClass"].ToString() : "-";
                d.Code = o["ConfigManagerErrorCode"] != null ? Convert.ToInt32(o["ConfigManagerErrorCode"]) : 0;
                // Code 45 = phantom ("hardware device is not connected") and 21 = Windows is removing
                // the device. Both mean it is already unplugged, so treat it as gone (a clean REMOVED
                // event) instead of reporting a bogus error.
                if (d.Code == 45 || d.Code == 21) continue;
                result[d.Id] = d;
            }
        }
        return result;
    }

    void RequestRefresh()
    {
        if (cbPause.Checked) return;
        if (Interlocked.CompareExchange(ref busy, 1, 0) != 0) { pending = true; return; }
        bool all = !cbUsbOnly.Checked;
        ThreadPool.QueueUserWorkItem(delegate
        {
            Dictionary<string, Dev> snap = null;
            try { snap = Query(all); } catch { }
            try
            {
                BeginInvoke(new Action(delegate
                {
                    busy = 0;
                    if (snap != null && all == !cbUsbOnly.Checked) ApplySnapshot(snap);
                    if (pending) { pending = false; RequestRefresh(); }
                }));
            }
            catch { } // form already closed
        });
    }

    // ---- diffing and display (UI thread) ----

    void ApplySnapshot(Dictionary<string, Dev> cur)
    {
        int problems = 0;
        foreach (Dev d in cur.Values) if (d.Code != 0) problems++;

        if (prev == null)
        {
            prev = cur;
            TouchLabels(cur.Values);
            SetStatus(cur.Count, problems, null);
            return;
        }

        List<KeyValuePair<string, Dev>> events = new List<KeyValuePair<string, Dev>>();
        List<Dev> removed = new List<Dev>(), arrived = new List<Dev>(), changed = new List<Dev>();

        foreach (KeyValuePair<string, Dev> kv in prev)
            if (!cur.ContainsKey(kv.Key)) removed.Add(kv.Value);
        foreach (KeyValuePair<string, Dev> kv in cur)
        {
            Dev old;
            if (!prev.TryGetValue(kv.Key, out old)) arrived.Add(kv.Value);
            else if (old.Code != kv.Value.Code || old.Name != kv.Value.Name) changed.Add(kv.Value);
        }
        Comparison<Dev> byId = delegate(Dev a, Dev b) { return string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase); };
        removed.Sort(byId); arrived.Sort(byId); changed.Sort(byId);

        foreach (Dev d in removed) if (Show(d)) events.Add(new KeyValuePair<string, Dev>("REMOVED", d));
        foreach (Dev d in arrived) if (Show(d)) events.Add(new KeyValuePair<string, Dev>("ARRIVED", d));
        foreach (Dev d in changed) if (Show(d)) events.Add(new KeyValuePair<string, Dev>("CHANGED", d));

        prev = cur;

        // Insert in reverse so the parent device ends up above its sub-interfaces, newest batch on top.
        int anchor = TopIndex();
        list.BeginUpdate();
        for (int i = events.Count - 1; i >= 0; i--) AddRow(events[i].Key, events[i].Value, true);
        while (list.Items.Count > MaxRows) list.Items.RemoveAt(list.Items.Count - 1);
        list.EndUpdate();
        KeepView(anchor, events.Count);
        UpdateHint();

        TrackProblems(removed, arrived, changed);
        CheckFlapping(arrived);
        TouchLabels(removed);
        TouchLabels(arrived);
        if (namesForm != null && (removed.Count > 0 || arrived.Count > 0 || changed.Count > 0)) namesForm.RefreshRows();

        string note = null;
        if (events.Count > 0)
        {
            note = "last change " + DateTime.Now.ToString("HH:mm:ss") + ": " + Summarize(removed, arrived, changed);
            TryNotify(removed, arrived, changed);
        }
        SetStatus(cur.Count, problems, note);
    }

    bool Show(Dev d)
    {
        if (cbHideIf.Checked && d.Code == 0 && Regex.IsMatch(d.Id, "&MI_\\d\\d")) return false;
        return true;
    }

    string Summarize(List<Dev> removed, List<Dev> arrived, List<Dev> changed)
    {
        List<string> parts = new List<string>();
        if (arrived.Count > 0) parts.Add(arrived.Count + " arrived");
        if (removed.Count > 0) parts.Add(removed.Count + " removed");
        if (changed.Count > 0) parts.Add(changed.Count + " changed");
        return string.Join(", ", parts.ToArray());
    }

    // ---- notifications ----

    static string VidPid(string id)
    {
        Match m = Regex.Match(id, "VID_([0-9A-Fa-f]{4})[&+]PID_([0-9A-Fa-f]{4})");
        return m.Success ? (m.Groups[1].Value + ":" + m.Groups[2].Value).ToUpperInvariant() : "";
    }

    static string PortOf(Dev d)
    {
        Match m = Regex.Match(d.Name, "\\((COM\\d+)\\)");
        return m.Success ? m.Groups[1].Value : null;
    }

    // ---- device nicknames ----

    static string CleanName(string s)
    {
        s = (s ?? "").Replace("\r", " ").Replace("\n", " ").Replace("\t", " ").Trim();
        return s.Length > 40 ? s.Substring(0, 40).Trim() : s;
    }

    string LabelOf(string id)
    {
        PortLabel l;
        return id != null && labels.TryGetValue(id, out l) ? l.Name : null;
    }

    // What the list and popups call a device: its nickname plus the live COM number, or the
    // Windows name when it has no nickname.
    string ShownName(Dev d)
    {
        string l = LabelOf(d.Id);
        if (l == null) return d.Name;
        string port = PortOf(d);
        return port != null ? l + " (" + port + ")" : l;
    }

    // Windows builds the last part of the instance ID from the device's serial number. A device
    // without one gets an ID made up from its USB port location, which contains '&'.
    static bool HasSerial(string id)
    {
        int i = id.LastIndexOf('\\');
        return i >= 0 && id.IndexOf('&', i) < 0;
    }

    static bool IsTestDev(Dev d)
    {
        return d.Id.EndsWith("\\TEST", StringComparison.OrdinalIgnoreCase);
    }

    // Opens the nickname dialog for a device. Returns true if its nickname changed.
    public bool NameDevice(string id, string winName)
    {
        Dev cur = null;
        if (prev != null) prev.TryGetValue(id, out cur);
        PortLabel old;
        labels.TryGetValue(id, out old);
        string port = cur != null ? PortOf(cur) : old != null ? old.LastPort : null;
        if (cur != null) winName = cur.Name;
        string vp = VidPid(id);

        if (nameDialogOpen) return false;
        string result;
        nameDialogOpen = true;
        try
        {
            using (NameForm f = new NameForm(port, winName ?? "", vp, old != null ? old.Name : null, HasSerial(id),
            Regex.IsMatch(id, "&MI_\\d\\d")))
            {
                if (f.ShowDialog(Visible ? this : null) != DialogResult.OK) return false;
                result = CleanName(f.Result);
            }
        }
        finally { nameDialogOpen = false; }
        if (result.Length == 0)
        {
            if (old == null) return false;
            labels.Remove(id);
        }
        else
        {
            PortLabel l = old ?? new PortLabel();
            l.Id = id;
            l.Name = result;
            l.WinName = winName;
            if (port != null) l.LastPort = port;
            if (cur != null || l.LastSeen == DateTime.MinValue) l.LastSeen = DateTime.Now;
            labels[id] = l;
        }
        SaveSettings();
        RefreshRowNames(id);
        return true;
    }

    public void RemoveName(string id)
    {
        if (!labels.Remove(id)) return;
        SaveSettings();
        RefreshRowNames(id);
    }

    public void ClearNames()
    {
        List<string> ids = new List<string>(labels.Keys);
        labels.Clear();
        SaveSettings();
        foreach (string id in ids) RefreshRowNames(id);
    }

    // Rows for the Device nicknames window: connected COM or nicknamed devices, then nicknamed devices that
    // are not connected. Each group is sorted by COM number.
    public List<NameRow> GetNameRows()
    {
        List<NameRow> now = new List<NameRow>(), away = new List<NameRow>();
        HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (prev != null)
        {
            foreach (Dev d in prev.Values)
            {
                string port = PortOf(d);
                string label = LabelOf(d.Id);
                if (port == null && label == null) continue;   // keep the list short: COM ports and nicknamed devices
                NameRow r = new NameRow();
                r.Id = d.Id;
                r.Label = label;
                r.Port = port ?? "-";
                r.WinName = d.Name;
                r.Seen = "connected now";
                r.Connected = true;
                now.Add(r);
                seen.Add(d.Id);
            }
        }
        foreach (PortLabel l in labels.Values)
        {
            if (seen.Contains(l.Id)) continue;
            NameRow r = new NameRow();
            r.Id = l.Id;
            r.Label = l.Name;
            r.Port = l.LastPort ?? "-";
            r.WinName = l.WinName ?? l.Id;
            r.Seen = l.LastSeen == DateTime.MinValue ? "-" : l.LastSeen.ToString("yyyy-MM-dd HH:mm");
            away.Add(r);
        }
        Comparison<NameRow> byPort = delegate(NameRow a, NameRow b) { return PortNum(a.Port).CompareTo(PortNum(b.Port)); };
        now.Sort(byPort);
        away.Sort(byPort);
        now.AddRange(away);
        return now;
    }

    static int PortNum(string port)
    {
        int n;
        return port != null && port.StartsWith("COM") && int.TryParse(port.Substring(3), out n) ? n : int.MaxValue;
    }

    void ShowPortNames()
    {
        if (namesWindowOpen) return;
        namesWindowOpen = true;
        try
        {
            using (PortNamesForm f = new PortNamesForm(GetNameRows, NameDevice, RemoveName, ClearNames))
            {
                namesForm = f;
                if (!Visible)
                {
                    f.StartPosition = FormStartPosition.CenterScreen;
                    f.TopMost = true;   // opened from the tray or a popup with the main window hidden
                }
                f.ShowDialog(Visible ? this : null);
            }
        }
        finally { namesWindowOpen = false; namesForm = null; }
    }

    void ShowComCleanup()
    {
        if (cleanupOpen) return;
        cleanupOpen = true;
        try
        {
            using (ComCleanupForm f = new ComCleanupForm(LabelOf))
            {
                if (!Visible)
                {
                    f.StartPosition = FormStartPosition.CenterScreen;
                    f.TopMost = true;   // opened from the tray with the main window hidden
                }
                f.ShowDialog(Visible ? this : null);
            }
        }
        finally { cleanupOpen = false; }
    }

    // Keeps each nicknamed device's last COM number and last-seen time current.
    void TouchLabels(IEnumerable<Dev> devs)
    {
        bool dirty = false;
        foreach (Dev d in devs)
        {
            PortLabel l;
            if (!labels.TryGetValue(d.Id, out l)) continue;
            string port = PortOf(d);
            if (port != null) l.LastPort = port;
            l.WinName = d.Name;
            l.LastSeen = DateTime.Now;
            dirty = true;
        }
        if (dirty) SaveSettings();
    }

    // Relabels the list rows of one device after its nickname changed.
    void RefreshRowNames(string id)
    {
        foreach (ListViewItem it in list.Items)
        {
            RowInfo ri = it.Tag as RowInfo;
            if (ri == null || ri.Name == null || !string.Equals(ri.Id, id, StringComparison.OrdinalIgnoreCase)) continue;
            Dev d = new Dev();
            d.Id = ri.Id;
            d.Name = ri.Name;
            it.SubItems[3].Text = ShownName(d);
            it.ToolTipText = LabelOf(id) != null ? ri.Name : "";
        }
        list.Invalidate();
    }

    // The single selected row (any device can have a nickname).
    RowInfo SelectedDeviceRow()
    {
        if (list.SelectedItems.Count != 1) return null;
        RowInfo ri = list.SelectedItems[0].Tag as RowInfo;
        return ri != null && ri.Name != null ? ri : null;
    }

    void OnToastName(ToastForm f)
    {
        if (f.NameDev != null) NameDevice(f.NameDev.Id, f.NameDev.Name);
    }

    bool IsMuted(Dev d)
    {
        string v = VidPid(d.Id);
        return v.Length > 0 && muted.Contains(v);
    }

    List<string> SelectedVidPids()
    {
        List<string> res = new List<string>();
        foreach (ListViewItem it in list.SelectedItems)
        {
            RowInfo ri = it.Tag as RowInfo;
            if (ri == null) continue;
            string v = VidPid(ri.Id);
            if (v.Length > 0 && !res.Contains(v)) res.Add(v);
        }
        return res;
    }

    void MuteSelected()
    {
        List<string> vps = SelectedVidPids();
        if (vps.Count == 0) return;
        foreach (string v in vps) muted.Add(v);
        SaveSettings();
        ToastForm t = new ToastForm();
        t.Head = "MUTED";
        t.Accent = Theme.Purple;
        t.Title = string.Join(", ", vps.ToArray());
        t.Stamp = DateTime.Now.ToString("HH:mm:ss");
        t.AddLine("No more notifications for this device.", Theme.Dim);
        t.AddLine("Undo: gear > Notification options.", Theme.Dim);
        t.DurationMs = PopupMs;
        ShowToast(t);
    }

    bool QuietNow()
    {
        return !cbInFront.Checked && Visible && WindowState != FormWindowState.Minimized && Form.ActiveForm == this;
    }

    bool KindEnabled(string kind)
    {
        if (kind == "Connected" || kind == "Reconnected") return nConn.Checked;
        if (kind == "Disconnected") return nDisc.Checked;
        return nProb.Checked;   // Problem, Changed, Recovered
    }

    static Color KindColor(string kind)
    {
        switch (kind)
        {
            case "Connected": return Theme.Green;
            case "Recovered": return Theme.Green;
            case "Disconnected": return Theme.Red;
            case "Problem": return Theme.Orange;
            default: return Theme.Cyan;   // Reconnected, Changed
        }
    }

    static NoteItem MakeItem(string kind, Dev d, double secs)
    {
        NoteItem n = new NoteItem();
        n.Kind = kind;
        n.D = d;
        n.Secs = secs;
        return n;
    }

    // Remember when a device went into an error state so a later recovery can say how long it took,
    // and close any problem popup that is no longer true (device removed or working again).
    void TrackProblems(List<Dev> removed, List<Dev> arrived, List<Dev> changed)
    {
        DateTime now = DateTime.Now;
        foreach (Dev d in removed)
        {
            problemSince.Remove(d.Id);
            DismissToastsFor(d.Id);
        }
        foreach (Dev d in arrived)
        {
            if (d.Code != 0) { if (!problemSince.ContainsKey(d.Id)) problemSince[d.Id] = now; }
            else problemSince.Remove(d.Id);
        }
        foreach (Dev d in changed)
        {
            DateTime since;
            if (d.Code != 0)
            {
                if (!problemSince.ContainsKey(d.Id)) problemSince[d.Id] = now;
            }
            else if (problemSince.TryGetValue(d.Id, out since))
            {
                recoveredSecs[d.Id] = (now - since).TotalSeconds;
                problemSince.Remove(d.Id);
                DismissToastsFor(d.Id);
            }
        }
    }

    // A device that keeps reconnecting is almost always a cable, hub or power problem.
    void CheckFlapping(List<Dev> arrived)
    {
        DateTime now = DateTime.Now;
        foreach (Dev d in arrived)
        {
            if (!Show(d) || Regex.IsMatch(d.Id, "&MI_\\d\\d")) continue;   // top-level devices only
            List<DateTime> times;
            if (!arrivalTimes.TryGetValue(d.Id, out times))
            {
                times = new List<DateTime>();
                arrivalTimes[d.Id] = times;
            }
            times.Add(now);
            times.RemoveAll(delegate(DateTime t) { return (now - t).TotalSeconds > FlapWindowSec; });
            DateTime last;
            if (times.Count >= FlapCount && (!flapAlerted.TryGetValue(d.Id, out last) || (now - last).TotalSeconds > FlapWindowSec))
            {
                flapAlerted[d.Id] = now;
                NotifyFlap(d, times.Count, (now - times[0]).TotalSeconds);
            }
        }
    }

    void NotifyFlap(Dev d, int count, double span)
    {
        if (!cbNotify.Checked || !nProb.Checked || IsMuted(d)) return;
        string msg = count + " connects in " + span.ToString("0") + " s";
        if (cbPopup.Checked)
        {
            ToastForm t = new ToastForm();
            t.Head = "FLAPPING";
            t.Accent = Theme.Orange;
            t.Title = ShownName(d);
            t.RowId = d.Id;
            t.Stamp = DateTime.Now.ToString("HH:mm:ss");
            t.AddLine(msg, Theme.Orange);
            t.AddLine("Check the cable, hub or power.", Theme.Dim);
            t.CopyText = PortOf(d);
            t.DurationMs = Math.Max(12000, PopupMs);   // a warning gets at least 12 s
            t.OnOpen = OpenToast;
            ShowToast(t);
        }
        else
        {
            tray.ShowBalloonTip(4000, "USB device flapping", ShownName(d) + "\n" + msg + ". Check the cable, hub or power.", ToolTipIcon.Warning);
        }
        PlayKindSound("Problem");
    }

    void TryNotify(List<Dev> removed, List<Dev> arrived, List<Dev> changed)
    {
        if (!cbNotify.Checked) return;

        List<Dev> r = new List<Dev>(), a = new List<Dev>(), c = new List<Dev>();
        foreach (Dev d in removed) if (Show(d) && !IsMuted(d)) r.Add(d);
        foreach (Dev d in arrived) if (Show(d) && !IsMuted(d)) a.Add(d);
        foreach (Dev d in changed) if (Show(d) && !IsMuted(d)) c.Add(d);
        if (r.Count + a.Count + c.Count == 0) return;

        // Errors are never held back by the throttle: show them right away.
        List<Dev> pa = new List<Dev>(), pc = new List<Dev>();
        for (int i = a.Count - 1; i >= 0; i--)
            if (a[i].Code != 0) { pa.Insert(0, a[i]); a.RemoveAt(i); }
        for (int i = c.Count - 1; i >= 0; i--)
            if (c[i].Code != 0) { pc.Insert(0, c[i]); c.RemoveAt(i); }
        if (pa.Count + pc.Count > 0) Notify(new List<Dev>(), pa, pc, false);
        if (r.Count + a.Count + c.Count == 0) return;

        // UsbWatch popups condense on their own: everything joins the activity card that is already
        // on screen, so they skip the holdoff. The holdoff below is for Windows balloons, which can't
        // be updated once shown.
        if (cbPopup.Checked)
        {
            Notify(r, a, c, false);
            return;
        }

        if (inHoldoff)
        {
            // Collect for the summary notification (the rows still show up in the list right away).
            pRemoved.AddRange(r);
            pArrived.AddRange(a);
            pChanged.AddRange(c);
            return;
        }

        inHoldoff = true;
        holdoffTimer.Stop();
        holdoffTimer.Start();
        Notify(r, a, c, false);
    }

    void OnHoldoffElapsed()
    {
        holdoffTimer.Stop();
        List<Dev> r = pRemoved, a = pArrived, c = pChanged;
        pRemoved = new List<Dev>();
        pArrived = new List<Dev>();
        pChanged = new List<Dev>();

        if (r.Count + a.Count + c.Count == 0 || !cbNotify.Checked)
        {
            inHoldoff = false;   // quiet period over; the next change notifies immediately
            return;
        }

        Notify(r, a, c, true);
        holdoffTimer.Start();    // stay in holdoff so a continuing burst keeps collapsing
    }

    void Notify(List<Dev> removed, List<Dev> arrived, List<Dev> changed, bool summary)
    {
        // A device that left and came back inside the same batch is a reconnect, not two events.
        HashSet<string> removedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        HashSet<string> arrivedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (Dev d in removed) removedIds.Add(d.Id);
        foreach (Dev d in arrived) arrivedIds.Add(d.Id);

        List<NoteItem> items = new List<NoteItem>();
        foreach (Dev d in arrived)
        {
            bool back = removedIds.Contains(d.Id);
            items.Add(MakeItem(d.Code != 0 ? "Problem" : back ? "Reconnected" : "Connected", d, 0));
        }
        foreach (Dev d in removed)
            if (!arrivedIds.Contains(d.Id)) items.Add(MakeItem("Disconnected", d, 0));
        foreach (Dev d in changed)
        {
            double secs;
            if (d.Code != 0) items.Add(MakeItem("Problem", d, 0));
            else if (recoveredSecs.TryGetValue(d.Id, out secs))
            {
                recoveredSecs.Remove(d.Id);
                items.Add(MakeItem("Recovered", d, secs));
            }
            else items.Add(MakeItem("Changed", d, 0));
        }

        items = GroupInterfaces(items);
        items.RemoveAll(delegate(NoteItem n) { return !KindEnabled(n.Kind); });
        if (items.Count == 0) return;

        bool problem = items.Exists(delegate(NoteItem n) { return n.Kind == "Problem"; });
        if (!problem && QuietNow()) return;   // you are already looking at the list

        if (cbPopup.Checked) ShowPopups(items);   // plays its own sound
        else
        {
            PlayKindSound(problem ? "Problem" : items[0].Kind);
            ShowBalloon(items, summary, problem);
        }
    }

    static bool IsHub(Dev d)
    {
        return d.Id.StartsWith("USB\\ROOT_HUB", StringComparison.OrdinalIgnoreCase)
            || (d.Name != null && d.Name.IndexOf("USB Hub", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    // Same event for folding purposes: a device that reconnects while its card is up turns into
    // "Reconnected", and its interfaces arriving a moment later as "Connected" still belong to it.
    static bool SameEvent(string a, string b)
    {
        if (a == b) return true;
        bool ca = a == "Connected" || a == "Reconnected", cb = b == "Connected" || b == "Reconnected";
        return ca && cb;
    }

    // A composite device (a mouse, a keyboard, a dev board) produces one row for the device plus one per
    // interface (&MI_xx). When the parent is in the same batch with the same event, fold the interface
    // rows into it so one plug-in is one notification. Interface rows with a different event (for
    // example an error on one interface) stay separate. The list still shows every row.
    //
    // When one of those interfaces is a COM port (a dev board's virtual COM port), the notification is
    // about that port instead: it keeps its name, port and chips, and the device itself plus its other
    // interfaces become the "+ N interfaces" count.
    List<NoteItem> GroupInterfaces(List<NoteItem> items)
    {
        List<NoteItem> res = new List<NoteItem>();
        Dictionary<NoteItem, List<NoteItem>> kids = new Dictionary<NoteItem, List<NoteItem>>();
        foreach (NoteItem n in items)
        {
            if (IsInterface(n.D))
            {
                string vp = VidPid(n.D.Id);
                NoteItem parent = null;
                if (vp.Length > 0)
                {
                    foreach (NoteItem o in items)
                    {
                        if (o != n && SameEvent(o.Kind, n.Kind) && !IsInterface(o.D) && VidPid(o.D.Id) == vp)
                        {
                            parent = o;
                            break;
                        }
                    }
                }
                if (parent != null)
                {
                    if (!kids.ContainsKey(parent)) kids[parent] = new List<NoteItem>();
                    kids[parent].Add(n);
                    continue;
                }
            }
            res.Add(n);
        }

        List<NoteItem> outp = new List<NoteItem>();
        foreach (NoteItem n in res)
        {
            List<NoteItem> ks;
            if (!kids.TryGetValue(n, out ks)) { outp.Add(n); continue; }
            List<NoteItem> coms = ks.FindAll(delegate(NoteItem k) { return PortOf(k.D) != null; });
            if (coms.Count == 0)
            {
                n.Extra += ks.Count;
                outp.Add(n);
                continue;
            }
            coms[0].Extra += 1 + n.Extra + ks.Count - coms.Count;   // the device itself and its other interfaces
            outp.AddRange(coms);   // a device with two COM ports gets both
        }
        return outp;
    }

    static bool IsInterface(Dev d) { return Regex.IsMatch(d.Id, "&MI_\\d\\d"); }

    // A composite device can reach the activity card a moment before its COM interface finishes
    // installing. Move it into the COM port's popup, so one plug-in is still one notification.
    void AbsorbCardParent(NoteItem com)
    {
        if (liveCard == null || liveCard.IsClosing || liveCard.Items == null || !IsInterface(com.D)) return;
        string vp = VidPid(com.D.Id);
        if (vp.Length == 0) return;
        NoteItem parent = liveCard.Items.Find(delegate(NoteItem o)
        {
            return !IsInterface(o.D) && VidPid(o.D.Id) == vp && SameEvent(o.Kind, com.Kind);
        });
        if (parent == null) return;
        liveCard.Items.Remove(parent);
        com.Extra += 1 + parent.Extra;
        if (liveCard.Items.Count == 0)
        {
            liveCard.Dismiss();
            liveCard = null;
            return;
        }
        FillCard(liveCard);
        liveCard.Prepare();
        liveCard.Invalidate();
        Restack();
    }

    // Shows the popups without plugging anything in: a device with a hub that came along, a failed
    // device, and 1.5 s later a second device that joins the first card. Ignores the filters, mutes and
    // "skip while in front", but follows the popup/balloon and sound options.
    void TestNotifications()
    {
        Dev kb = TestDev("USB\\VID_1234&PID_0001\\TEST", "Test Keyboard", "HIDClass", 0);
        Dev hub = TestDev("USB\\ROOT_HUB30\\TEST", "USB Root Hub (USB 3.0)", "USB", 0);
        Dev ser = TestDev("USB\\VID_1234&PID_5678\\TEST", "Test Serial Device (COM7)", "Ports", 0);
        Dev bad = TestDev("USB\\VID_DEAD&PID_BEEF\\TEST", "Test Device (enumeration failed)", "USB", 43);
        List<NoteItem> items = new List<NoteItem>();
        items.Add(MakeItem("Connected", kb, 0));
        items.Add(MakeItem("Connected", hub, 0));
        items.Add(MakeItem("Problem", bad, 0));
        if (!cbPopup.Checked)
        {
            items.Add(MakeItem("Connected", ser, 0));
            PlayKindSound("Problem");
            ShowBalloon(items, false, true);
            return;
        }
        ShowPopups(items);
        System.Windows.Forms.Timer later = new System.Windows.Forms.Timer();
        later.Interval = 1500;
        later.Tick += delegate
        {
            later.Stop();
            later.Dispose();
            List<NoteItem> more = new List<NoteItem>();
            more.Add(MakeItem("Connected", ser, 0));
            ShowPopups(more);
        };
        later.Start();
    }

    static Dev TestDev(string id, string name, string cls, int code)
    {
        Dev d = new Dev();
        d.Id = id;
        d.Name = name;
        d.Class = cls;
        d.Code = code;
        return d;
    }

    // Errors get popups of their own: they can stay until clicked, and close themselves when the device
    // is unplugged or recovers. Everything else goes on one activity card, which grows while it is up.
    // COM devices get popups of their own too, so their copy, terminal and nickname chips always have room.
    void ShowPopups(List<NoteItem> items)
    {
        List<NoteItem> probs = new List<NoteItem>(), coms = new List<NoteItem>(), rest = new List<NoteItem>();
        foreach (NoteItem n in items)
        {
            if (n.Kind == "Problem") probs.Add(n);
            else if (coms.Count < 3 && WantsComPopup(n)) coms.Add(n);
            else rest.Add(n);
        }

        bool sounded = false;
        if (probs.Count > 0)
        {
            PlayKindSound("Problem");
            sounded = true;
            if (probs.Count <= 3) foreach (NoteItem n in probs) ShowToast(BuildToast(n));
            else ShowProblemSummary(probs);
        }
        if (coms.Count > 0)
        {
            // A hub that arrived with the COM device folds into its popup rather than opening a card.
            bool onlyHubs = rest.TrueForAll(delegate(NoteItem n) { return IsHub(n.D); });
            foreach (NoteItem c in coms) AbsorbCardParent(c);
            if (!sounded) PlayKindSound(coms[0].Kind);
            sounded = true;
            for (int i = 0; i < coms.Count; i++) ShowComToast(coms[i], i == 0 && onlyHubs ? rest.Count : 0);
            if (onlyHubs) rest.Clear();
        }
        if (rest.Count > 0) AddToCard(rest, !sounded);
    }

    // A connected COM device, or one leaving while its popup is still up (that popup then shows it).
    bool WantsComPopup(NoteItem n)
    {
        if (PortOf(n.D) == null) return false;
        if (n.Kind == "Disconnected") return FindComToast(n.D.Id) != null;
        return true;
    }

    ToastForm FindComToast(string id)
    {
        foreach (ToastForm t in toasts)
            if (!t.IsClosing && string.Equals(t.ComId, id, StringComparison.OrdinalIgnoreCase)) return t;
        return null;
    }

    // One popup per COM device. The same device changing again while it is up updates it in place, and
    // one that left and came back reads as reconnected.
    void ShowComToast(NoteItem n, int hubs)
    {
        ToastForm t = FindComToast(n.D.Id);
        if (t != null && t.ComItem != null && t.ComItem.Kind == "Disconnected" && n.Kind == "Connected") n.Kind = "Reconnected";
        bool fresh = t == null;
        if (fresh)
        {
            t = new ToastForm();
            t.ComId = n.D.Id;
        }
        t.ComItem = n;
        t.ResetContent();
        FillOne(t, n);
        if (hubs > 0) t.AddLine("+ " + hubs + " USB hub" + (hubs == 1 ? "" : "s"), Theme.Dim);
        if (fresh) ShowToast(t);
        else
        {
            t.Prepare();
            t.Invalidate();
            Restack();
        }
    }

    void ShowProblemSummary(List<NoteItem> probs)
    {
        ToastForm t = new ToastForm();
        t.Head = "USB PROBLEMS";
        t.Accent = Theme.Orange;
        t.Title = probs.Count + " devices with problems";
        t.Stamp = DateTime.Now.ToString("HH:mm:ss");
        t.Sticky = cbSticky.Checked;
        if (!t.Sticky) t.DurationMs = Math.Max(30000, PopupMs);
        t.OnOpen = OpenToast;
        t.RowId = probs[0].D.Id;
        for (int i = 0; i < 3; i++)
            t.AddLine("! " + ShownName(probs[i].D) + "  (error " + probs[i].D.Code + ")", Theme.Orange);
        t.AddLine("(+" + (probs.Count - 3) + " more, see the list)", Theme.Dim);
        ShowToast(t);
    }

    // Adds events to the activity card on screen, or opens a new card if there is none. Joining an
    // open card restarts its countdown, so a burst of changes stays in one box.
    void AddToCard(List<NoteItem> add, bool sound)
    {
        bool fresh = liveCard == null || liveCard.IsClosing;
        if (fresh)
        {
            liveCard = new ToastForm();
            liveCard.Items = new List<NoteItem>();
        }
        foreach (NoteItem n in add) MergeItem(liveCard.Items, n);
        liveCard.Items = GroupInterfaces(liveCard.Items);
        FillCard(liveCard);
        if (fresh)
        {
            if (sound) PlayKindSound(add[0].Kind);
            ShowToast(liveCard);
        }
        else
        {
            liveCard.Prepare();
            liveCard.Invalidate();
            Restack();
        }
    }

    // A device already on the card is updated in place rather than listed twice. If it was removed
    // and is back, it reads as reconnected.
    static void MergeItem(List<NoteItem> list, NoteItem n)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (!string.Equals(list[i].D.Id, n.D.Id, StringComparison.OrdinalIgnoreCase)) continue;
            if (list[i].Kind == "Disconnected" && n.Kind == "Connected") n.Kind = "Reconnected";
            list[i] = n;
            return;
        }
        list.Add(n);
    }

    // One device looks like a normal single popup. Several become a list, newest first. Hubs that
    // came along with a real device (a USB-C port often brings its root hub) fold into a "+ 1 USB hub" line.
    void FillCard(ToastForm t)
    {
        List<NoteItem> devs = new List<NoteItem>(), hubs = new List<NoteItem>();
        foreach (NoteItem n in t.Items) (IsHub(n.D) ? hubs : devs).Add(n);
        if (devs.Count == 0)
        {
            devs = hubs;
            hubs = new List<NoteItem>();
        }

        t.ResetContent();
        if (devs.Count == 1) FillOne(t, devs[0]);
        else
        {
            int nc = 0, nd = 0, nr = 0, no = 0;
            foreach (NoteItem n in devs)
            {
                if (n.Kind == "Connected" || n.Kind == "Reconnected") nc++;
                else if (n.Kind == "Disconnected") nd++;
                else if (n.Kind == "Recovered") nr++;
                else no++;
            }
            List<string> parts = new List<string>();
            if (nc > 0) parts.Add(nc + " connected");
            if (nd > 0) parts.Add(nd + " disconnected");
            if (nr > 0) parts.Add(nr + " recovered");
            if (no > 0) parts.Add(no + " changed");

            t.Head = "USB ACTIVITY";
            t.Accent = nd + nr + no == 0 ? Theme.Green : nc + nr + no == 0 ? Theme.Red : Theme.Purple;
            t.Title = string.Join(", ", parts.ToArray());
            t.Stamp = DateTime.Now.ToString("HH:mm:ss");
            t.OnOpen = OpenToast;
            t.DurationMs = PopupMs;

            int show = devs.Count <= MaxCardLines ? devs.Count : MaxCardLines - 1;
            for (int i = devs.Count - 1; i >= devs.Count - show; i--)
            {
                NoteItem n = devs[i];
                string mark = n.Kind == "Disconnected" ? "- " : n.Kind == "Changed" ? "~ " : "+ ";
                string suffix = n.Kind == "Reconnected" ? "  (reconnected)"
                    : n.Kind == "Recovered" ? "  (OK after ~" + n.Secs.ToString("0.0") + " s)" : "";
                t.AddLine(mark + ShownName(n.D) + suffix, KindColor(n.Kind));
                if (t.RowId == null) t.RowId = n.D.Id;
                if (t.CopyText == null && n.Kind != "Disconnected") t.CopyText = PortOf(n.D);
            }
            if (devs.Count > show) t.AddLine("(+" + (devs.Count - show) + " more, see the list)", Theme.Dim);
        }
        if (hubs.Count > 0) t.AddLine("+ " + hubs.Count + " USB hub" + (hubs.Count == 1 ? "" : "s"), Theme.Dim);
    }

    ToastForm BuildToast(NoteItem n)
    {
        ToastForm t = new ToastForm();
        FillOne(t, n);
        return t;
    }

    // A single-device popup (also the activity card while it holds one device).
    void FillOne(ToastForm t, NoteItem n)
    {
        Dev d = n.D;
        t.Head = n.Kind.ToUpperInvariant();
        t.Accent = KindColor(n.Kind);
        t.Title = ShownName(d);
        t.RowId = d.Id;
        t.Stamp = DateTime.Now.ToString("HH:mm:ss");
        t.OnOpen = OpenToast;
        t.DurationMs = PopupMs;

        string port = PortOf(d);
        string vp = VidPid(d.Id);
        List<string> bits = new List<string>();
        if (port != null) bits.Add(port);
        if (vp.Length > 0) bits.Add(vp);
        if (LabelOf(d.Id) != null) bits.Insert(0, Regex.Replace(d.Name, "\\s*\\(COM\\d+\\)", ""));   // the Windows name, minus the port shown next to it
        if (bits.Count > 0) t.AddLine(string.Join("  \u00B7  ", bits.ToArray()), Theme.Dim);
        if (n.Extra > 0) t.AddLine("+ " + n.Extra + " interface" + (n.Extra == 1 ? "" : "s"), Theme.Dim);
        t.CopyText = port;
        if (port != null && n.Kind != "Disconnected" && !IsTestDev(d))
        {
            t.NameText = LabelOf(d.Id) != null ? "edit nickname" : "nickname";
            t.NameDev = d;
            t.OnName = OnToastName;
            t.TermPort = port;
            t.OnTerm = delegate(ToastForm f) { OpenTerminal(f.TermPort); };
        }

        string errText;
        switch (n.Kind)
        {
            case "Connected":
            case "Reconnected":
                t.AddLine("enumerated OK", Theme.Green);
                break;
            case "Disconnected":
                t.AddLine("disconnected", Theme.Red);
                t.CopyText = null;
                break;
            case "Recovered":
                t.AddLine("OK after ~" + n.Secs.ToString("0.0") + " s", Theme.Green);
                break;
            case "Problem":
                t.AddLine("ERROR " + d.Code, Theme.Orange);
                if (Problems.TryGetValue(d.Code, out errText)) t.AddLine(errText, Theme.Orange);
                t.Sticky = cbSticky.Checked;
                if (!t.Sticky) t.DurationMs = Math.Max(30000, PopupMs);
                t.DevId = d.Id;
                break;
            default:
                t.AddLine("status updated", Theme.Cyan);
                break;
        }
    }

    void ShowBalloon(List<NoteItem> items, bool summary, bool problem)
    {
        StringBuilder sb = new StringBuilder();
        string[] kinds = { "Connected", "Reconnected", "Disconnected", "Recovered", "Changed", "Problem" };
        foreach (string k in kinds)
        {
            List<Dev> ds = new List<Dev>();
            foreach (NoteItem n in items) if (n.Kind == k) ds.Add(n.D);
            AppendNames(sb, k, ds);
        }
        string title = problem ? "USB device problem"
            : summary ? "USB: " + items.Count + " more change" + (items.Count == 1 ? "" : "s")
            : "USB change";
        tray.ShowBalloonTip(3000, title, sb.ToString().Trim(),
            problem ? ToolTipIcon.Warning : ToolTipIcon.Info);
    }

    void AppendNames(StringBuilder sb, string label, List<Dev> devs)
    {
        if (devs.Count == 0) return;
        sb.Append(label).Append(": ");
        for (int i = 0; i < devs.Count && i < 2; i++)
        {
            if (i > 0) sb.Append("; ");
            sb.Append(ShownName(devs[i]));
        }
        if (devs.Count > 2) sb.Append(" (+" + (devs.Count - 2) + " more)");
        sb.AppendLine();
    }

    void PlayKindSound(string kind)
    {
        if (!cbSound.Checked) return;
        string file = kind == "Problem" ? "Windows Hardware Fail.wav"
            : kind == "Disconnected" ? "Windows Hardware Remove.wav"
            : "Windows Hardware Insert.wav";
        try
        {
            string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), Path.Combine("Media", file));
            if (File.Exists(path))
            {
                soundPlayer = new System.Media.SoundPlayer(path);
                soundPlayer.Play();
            }
            else System.Media.SystemSounds.Asterisk.Play();
        }
        catch { }
    }

    // ---- popup stack (a corner of the primary screen or the mouse's screen, newest nearest the corner) ----

    void ShowToast(ToastForm t)
    {
        t.Prepare();
        if (t.DevId != null) DismissToastsFor(t.DevId);   // a newer state replaces the old problem popup
        while (toasts.Count >= MaxToasts)
        {
            ToastForm old = toasts[0];
            toasts.RemoveAt(0);
            old.Dismiss();
        }
        toasts.Add(t);
        t.FormClosed += delegate { toasts.Remove(t); Restack(); };
        Restack();
        t.Show();
    }

    void DismissToastsFor(string id)
    {
        for (int i = toasts.Count - 1; i >= 0; i--)
        {
            if (!string.Equals(toasts[i].DevId, id, StringComparison.OrdinalIgnoreCase)) continue;
            ToastForm t = toasts[i];
            toasts.RemoveAt(i);
            t.Dismiss();
        }
        Restack();
    }

    void Restack()
    {
        Screen sc = popupOnMouseScreen ? Screen.FromPoint(Cursor.Position) : Screen.PrimaryScreen;
        Rectangle wa = sc.WorkingArea;
        bool top = popupCorner >= 2, left = popupCorner == 1 || popupCorner == 3;
        int y = top ? wa.Top + 12 : wa.Bottom - 12;
        for (int i = toasts.Count - 1; i >= 0; i--)   // newest nearest the corner
        {
            ToastForm t = toasts[i];
            int x = left ? wa.Left + 12 : wa.Right - t.Width - 12;
            if (top)
            {
                t.Location = new Point(x, y);
                y += t.Height + 8;
            }
            else
            {
                y -= t.Height;
                t.Location = new Point(x, y);
                y -= 8;
            }
        }
    }

    // Clicking a popup: bring the window forward and select that device's newest row.
    void OpenToast(ToastForm f)
    {
        BringToView();
        if (f.RowId != null) SelectLatestRow(f.RowId);
    }

    void SelectLatestRow(string id)
    {
        foreach (ListViewItem it in list.Items)
        {
            RowInfo ri = it.Tag as RowInfo;
            if (ri == null || !string.Equals(ri.Id, id, StringComparison.OrdinalIgnoreCase)) continue;
            list.SelectedItems.Clear();
            it.Selected = true;
            it.Focused = true;
            it.EnsureVisible();
            list.Focus();
            return;
        }
    }

    void SetStatus(int count, int problems, string note)
    {
        lblCount.Text = count + " devices present";
        lblProblems.Text = problems > 0 ? "!  " + problems + " with problems" : "";
        if (note != null) lblLast.Text = note;
    }

    string[] Fields(string tag, Dev d)
    {
        string vidpid = "-";
        Match m = Regex.Match(d.Id, "VID_([0-9A-Fa-f]{4})&PID_([0-9A-Fa-f]{4})");
        if (m.Success) vidpid = (m.Groups[1].Value + ":" + m.Groups[2].Value).ToUpper();
        Match mi = Regex.Match(d.Id, "&MI_(\\d\\d)");
        if (mi.Success) vidpid += "  MI_" + mi.Groups[1].Value;

        Match com = Regex.Match(d.Name, "\\((COM\\d+)\\)");
        string port = com.Success ? com.Groups[1].Value : "";

        string state = tag == "REMOVED" ? "disconnected" : "OK";
        if (d.Code != 0 && tag != "REMOVED")
        {
            string txt;
            state = "ERROR " + d.Code + (Problems.TryGetValue(d.Code, out txt) ? ": " + txt : "");
        }
        // The leading empty string is the gutter column.
        return new string[] { "", DateTime.Now.ToString("HH:mm:ss"), tag, ShownName(d), d.Class, vidpid, port, state };
    }

    void AddRow(string tag, Dev d, bool log)
    {
        string[] f = Fields(tag, d);
        ListViewItem item = new ListViewItem(f);
        RowInfo info = new RowInfo();
        info.Id = d.Id;
        info.Event = tag;
        info.Name = d.Name;
        info.Code = d.Code;
        item.Tag = info;
        if (LabelOf(d.Id) != null) item.ToolTipText = d.Name;   // hover a named row to see its Windows name
        list.Items.Insert(0, item);

        if (log && cbLog.Checked)
        {
            try
            {
                File.AppendAllText(logPath, DateTime.Now.ToString("yyyy-MM-dd ") + string.Join("\t", f, 1, f.Length - 1) + "\t" + d.Id + Environment.NewLine);
            }
            catch { }
        }
    }

    void ListCurrent()
    {
        if (prev == null) return;
        List<Dev> devs = new List<Dev>(prev.Values);
        devs.Sort(delegate(Dev a, Dev b) { return string.Compare(b.Id, a.Id, StringComparison.OrdinalIgnoreCase); });
        int anchor = TopIndex();
        list.BeginUpdate();
        foreach (Dev d in devs) AddRow("PRESENT", d, true);   // snapshots are logged too (tagged PRESENT)
        list.EndUpdate();
        KeepView(anchor, devs.Count);
        UpdateHint();
    }

    // Newest rows are inserted at the top. With auto-scroll on, jump back to the top so the
    // latest event is always visible. With it off, hold the view on whatever the user was
    // reading (if they were already at the top, new rows simply appear there).
    int TopIndex()
    {
        ListViewItem t = list.TopItem;
        return t == null ? 0 : t.Index;
    }

    void KeepView(int anchor, int added)
    {
        if (list.Items.Count == 0 || added == 0) return;
        if (cbAuto.Checked)
        {
            list.EnsureVisible(0);
        }
        else if (anchor > 0)
        {
            int idx = Math.Min(anchor + added, list.Items.Count - 1);
            list.TopItem = list.Items[idx];
        }
    }

    void CopyRows(bool idsOnly) { CopyRows(idsOnly, false); }

    void CopyRows(bool idsOnly, bool everything)
    {
        StringBuilder sb = new StringBuilder();
        List<ListViewItem> items = everything
            ? new List<ListViewItem>(Cast(list.Items))
            : new List<ListViewItem>(Cast(list.SelectedItems));
        foreach (ListViewItem i in items)
        {
            if (idsOnly) sb.AppendLine(((RowInfo)i.Tag).Id);
            else
            {
                string[] cols = new string[i.SubItems.Count - 1];   // skip the gutter column
                for (int k = 0; k < cols.Length; k++) cols[k] = i.SubItems[k + 1].Text;
                sb.AppendLine(string.Join("\t", cols));
            }
        }
        if (sb.Length > 0) Clipboard.SetText(sb.ToString());
    }

    static IEnumerable<ListViewItem> Cast(System.Collections.IEnumerable src)
    {
        foreach (object o in src) yield return (ListViewItem)o;
    }

    [STAThread]
    static void Main(string[] args)
    {
        // The elevated half of Clean up COM ports: do the job and exit, before the single-instance check.
        if (args.Length == 2 && string.Equals(args[0], "--purge-com", StringComparison.OrdinalIgnoreCase))
        {
            ComPorts.RunJob(args[1]);
            return;
        }

        bool tray = false;
        foreach (string a in args)
            if (string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase)) tray = true;

        // Single instance. A second normal launch brings the running window forward; a second
        // --tray launch (e.g. autostart while it is already running) just exits quietly.
        bool createdNew;
        using (Mutex single = new Mutex(true, "Local\\UsbWatch.SingleInstance", out createdNew))
        {
            if (!createdNew)
            {
                if (!tray) PostMessage((IntPtr)0xFFFF, ShowMsg, IntPtr.Zero, IntPtr.Zero);
                return;
            }
            Theme.LoadSaved(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "UsbWatch.ini"));
            Application.EnableVisualStyles();
            Application.Run(new MainForm(tray));
            GC.KeepAlive(single);
        }
    }
}
