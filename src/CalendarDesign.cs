using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

public partial class CalendarWindow {
  RectangleF previousButton, todayButton, nextButton, addButton;
  RectangleF appearanceButton, resizeGripRect;
  RectangleF[] cellRects = new RectangleF[42];

  int hoverCell = -1;
  bool hoverPrev, hoverToday, hoverNext, hoverAdd, hoverAppearance;
  readonly ToolTip dayTip = new ToolTip { InitialDelay = 250, ReshowDelay = 150, AutoPopDelay = 15000 };

  static GraphicsPath Rounded(RectangleF r, float radius) {
    var p = new GraphicsPath();
    float d = Math.Min(radius * 2, Math.Min(r.Width, r.Height));
    if (d <= 1f) { p.AddRectangle(r); return p; }
    p.AddArc(r.X, r.Y, d, d, 180, 90);
    p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
    p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
    p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
    p.CloseFigure();
    return p;
  }

  static void Pill(Graphics g, RectangleF r, float radius, Color fill, Color border, float borderWidth = 1f) {
    using (var p = Rounded(r, radius)) {
      if (fill.A > 0) using (var b = new SolidBrush(fill)) g.FillPath(b, p);
      if (border.A > 0) using (var pen = new Pen(border, borderWidth)) g.DrawPath(pen, p);
    }
  }

  static void DrawCrispText(Graphics g, string text, string fontName, float pixelSize, FontStyle style, Color color, RectangleF rect, bool center = false, bool right = false) {
    using (var f = new Font(fontName, Math.Max(8f, pixelSize), style, GraphicsUnit.Pixel))
    using (var b = new SolidBrush(color))
    using (var fmt = new StringFormat(StringFormat.GenericTypographic) {
      Trimming = StringTrimming.EllipsisCharacter,
      FormatFlags = StringFormatFlags.NoWrap,
      LineAlignment = StringAlignment.Center,
      Alignment = center ? StringAlignment.Center : (right ? StringAlignment.Far : StringAlignment.Near)
    }) {
      g.DrawString(text, f, b, rect, fmt);
    }
  }

  Color ItemColor(Item item) { return CategoryCatalog.Resolve(settings.Categories,item.Color); }

  void ComputeLayout() {
    float W = ClientSize.Width;
    float H = ClientSize.Height;
    float s = Math.Min(W / 490f, H / 430f);

    float headerH = 52f * s;
    float weekH = 28f * s;
    float footerH = 30f * s;

    float btnH = 26f * s;
    float btnY = (headerH - btnH) / 2f;

    // 完全复刻下方网页版右上角布局： <  今天  >  + 日程（移除多余的绿色导入按钮，保持极简）
    addButton      = new RectangleF(W - 14f * s - 62f * s, btnY, 62f * s, btnH);
    nextButton     = new RectangleF(addButton.X - 6f * s - 24f * s, btnY, 24f * s, btnH);
    todayButton    = new RectangleF(nextButton.X - 4f * s - 42f * s, btnY, 42f * s, btnH);
    previousButton = new RectangleF(todayButton.X - 4f * s - 24f * s, btnY, 24f * s, btnH);

    float gridTop = headerH + weekH + 6f * s;
    float gridBottom = H - footerH - 6f * s;
    float padX = 8f * s;
    float gap = 4.5f * s;
    float cellW = (W - padX * 2f - gap * 6f) / 7f;
    float cellH = (gridBottom - gridTop - gap * 5f) / 6f;

    for (int i = 0; i < 42; i++) {
      int col = i % 7;
      int row = i / 7;
      cellRects[i] = new RectangleF(padX + col * (cellW + gap), gridTop + row * (cellH + gap), cellW, cellH);
    }

    float fBtnH = footerH - 8f * s;
    float fBtnY = H - footerH + 4f * s;
    appearanceButton = new RectangleF(W - 14f * s - 44f * s, fBtnY, 44f * s, fBtnH);
    resizeGripRect   = new RectangleF(W - 22f * s, H - 22f * s, 22f * s, 22f * s);
  }

  int CellAt(Point p) {
    for (int i = 0; i < 42; i++)
      if (cellRects[i].Contains(p)) return i;
    return -1;
  }

