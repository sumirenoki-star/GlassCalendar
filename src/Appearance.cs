using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

public partial class CalendarWindow {
  [DllImport("user32.dll", CharSet = CharSet.Auto)]
  static extern bool SystemParametersInfo(int uAction, int uParam, StringBuilder lpvParam, int fuWinIni);

  [DllImport("dwmapi.dll")]
  static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

  Form appearance;
  Bitmap desktopWallpaperSynced;
  Bitmap blurredGlassCache;
  Rectangle lastGlassBounds;
  int lastBlurRadius = -1;
  double lastOpacity = -1;
  bool lastLightMode = false;

  float DpiFactor {
    get {
      using (var g = CreateGraphics()) {
        return Math.Max(1f, g.DpiX / 96f);
      }
    }
  }

  void LoadDesktopWallpaperForGlass() {
    try {
      var sb = new StringBuilder(512);
      SystemParametersInfo(0x0073, sb.Capacity, sb, 0);
      string wpPath = sb.ToString();
      if (!File.Exists(wpPath)) {
        string transcoded = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes\TranscodedWallpaper");
        if (File.Exists(transcoded)) wpPath = transcoded;
      }
      if (!File.Exists(wpPath)) return;

      var bounds = Screen.PrimaryScreen.Bounds;
      using (var raw = new Bitmap(wpPath)) {
        var scaled = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(scaled)) {
          g.InterpolationMode = InterpolationMode.HighQualityBicubic;
          g.PixelOffsetMode = PixelOffsetMode.HighQuality;
          float ratio = Math.Max((float)bounds.Width / raw.Width, (float)bounds.Height / raw.Height);
          float w = raw.Width * ratio;
          float h = raw.Height * ratio;
          float x = (bounds.Width - w) / 2f;
          float y = (bounds.Height - h) / 2f;
          g.DrawImage(raw, x, y, w, h);
        }
        if (desktopWallpaperSynced != null) desktopWallpaperSynced.Dispose();
        desktopWallpaperSynced = scaled;
      }
    } catch { }
  }

  Bitmap GetTrueWebGlassBitmap() {
    if (desktopWallpaperSynced == null) LoadDesktopWallpaperForGlass();
    if (desktopWallpaperSynced == null || ClientSize.Width <= 0 || ClientSize.Height <= 0) return null;

    var curBounds = new Rectangle(Left, Top, ClientSize.Width, ClientSize.Height);
    if (blurredGlassCache != null &&
        curBounds == lastGlassBounds &&
        settings.Blur == lastBlurRadius &&
        Math.Abs(settings.Opacity - lastOpacity) < 0.005 &&
        settings.Light == lastLightMode) {
      return blurredGlassCache;
    }

    lastGlassBounds = curBounds;
    lastBlurRadius = settings.Blur;
    lastOpacity = settings.Opacity;
    lastLightMode = settings.Light;

    var screenOrigin = Screen.PrimaryScreen.Bounds.Location;
    var crop = new Rectangle(Left-screenOrigin.X, Top-screenOrigin.Y, ClientSize.Width, ClientSize.Height);
    var result = WallpaperBlur.Render(desktopWallpaperSynced, crop, settings.Blur * DpiFactor, settings.Opacity, settings.Light);

    if (blurredGlassCache != null) blurredGlassCache.Dispose();
    blurredGlassCache = result;
    return blurredGlassCache;
  }

  void ApplyAppearance() {
    settings.Zoom = Math.Max(70, Math.Min(150, settings.Zoom == 0 ? 100 : settings.Zoom));
    settings.Blur = Math.Max(0, Math.Min(36, settings.Blur));
    settings.Opacity = Math.Max(0.05, Math.Min(0.85, settings.Opacity));

    var area = Screen.FromControl(this).WorkingArea;

    if (settings.WindowWidth < 420 || settings.WindowHeight < 360) {
      int baseW = settings.WindowSize == "S" ? 780 : (settings.WindowSize == "L" ? 1280 : 980);
      int baseH = settings.WindowSize == "S" ? 650 : (settings.WindowSize == "L" ? 1040 : 820);
      double scale = settings.Zoom / 100.0;
      int targetW = (int)Math.Round(baseW * scale);
      int targetH = (int)Math.Round(baseH * scale);
      ClientSize = new Size(Math.Min(targetW, area.Width - 20), Math.Min(targetH, area.Height - 20));
    } else {
      ClientSize = new Size(Math.Min(settings.WindowWidth, area.Width - 20), Math.Min(settings.WindowHeight, area.Height - 20));
    }

    Left = Math.Max(area.Left, Math.Min(Left, area.Right - Width));
    Top = Math.Max(area.Top, Math.Min(Top, area.Bottom - Height));

    UpdateRoundedRegion();

    // 关键：使用 DWM 原生无描边圆角（DWMWCP_ROUND = 2）并禁用系统亮色边框（DWMWA_BORDER_COLOR = None）
    try {
      int cornerPref = 2;
      DwmSetWindowAttribute(Handle, 33, ref cornerPref, sizeof(int));
      int borderNone = unchecked((int)0xFFFFFFFE); // DWMWA_COLOR_NONE：彻底消除 Windows 11 窗口四周突出的系统亮框
      DwmSetWindowAttribute(Handle, 34, ref borderNone, sizeof(int));
    } catch { }

    lastBlurRadius = -1;
    Invalidate();
  }

  void UpdateRoundedRegion() {
    // 优先交由 Windows DWM 硬件抗锯齿圆角裁切，避免 GDI Region 产生阶梯状突出锯齿边
    try {
      int cornerPref = 2;
      if (DwmSetWindowAttribute(Handle, 33, ref cornerPref, sizeof(int)) == 0) {
        if (Region != null) { var old = Region; Region = null; old.Dispose(); }
        return;
      }
    } catch { }

    using (var p = new GraphicsPath()) {
      int r = 36;
      p.AddArc(0, 0, r, r, 180, 90);
      p.AddArc(Width - r, 0, r, r, 270, 90);
      p.AddArc(Width - r, Height - r, r, r, 0, 90);
      p.AddArc(0, Height - r, r, r, 90, 90);
      p.CloseFigure();
      var old = Region;
      Region = new Region(p);
      if (old != null) old.Dispose();
    }
  }

  void ApplySizePreset(string size) {
    settings.WindowSize = size;
    settings.WindowWidth = 0;
    settings.WindowHeight = 0;
    ApplyAppearance();
    Save();
  }

  // 复刻网页版的无边框深色圆角悬浮设置面板
  void ShowAppearance() {
    if (appearance != null && !appearance.IsDisposed) { appearance.Activate(); return; }
    var area = Screen.FromControl(this).WorkingArea;
    float scale=Math.Min(DpiFactor,Math.Min((area.Width-24)/600f,(area.Height-24)/202f));
    appearance=BuildWebSettings(scale);
    appearance.Left=Math.Max(area.Left+8,Math.Min(Left+(Width-appearance.Width)/2,area.Right-appearance.Width-8));
    appearance.Top=Math.Max(area.Top+8,Math.Min(Top+40,area.Bottom-appearance.Height-8));
    appearance.Show(this);
  }

  Button CreateStyledButton(string text, Color back, Color fore) {
    var b = new Button {
      Text = text,
      AutoSize = true,
      AutoSizeMode = AutoSizeMode.GrowAndShrink,
      Padding = new Padding(12, 6, 12, 6),
      Margin = new Padding(0, 0, 10, 0),
      FlatStyle = FlatStyle.Flat,
      BackColor = back,
      ForeColor = fore,
      Cursor = Cursors.Hand
    };
    b.FlatAppearance.BorderColor = Color.FromArgb(50, Color.White);
    return b;
  }

  void AddAdaptiveSlider(TableLayoutPanel table, int row, string title, int min, int max, int val, string suffix, Action<int> onChange) {
    var titleLbl = new Label { Text = title, AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = Color.FromArgb(148, 163, 184), Margin = new Padding(0, 10, 16, 10) };
    var valLbl = new Label {
      Text = val + suffix,
      AutoSize = true,
      Anchor = AnchorStyles.Left,
      Font = new Font("Consolas", 10.5f, FontStyle.Bold),
      ForeColor = Color.FromArgb(56, 189, 248),
      Margin = new Padding(12, 10, 0, 10)
    };
    var slider = new TrackBar {
      Dock = DockStyle.Fill,
      Minimum = min,
      Maximum = max,
      Value = Math.Max(min, Math.Min(max, val)),
      TickStyle = TickStyle.None,
      AutoSize = false,
      Height = (int)(30 * DpiFactor),
      Margin = new Padding(0, 6, 0, 6)
    };
    slider.ValueChanged += (s, e) => {
      onChange(slider.Value);
      valLbl.Text = slider.Value + suffix;
      ApplyAppearance();
    };
    table.Controls.Add(titleLbl, 0, row);
    table.Controls.Add(slider, 1, row);
    table.Controls.Add(valLbl, 2, row);
  }
}