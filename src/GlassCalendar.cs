using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public class Item { public string EndDate,EndTime; public bool? AllDay; public string Id, Date, Title, Time, Color = "emerald"; }
public class Settings {
  public List<Item> Occurrences = new List<Item>();
  public string AppleUser="",AppleSecret=""; public bool AppleChina; public List<CloudBook> Books=new List<CloudBook>(); public List<CloudEntry> CloudRows=new List<CloudEntry>();
  public int X = 60, Y = 84, WindowWidth = 0, WindowHeight = 0, Zoom = 100, Blur = 18;
  public double Opacity = 0.28;
  public string WindowSize = "M", IcsUrl = "";
  public bool Light = false, Locked = false;
  public List<CalendarCategory> Categories = CategoryCatalog.Defaults();
  public List<Item> Events = new List<Item>();
}

public partial class CalendarWindow : Form {
  [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] static extern bool ReleaseCapture();
  [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int z, uint flags);

  readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GlassDesktopCalendar");
  Settings settings = new Settings();
  DateTime month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
  DateTime selected = DateTime.Today;
  NotifyIcon tray; ContextMenuStrip menu; bool ready; string statusMessage = "";
  bool isResizing = false; Point resizeStartScreen; Size resizeStartSize;

  public CalendarWindow() {
    Directory.CreateDirectory(folder);
    try {
      if (File.Exists(DataPath))
        settings = new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Deserialize<Settings>(File.ReadAllText(DataPath, Encoding.UTF8));
    } catch { }
    settings = settings ?? new Settings();
    settings.Events = settings.Events ?? new List<Item>();
    if(settings.Categories==null||settings.Categories.Count==0)settings.Categories=CategoryCatalog.Defaults();

    Text = "极简毛玻璃桌面日历"; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; DoubleBuffered = true; AllowDrop = true;
    BackColor = Color.FromArgb(15, 23, 42); Font = new Font("Microsoft YaHei UI", 10f); ClientSize = new Size(980, 820);
    StartPosition = FormStartPosition.Manual; Location = new Point(settings.X, settings.Y);
    if (!Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(Bounds))) Location = new Point(60, 84);

    LoadDesktopWallpaperForGlass();

    menu = new GlassMenu(DpiFactor); InitCloud();
    menu.Items.Add("新增日程...", null, (s, e) => OpenDayManager(selected));
    menu.Items.Add("导入 Outlook / iCloud (.ics)...", null, (s, e) => ShowImportDialog());
    menu.Items.Add("回到今天", null, (s, e) => { selected = DateTime.Today; month = new DateTime(selected.Year, selected.Month, 1); Invalidate(); });
    menu.Items.Add("外观与毛玻璃控制中心...", null, (s, e) => ShowAppearance());
    menu.Items.Add("打开数据存储目录", null, (s, e) => System.Diagnostics.Process.Start(folder));
    menu.Items.Add(new ToolStripSeparator());
    menu.Items.Add("退出桌面日历", null, (s, e) => Close());
    ContextMenuStrip = menu;

    Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
    var traySize = SystemInformation.SmallIconSize;
    var trayIconStream = typeof(CalendarWindow).Assembly.GetManifestResourceStream("GlassCalendar.ico");
    Icon trayIcon = trayIconStream == null ? Icon : new Icon(trayIconStream, traySize);
    tray = new NotifyIcon { Icon = trayIcon, Text = "极简毛玻璃桌面日历", Visible = true, ContextMenuStrip = menu };
    tray.DoubleClick += (s, e) => { Show(); WindowState = FormWindowState.Normal; Activate(); };
    Deactivate += (s, e) => { if (OwnedForms.Length == 0) PinToDesktopBottom(); };
    FormClosing += (s, e) => { Save(); tray.Visible = false; tray.Dispose(); if(trayIconStream != null){trayIcon.Dispose(); trayIconStream.Dispose();} };
    LocationChanged += (s, e) => {
      if (ready && WindowState == FormWindowState.Normal) {
        settings.X = Left; settings.Y = Top;
        Invalidate();
      }
    };
    Shown += (s, e) => { ApplyAppearance(); ready = true; PinToDesktopBottom(); };

    DragEnter += (s, e) => { if (e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy; };
    DragDrop += (s, e) => {
      var files = e.Data.GetData(DataFormats.FileDrop) as string[];
      if (files != null && files.Length > 0 && files[0].EndsWith(".ics", StringComparison.OrdinalIgnoreCase)) ImportIcsFileFromPath(files[0]);
    };

    var timer = new Timer { Interval = 30000 }; timer.Tick += (s, e) => Invalidate(); timer.Start();
  }

  void PinToDesktopBottom() { SetWindowPos(Handle, new IntPtr(1), 0, 0, 0, 0, 0x0013); }
  protected override void WndProc(ref Message m) {
    if (m.Msg == 0x0112 && ((int)m.WParam & 0xFFF0) == 0xF020) { PinToDesktopBottom(); return; }
    base.WndProc(ref m);
  }