  void PaintCalendar(Graphics g) {
    ComputeLayout();
    float W = ClientSize.Width;
    float H = ClientSize.Height;
    float s = Math.Min(W / 490f, H / 430f);

    var glassBmp = GetTrueWebGlassBitmap();
    if (glassBmp != null) {
      g.DrawImageUnscaled(glassBmp, 0, 0);
    } else {
      g.Clear(settings.Light ? Color.FromArgb(241, 245, 249) : Color.FromArgb(15, 23, 42));
    }

    g.SmoothingMode = SmoothingMode.AntiAlias;
    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
    g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

    float headerH = 52f * s;
    float weekH = 28f * s;
    float footerH = 30f * s;

    bool light = settings.Light;
    // 1:1 复刻网页版纯白字体 (#F8FAFC) 与半透明次级文字
    Color fg = light ? Color.FromArgb(15, 23, 42) : Color.FromArgb(248, 250, 252);
    Color secondary = light ? Color.FromArgb(100, 116, 139) : Color.FromArgb(175, 248, 250, 252);
    // 网页版 border-white/10 极淡分割线 (Alpha = 22)
    Color divider = Color.FromArgb(22, light ? Color.Black : Color.White);

    using (var p = new Pen(divider, 1f)) {
      g.DrawLine(p, 0, headerH, W, headerH);
      g.DrawLine(p, 0, headerH + weekH, W, headerH + weekH);
      g.DrawLine(p, 0, H - footerH, W, H - footerH);
    }

    // 1. 顶部栏：2026年 11月 + 11/16 周一 12:28 + < 今天 > +日程
    DrawCrispText(g, month.ToString("yyyy年 M月"), "Microsoft YaHei UI", 19.5f * s, FontStyle.Bold, fg, new RectangleF(16f * s, 0, 135f * s, headerH));
    string weekStr = new[] { "周日", "周一", "周二", "周三", "周四", "周五", "周六" }[(int)DateTime.Now.DayOfWeek];
    string clockText = DateTime.Now.ToString("MM/dd") + " " + weekStr + " " + DateTime.Now.ToString("HH:mm");
    DrawCrispText(g, clockText, "Consolas", 11.5f * s, FontStyle.Regular, secondary, new RectangleF(146f * s, 2f * s, Math.Max(0, previousButton.X - 150f * s), headerH));

    if (hoverPrev) Pill(g, previousButton, 6f * s, Color.FromArgb(30, light ? Color.Black : Color.White), Color.Transparent);
    using (var pen = new Pen(fg, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
      float cx = previousButton.X + previousButton.Width / 2f;
      float cy = previousButton.Y + previousButton.Height / 2f;
      g.DrawLines(pen, new[] { new PointF(cx + 2.2f * s, cy - 4.5f * s), new PointF(cx - 2.2f * s, cy), new PointF(cx + 2.2f * s, cy + 4.5f * s) });
    }

    Pill(g, todayButton, 7f * s, Color.FromArgb(hoverToday ? 45 : 25, light ? Color.Black : Color.White), Color.Transparent);
    DrawCrispText(g, "今天", "Microsoft YaHei UI", 11.5f * s, FontStyle.Bold, fg, todayButton, true);

    if (hoverNext) Pill(g, nextButton, 6f * s, Color.FromArgb(30, light ? Color.Black : Color.White), Color.Transparent);
    using (var pen = new Pen(fg, 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) {
      float cx = nextButton.X + nextButton.Width / 2f;
      float cy = nextButton.Y + nextButton.Height / 2f;
      g.DrawLines(pen, new[] { new PointF(cx - 2.2f * s, cy - 4.5f * s), new PointF(cx + 2.2f * s, cy), new PointF(cx - 2.2f * s, cy + 4.5f * s) });
    }

    Pill(g, addButton, 7f * s, hoverAdd ? Color.FromArgb(56, 189, 248) : Color.FromArgb(205, 14, 165, 233), Color.Transparent);
    DrawCrispText(g, "+ 日程", "Microsoft YaHei UI", 11.5f * s, FontStyle.Bold, Color.White, addButton, true);

    // 2. 星期栏
    var weeks = new[] { "一", "二", "三", "四", "五", "六", "日" };
    for (int i = 0; i < 7; i++) {
      Color wkColor = i == 5 ? (light ? Color.FromArgb(2, 132, 199) : Color.FromArgb(125, 211, 252))
                    : i == 6 ? (light ? Color.FromArgb(225, 29, 72) : Color.FromArgb(253, 164, 175)) : secondary;
      var wr = new RectangleF(cellRects[i].X, headerH, cellRects[i].Width, weekH);
      DrawCrispText(g, weeks[i], "Microsoft YaHei UI", 11f * s, FontStyle.Bold, wkColor, wr, true);
    }

    // 3. 42 个日期格子（复刻网页版的 bg-white/[0.03] 超轻薄无边框质感）
    for (int i = 0; i < 42; i++) {
      var d = First.AddDays(i);
      var r = cellRects[i];
      bool active = d.Month == month.Month;
      bool today = d.Date == DateTime.Today;
      bool sel = d.Date == selected.Date;

      var events = settings.Events
        .Where(it => EventRange.Occurs(it,d))
        .OrderBy(it => String.IsNullOrEmpty(it.Time) ? "00:00" : it.Time)
        .ToList();

      // 网页版 bg-white/[0.03] 对应 Alpha = 8，极其通透，不遮挡背后毛玻璃色彩
      Color cellFill = Color.FromArgb(i == hoverCell ? 26 : (active ? 8 : 3), light ? Color.Black : Color.White);
      Color cellBorder = Color.Transparent;
      float borderW = 1f;

      if (sel && !today) {
        cellFill = Color.FromArgb(28, 56, 189, 248);
        cellBorder = Color.FromArgb(110, 56, 189, 248);
      }
      if (today) {
        // 复刻网页版 ring-1 ring-sky-400 bg-sky-500/20
        cellFill = Color.FromArgb(50, 14, 165, 233);
        cellBorder = Color.FromArgb(230, 56, 189, 248);
        borderW = 1.2f * s;
      }

      Pill(g, r, 10f * s, cellFill, cellBorder, borderW);

      // 非本月日期 opacity-35 (Alpha = 90)
      Color numColor = today ? (light ? Color.FromArgb(3, 105, 161) : Color.FromArgb(125, 211, 252))
                     : active ? fg : Color.FromArgb(90, fg);
      DrawCrispText(g, d.Day.ToString(), "Segoe UI", 12f * s, today ? FontStyle.Bold : FontStyle.Regular, numColor,
        new RectangleF(r.X + 6f * s, r.Y + 4f * s, 30f * s, 16f * s));

      if (events.Count > 0) {
        var badgeRect = new RectangleF(r.Right - 18f * s, r.Y + 4f * s, 14f * s, 13f * s);
        Pill(g, badgeRect, 3.5f * s, Color.FromArgb(38, Color.White), Color.Transparent);
        DrawCrispText(g, events.Count.ToString(), "Segoe UI", 9f * s, FontStyle.Regular, secondary, badgeRect, true);
      }

      int maxShow = r.Height >= 56f * s ? Math.Min(2, events.Count) : Math.Min(1, events.Count);
      for (int j = 0; j < maxShow; j++) {
        var item = events[j];
        var baseColor = ItemColor(item);
        float chipH = 14f * s;
        var chip = new RectangleF(r.X + 4f * s, r.Y + 21f * s + j * (chipH + 2f * s), r.Width - 8f * s, chipH);
        // 复刻网页版 bg-emerald-500/30 border-emerald-400/50
        Pill(g, chip, 3.5f * s, Color.FromArgb(76, baseColor), Color.FromArgb(128, baseColor));

        string prefix = EventRange.Label(item) + " ";
        DrawCrispText(g, prefix + item.Title, "Microsoft YaHei UI", 9.5f * s, FontStyle.Regular, Color.FromArgb(240, 253, 244),
          new RectangleF(chip.X + 3.5f * s, chip.Y, chip.Width - 5f * s, chip.Height));
      }

      if (events.Count > maxShow) {
        DrawCrispText(g, "+" + (events.Count - maxShow) + " 项", "Microsoft YaHei UI", 8.5f * s, FontStyle.Regular, secondary,
          new RectangleF(r.X + 5f * s, r.Bottom - 11f * s, r.Width - 8f * s, 10f * s));
      }
    }

    // 4. 底部栏（完全对齐下方网页版：绿点 + 提示语 + 尺寸显示 + 设置按钮）
    float footY = H - footerH;
    using (var b = new SolidBrush(Color.FromArgb(52, 211, 153))) {
      g.FillEllipse(b, 14f * s, footY + (footerH - 7f * s) / 2f, 7f * s, 7f * s);
    }

    string statusLine = !String.IsNullOrEmpty(statusMessage)
      ? statusMessage
      : "本地日历 · 未连接 iCloud";
    DrawCrispText(g, statusLine, "Microsoft YaHei UI", 10f * s, FontStyle.Regular, secondary,
      new RectangleF(26f * s, footY, appearanceButton.X - 105f * s, footerH));

    DrawCrispText(g, ClientSize.Width + " × " + ClientSize.Height, "Consolas", 9.5f * s, FontStyle.Regular, Color.FromArgb(140, secondary),
      new RectangleF(appearanceButton.X - 80f * s, footY, 74f * s, footerH), false, true);

    Pill(g, appearanceButton, 5f * s, Color.FromArgb(hoverAppearance ? 42 : 20, light ? Color.Black : Color.White), Color.Transparent);
    DrawCrispText(g, "设置", "Microsoft YaHei UI", 10f * s, FontStyle.Regular, fg, appearanceButton, true);

    // 注意：此处彻底移除了之前导致四周出现突兀亮框的 DrawPath 外边框画笔！
  }
}