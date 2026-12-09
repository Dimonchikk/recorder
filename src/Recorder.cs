// RPA-рекордер для Windows (порт recorder_tray.ps1 на C#).
// При старті показує вікно з кнопкою "Почати запис" (або закрити хрестиком).
// Пише ТІЛЬКИ кліки, назву активного вікна і скрін на кожен клік.
// Клавіші НЕ пишуться. Поки запис іде - іконка в треї.
// Зупинка: правий клік по іконці -> "Зупинити запис", подвійний клік, або Ctrl+Alt+Q.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Text.RegularExpressions;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Recorder")]
[assembly: AssemblyProduct("RPA Recorder")]
[assembly: AssemblyVersion(RecorderApp.VERSION)]
[assembly: AssemblyFileVersion(RecorderApp.VERSION)]

static class Win
{
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int n);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X; public int Y; }
}

class RecorderApp
{
    public const string VERSION = "1.1.0";
    const string Repo = "Dimonchikk/recorder";

    static readonly int[] MouseVks = { 0x01, 0x02, 0x04 };
    static readonly Dictionary<int, string> MouseNames = new Dictionary<int, string> {
        { 0x01, "left" }, { 0x02, "right" }, { 0x04, "middle" } };

    string here;
    string log;
    string shots;
    Form form;
    NotifyIcon notify;
    Icon appIcon;
    LinkLabel updateLink;
    string updateUrl;
    string updateVersion;
    System.Windows.Forms.Timer timer;
    System.Windows.Forms.Timer showTimer;
    int showCount;
    readonly Dictionary<int, bool> prev = new Dictionary<int, bool>();
    bool stopped;