  string DataPath { get { return Path.Combine(folder, "calendar.json"); } }
  void Save() {
    ordered=null;
    try {
      var tmp = DataPath + ".tmp";
      File.WriteAllText(tmp, new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.Serialize(settings), Encoding.UTF8);
      if (File.Exists(DataPath)) File.Replace(tmp, DataPath, DataPath + ".bak"); else File.Move(tmp, DataPath);
    } catch { }
  }

  DateTime First { get { return month.AddDays(-(((int)month.DayOfWeek + 6) % 7)); } }

  protected override void OnPaint(PaintEventArgs e) {
    base.OnPaint(e);
    PaintCalendar(e.Graphics);
  }

  protected override void OnMouseDown(MouseEventArgs e) {
    base.OnMouseDown(e);
    if (e.Button != MouseButtons.Left) return;
    var p = e.Location;

    if (!settings.Locked && resizeGripRect.Contains(p)) { isResizing = true; resizeStartScreen = Cursor.Position; resizeStartSize = ClientSize; Capture = true; return; }
    if (previousButton.Contains(p))   { month = month.AddMonths(-1); Invalidate(); return; }
    if (todayButton.Contains(p))      { selected = DateTime.Today; month = new DateTime(selected.Year, selected.Month, 1); Invalidate(); return; }
    if (nextButton.Contains(p))       { month = month.AddMonths(1); Invalidate(); return; }
    if (addButton.Contains(p))        { OpenDayManager(selected); return; }
    if (syncButton.Contains(p)) { if (settings.Books.Count == 0) SetupApple(); else SyncApple(true); return; }
    if (appearanceButton.Contains(p)) { ShowAppearance(); return; }

    int cell = CellAt(p);
    if (cell >= 0) { selected = First.AddDays(cell); month = new DateTime(selected.Year, selected.Month, 1); Invalidate(); OpenDayManager(selected); return; }
    if (!settings.Locked) { ReleaseCapture(); SendMessage(Handle, 0xA1, new IntPtr(2), IntPtr.Zero); Invalidate(); }
  }

  protected override void OnMouseMove(MouseEventArgs e) {
    base.OnMouseMove(e);
    if (isResizing) {
      Point cur = Cursor.Position;
      var area = Screen.FromControl(this).WorkingArea;
      int newW = Math.Max(480, Math.Min(area.Width - 20, resizeStartSize.Width + (cur.X - resizeStartScreen.X)));
      int newH = Math.Max(400, Math.Min(area.Height - 20, resizeStartSize.Height + (cur.Y - resizeStartScreen.Y)));
      settings.WindowWidth = newW; settings.WindowHeight = newH; ClientSize = new Size(newW, newH);
      UpdateRoundedRegion(); Invalidate(); return;
    }
    var p = e.Location;
    int cell = CellAt(p);
    bool hs = syncButton.Contains(p), hp = previousButton.Contains(p), ht = todayButton.Contains(p), hn = nextButton.Contains(p), ha = addButton.Contains(p), hap = appearanceButton.Contains(p), hGrip = !settings.Locked && resizeGripRect.Contains(p);
    Cursor = hGrip ? Cursors.SizeNWSE : (cell >= 0 || hp || ht || hn || ha || hap || hs) ? Cursors.Hand : Cursors.Default;
    if (cell != hoverCell || hp != hoverPrev || ht != hoverToday || hn != hoverNext || ha != hoverAdd || hap != hoverAppearance || hs != hoverSync) {
      hoverCell = cell; hoverPrev = hp; hoverToday = ht; hoverNext = hn; hoverAdd = ha; hoverAppearance = hap; hoverSync = hs;
      Invalidate();
    }
  }

  protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (isResizing) { isResizing = false; Capture = false; Save(); } }
  protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hoverCell = -1; hoverPrev = hoverToday = hoverNext = hoverAdd = hoverAppearance = hoverSync = false; Invalidate(); }

  void ShowImportDialog() {
    float dpi = DpiFactor;
    using (var f = new Form {
      Text = "导入 Outlook / iCloud 日历 (.ics)",
      AutoSize = true,
      AutoSizeMode = AutoSizeMode.GrowAndShrink,
      StartPosition = FormStartPosition.CenterScreen,
      FormBorderStyle = FormBorderStyle.FixedDialog,
      MaximizeBox = false, MinimizeBox = false,
      Font = new Font("Microsoft YaHei UI", 10f),
      BackColor = Color.FromArgb(15, 23, 42),
      ForeColor = Color.White,
      Padding = new Padding(24)
    }) {
      var layout = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3 };
      var topFlow = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false };

      var pickBtn = CreateStyledButton("📂 选择电脑上的 .ics 文件导入...", Color.FromArgb(16, 185, 129), Color.FromArgb(15, 23, 42));
      var clearBtn = CreateStyledButton("🗑 清空现有日程 (" + settings.Events.Count + ")", Color.FromArgb(136, 19, 55), Color.White);
      topFlow.Controls.Add(pickBtn);
      topFlow.Controls.Add(clearBtn);

      var diagLabel = new Label {
        Text = "提示：你也可以直接把下载好的 .ics 文件用鼠标拖进日历主窗口！",
        AutoSize = true,
        MaximumSize = new Size((int)(460 * dpi), 0),
        ForeColor = Color.FromArgb(125, 211, 252),
        Margin = new Padding(0, 16, 0, 16)
      };

      pickBtn.Click += (s, e) => {
        using (var ofd = new OpenFileDialog { Title = "选择 .ics 日历文件", Filter = "日历文件 (*.ics)|*.ics|所有文件 (*.*)|*.*" }) {
          if (ofd.ShowDialog(f) == DialogResult.OK) {
            diagLabel.Text = ImportIcsFileFromPath(ofd.FileName);
            clearBtn.Text = "🗑 清空现有日程 (" + settings.Events.Count + ")";
          }
        }
      };
      clearBtn.Click += (s, e) => {
        if (MessageBox.Show("清空全部本地日程？", "确认清空", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
        settings.Events.Clear(); Save(); Invalidate();
        clearBtn.Text = "🗑 清空现有日程 (0)";
        diagLabel.Text = "已清空所有日程。";
      };

      var closeBtn = CreateStyledButton("完成", Color.FromArgb(14, 165, 233), Color.White);
      closeBtn.Anchor = AnchorStyles.Right;
      closeBtn.Click += (s, e) => f.Close();

      layout.Controls.Add(topFlow, 0, 0);
      layout.Controls.Add(diagLabel, 0, 1);
      layout.Controls.Add(closeBtn, 0, 2);
      f.Controls.Add(layout);
      f.ShowDialog(this);
    }
  }

  string ImportIcsFileFromPath(string filePath) {
    try { return ParseAndMergeIcsContent(File.ReadAllText(filePath, Encoding.UTF8), Path.GetFileName(filePath)); }
    catch (Exception ex) { return "读取失败：" + ex.Message; }
  }

  string ParseAndMergeIcsContent(string rawIcsText, string sourceName) {
    if (String.IsNullOrEmpty(rawIcsText) || rawIcsText.IndexOf("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase) < 0) return "不是有效的 ICS 文件。";
    string unfolded = Regex.Replace(rawIcsText, @"\r?\n[ \t]", "");
    var blocks = Regex.Split(unfolded, @"BEGIN:VEVENT", RegexOptions.IgnoreCase).Skip(1).ToArray();
    int addedCount = 0;

    // 导入真实 .ics 时自动移除内置的 4 条 demo 演示日程
    settings.Events.RemoveAll(e => e.Id != null && e.Id.StartsWith("demo"));

    var existingKeys = new HashSet<string>(settings.Events.Select(e => (e.Date ?? "") + "_" + (e.Time ?? "") + "_" + (e.Title ?? "")));

    foreach (var rawBlock in blocks) {
      string block = Regex.Split(rawBlock, @"END:VEVENT", RegexOptions.IgnoreCase)[0];
      string summary = "", dtStartRaw = "";
      foreach (var rawLine in block.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)) {
        string line = rawLine.Trim();
        if (line.StartsWith("SUMMARY", StringComparison.OrdinalIgnoreCase)) { int idx = line.IndexOf(':'); if (idx >= 0) summary = line.Substring(idx + 1).Trim(); }
        else if (line.StartsWith("DTSTART", StringComparison.OrdinalIgnoreCase)) { int idx = line.LastIndexOf(':'); if (idx >= 0) dtStartRaw = line.Substring(idx + 1).Trim(); }
      }
      if (String.IsNullOrEmpty(dtStartRaw)) continue;
      if (String.IsNullOrEmpty(summary)) summary = "(无标题日程)";
      var m = Regex.Match(dtStartRaw, @"(\d{4})(\d{2})(\d{2})(?:T(\d{2})(\d{2}))?", RegexOptions.IgnoreCase);
      if (!m.Success) continue;
      string dStr = m.Groups[1].Value + "-" + m.Groups[2].Value + "-" + m.Groups[3].Value;
      string tStr = (m.Groups[4].Success && m.Groups[5].Success) ? (m.Groups[4].Value + ":" + m.Groups[5].Value) : "";
      string key = dStr + "_" + tStr + "_" + summary;
      if (!existingKeys.Contains(key)) {
        settings.Events.Add(new Item { Id = Guid.NewGuid().ToString(), Date = dStr, Time = tStr, Title = summary, Color = "emerald" });
        existingKeys.Add(key); addedCount++;
      }
    }
    statusMessage = String.Format("已导入「{0}」· 本地 {1} 项日程", sourceName, settings.Events.Count);
    Save(); Invalidate();
    return String.Format("成功导入 {0} 项新日程（扫描到 {1} 个事件）！", addedCount, blocks.Length);
  }

  [STAThread]
  public static void Main() {
    try { SetProcessDPIAware(); } catch { }
    bool created;
    using (var mutex = new System.Threading.Mutex(true, "Local\\GlassDesktopCalendar", out created)) {
      if (!created) { MessageBox.Show("请先从托盘菜单退出旧版日历，再打开此版本。", "日历正在运行"); return; }
      Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
      Application.Run(new CalendarWindow());
    }
  }
}