    [STAThread]
    static void Main(string[] args)
    {
        bool created;
        using (var mutex = new Mutex(true, "Local\\RpaRecorder_SingleInstance", out created))
        {
            if (!created) return; // рекордер уже запущено
            try
            {
                try { Win.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                new RecorderApp().Run(args);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Помилка запуску рекордера:" + Environment.NewLine + Environment.NewLine + ex,
                    "Рекордер - помилка", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }

    void Run(string[] args)
    {
        here = AppDomain.CurrentDomain.BaseDirectory;
        bool atBoot = Array.IndexOf(args, "--autostart") >= 0;

        EnsureAutostart();

        // невелика пауза, щоб при вмиканні Windows робочий стіл встиг завантажитись
        if (atBoot) Thread.Sleep(3000);

        try { appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        if (appIcon == null) appIcon = SystemIcons.Application;

        BuildForm();
        CheckForUpdates();
        Application.Run(form);
    }

    // Автозапуск при вмиканні Windows: файл у папці "Автозавантаження" (shell:startup).
    static string AutostartPath()
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "recorder_autostart.vbs");
    }

    // Якщо exe перемістили або видалили, автозапуск мовчки нічого не робить (без помилки).
    void EnsureAutostart()
    {
        try
        {
            string vbs = AutostartPath();
            string exe = Application.ExecutablePath;
            string content =
                "p = \"" + exe + "\"\r\n" +
                "If CreateObject(\"Scripting.FileSystemObject\").FileExists(p) Then\r\n" +
                "  CreateObject(\"WScript.Shell\").Run \"\"\"\" & p & \"\"\" --autostart\", 1, False\r\n" +
                "End If\r\n";
            if (!File.Exists(vbs) || File.ReadAllText(vbs) != content)
                File.WriteAllText(vbs, content, Encoding.Unicode);
        }
        catch { }
    }

    void BuildForm()
    {
        form = new Form();
        form.Text = "Запис дій  v" + VERSION;
        form.Icon = appIcon;
        form.ClientSize = new Size(424, 215);
        form.StartPosition = FormStartPosition.CenterScreen;
        form.FormBorderStyle = FormBorderStyle.FixedDialog;
        form.MaximizeBox = false;
        form.MinimizeBox = false;
        form.TopMost = true;
        form.ShowInTaskbar = true;
        form.AutoScaleMode = AutoScaleMode.Dpi;
        form.Shown += (s, e) => form.Activate();

        var label = new Label();
        label.Text = "Почати запис дій на цьому комп'ютері?" + Environment.NewLine + Environment.NewLine +
                     "Записуються кліки та знімки екрана (для автоматизації)." + Environment.NewLine +
                     "Клавіатура НЕ записується." + Environment.NewLine + Environment.NewLine +
                     "Не треба - просто закрий це вікно (хрестик угорі справа).";
        label.Size = new Size(400, 110);
        label.Location = new Point(15, 12);
        form.Controls.Add(label);

        var btn = new Button();
        btn.Text = "Почати запис";
        btn.Size = new Size(180, 40);
        btn.Location = new Point(122, 135);
        btn.Click += (s, e) => StartRecording();
        form.Controls.Add(btn);
        form.AcceptButton = btn;

        var uninstall = new LinkLabel();
        uninstall.Text = "Видалити програму";
        uninstall.AutoSize = true;
        uninstall.Location = new Point(15, 190);
        uninstall.LinkClicked += (s, e) => Uninstall();
        form.Controls.Add(uninstall);

        updateLink = new LinkLabel();
        updateLink.AutoSize = true;
        updateLink.Visible = false;
        updateLink.LinkColor = Color.FromArgb(214, 110, 0);
        updateLink.Location = new Point(220, 190);
        updateLink.LinkClicked += (s, e) => OpenUpdate();
        form.Controls.Add(updateLink);

        // примусово виводити вікно наперед кілька разів (для старту Windows)
        showTimer = new System.Windows.Forms.Timer();
        showTimer.Interval = 400;
        showTimer.Tick += (s, e) =>
        {
            showCount++;
            Win.ShowWindow(form.Handle, 5); // SW_SHOW
            form.TopMost = false;
            form.TopMost = true;
            Win.SetForegroundWindow(form.Handle);
            form.Activate();
            if (showCount >= 8) showTimer.Stop();
        };
        form.Load += (s, e) => showTimer.Start();
    }

    void StartRecording()
    {
        showTimer.Stop();
        string session = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string root = Path.Combine(here, "record_" + session);
        shots = Path.Combine(root, "screenshots");
        Directory.CreateDirectory(shots);
        log = Path.Combine(root, "events.jsonl");

        notify = new NotifyIcon();
        notify.Icon = appIcon;
        notify.Text = "Запис дій іде (кліки + скріни)";
        var menu = new ContextMenuStrip();
        menu.Items.Add("Зупинити запис", null, (s, e) => StopRec());
        if (updateUrl != null)
            menu.Items.Add("Доступне оновлення v" + updateVersion, null, (s, e) => OpenUpdate());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Видалити програму", null, (s, e) => Uninstall());
        notify.ContextMenuStrip = menu;
        notify.DoubleClick += (s, e) => StopRec();
        notify.Visible = true;

        foreach (int vk in MouseVks) prev[vk] = IsDown(vk);

        timer = new System.Windows.Forms.Timer();
        timer.Interval = 50;
        timer.Tick += (s, e) => Tick();

        WriteEvent(new List<KeyValuePair<string, object>> {
            Kv("type", "session_start"), Kv("session", session) });
        timer.Start();
        form.Hide();
    }

    void Tick()
    {
        if (stopped) return;
        if (IsDown(0x11) && IsDown(0x12) && IsDown(0x51)) { StopRec(); return; } // Ctrl+Alt+Q
        foreach (int vk in MouseVks)
        {
            bool d = IsDown(vk);
            bool was;
            prev.TryGetValue(vk, out was);
            if (d && !was)
            {
                Win.POINT p;
                Win.GetCursorPos(out p);
                string name = DateTime.Now.ToString("HHmmss_fff") + "_click.png";
                try { SaveShot(Path.Combine(shots, name)); } catch { }
                WriteEvent(new List<KeyValuePair<string, object>> {
                    Kv("type", "click"), Kv("button", MouseNames[vk]),
                    Kv("x", p.X), Kv("y", p.Y), Kv("shot", name) });
            }
            prev[vk] = d;
        }
    }

    void StopRec()
    {
        if (stopped) return;
        stopped = true;
        if (timer != null) timer.Stop();
        if (log != null) WriteEvent(new List<KeyValuePair<string, object>> { Kv("type", "session_end") });
        if (notify != null) { notify.Visible = false; notify.Dispose(); }
        form.Close();
    }

    // Перевірка оновлень: останній реліз на GitHub (у фоні, помилки ігноруються)
    void CheckForUpdates()
    {
        var t = new Thread(() =>
        {
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072; // TLS 1.2
                using (var wc = new WebClient())
                {
                    wc.Headers[HttpRequestHeader.UserAgent] = "RPA-Recorder/" + VERSION;
                    wc.Encoding = Encoding.UTF8;
                    string json = wc.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest");
                    var tag = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([^\"]+)\"");
                    var url = Regex.Match(json, "\"html_url\"\\s*:\\s*\"(https://github.com/[^\"]+/releases/tag/[^\"]+)\"");
                    if (!tag.Success) return;
                    string latest = tag.Groups[1].Value;
                    if (!IsNewer(latest, VERSION)) return;
                    string link = url.Success ? url.Groups[1].Value : "https://github.com/" + Repo + "/releases/latest";
                    form.BeginInvoke((Action)(() => ShowUpdate(latest, link)));
                }
            }
            catch { }
        });
        t.IsBackground = true;
        t.Start();
    }

    static bool IsNewer(string latest, string current)
    {
        Version a, b;
        if (!Version.TryParse(latest, out a) || !Version.TryParse(current, out b)) return false;
        return a > b;
    }

    void ShowUpdate(string version, string url)
    {
        updateVersion = version;
        updateUrl = url;
        updateLink.Text = "Доступне оновлення v" + version;
        updateLink.Visible = true;
        if (notify != null && notify.ContextMenuStrip != null)
            notify.ContextMenuStrip.Items.Insert(1, new ToolStripMenuItem("Доступне оновлення v" + version, null, (s, e) => OpenUpdate()));
    }

    void OpenUpdate()
    {
        if (updateUrl == null) return;
        try { Process.Start(updateUrl); } catch { }
    }

    // Видаляє лише програму (exe + автозапуск). Папки record_... зі скрінами залишаються.
    void Uninstall()
    {
        var answer = MessageBox.Show(form,
            "Видалити програму?" + Environment.NewLine + Environment.NewLine +
            "Буде видалено Recorder.exe і вимкнено автозапуск." + Environment.NewLine +
            "Записи (папки record_... зі скрінами) залишаться на місці.",
            "Видалити рекордер", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
        if (answer != DialogResult.Yes) return;

        try { string vbs = AutostartPath(); if (File.Exists(vbs)) File.Delete(vbs); } catch { }

        // exe не може видалити сам себе, поки працює: прибираємо його через 2 секунди після виходу
        try
        {
            var psi = new ProcessStartInfo("cmd.exe",
                "/c ping 127.0.0.1 -n 3 > nul & del /f /q \"" + Application.ExecutablePath + "\"");
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            psi.WindowStyle = ProcessWindowStyle.Hidden;
            Process.Start(psi);
        }
        catch { }

        MessageBox.Show(form,
            "Програму видалено. Записи залишились у папці:" + Environment.NewLine + here,
            "Видалити рекордер", MessageBoxButtons.OK, MessageBoxIcon.Information);

        if (log != null) StopRec(); else { stopped = true; form.Close(); }
    }

    static bool IsDown(int vk) { return (Win.GetAsyncKeyState(vk) & 0x8000) != 0; }

    static void SaveShot(string path)
    {
        Rectangle b = SystemInformation.VirtualScreen;
        using (var bmp = new Bitmap(b.Width, b.Height))
        using (var g = Graphics.FromImage(bmp))
        {
            g.CopyFromScreen(b.X, b.Y, 0, 0, bmp.Size);
            bmp.Save(path, ImageFormat.Png);
        }
    }

    static string ActiveWindow()
    {
        var sb = new StringBuilder(512);
        Win.GetWindowText(Win.GetForegroundWindow(), sb, 512);
        return sb.ToString();
    }

    static KeyValuePair<string, object> Kv(string k, object v) { return new KeyValuePair<string, object>(k, v); }

    void WriteEvent(List<KeyValuePair<string, object>> fields)
    {
        fields.Add(Kv("t", DateTime.Now.ToString("o")));
        fields.Add(Kv("window", ActiveWindow()));
        var sb = new StringBuilder("{");
        for (int i = 0; i < fields.Count; i++)
        {
            if (i > 0) sb.Append(',');
            sb.Append(Json(fields[i].Key)).Append(':');
            object v = fields[i].Value;
            if (v is int) sb.Append((int)v);
            else sb.Append(Json(Convert.ToString(v)));
        }
        sb.Append("}\n");
        try { File.AppendAllText(log, sb.ToString(), new UTF8Encoding(false)); } catch { }
    }

    static string Json(string s)
    {
        var sb = new StringBuilder("\"");
        foreach (char c in s ?? "")
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20) sb.AppendFormat("\\u{0:x4}", (int)c);
                    else sb.Append(c);
                    break;
            }
        }
        return sb.Append('"').ToString();
    }
}
