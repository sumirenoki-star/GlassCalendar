using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

public partial class CalendarWindow {
  static readonly System.Globalization.ChineseLunisolarCalendar lunarCalendar=new System.Globalization.ChineseLunisolarCalendar();
  static string LunarLabel(DateTime date){
    if(date<lunarCalendar.MinSupportedDateTime||date>lunarCalendar.MaxSupportedDateTime)return "";
    int day=lunarCalendar.GetDayOfMonth(date);
    if(day==1){
      int m=lunarCalendar.GetMonth(date), leap=lunarCalendar.GetLeapMonth(lunarCalendar.GetYear(date));
      return (m==leap?"闰":"")+"正二三四五六七八九十冬腊"[m-1-(leap>0&&m>=leap?1:0)]+"月";
    }
    if(day==10)return "初十";if(day==20)return "二十";if(day==30)return "三十";
    return (day<10?"初":day<20?"十":"廿")+"一二三四五六七八九"[day%10-1];
  }

  sealed class BarEvent { public Item Item; public DateTime Start,End; }
  System.Collections.Generic.List<BarEvent> ordered;
  DateTime cachedMonth;
  void DrawWeekBars(Graphics g,float s,bool light,Color secondary){
    if(ordered==null || cachedMonth!=month){
    cachedMonth=month;
    ordered=settings.Events.Concat(settings.Occurrences)
      .Select(item=>new BarEvent {Item=item,Start=EventRange.Start(item),End=EventRange.End(item)})
      .Where(ev=>ev.Start!=DateTime.MinValue && ev.End>=First && ev.Start<First.AddDays(42))
      .OrderBy(ev=>ev.Start).ThenByDescending(ev=>ev.End).ThenBy(ev=>ev.Item.Title).ToList();
    }
    for(int week=0;week<6;week++){
      int firstCell=week*7;
      var start=First.AddDays(firstCell);
      var bounds=cellRects[firstCell];
      float top=bounds.Top+21*s, pitch=15*s;
      int capacity=Math.Max(0,(int)((bounds.Bottom-top)/pitch));
      var nextLane=new int[7];
      var totals=new int[7];
      foreach(var ev in ordered){
        if(ev.Start.Date>=start.AddDays(7))break;
        var last=ev.End.Date;
        if(!EventRange.IsAllDay(ev.Item)&&ev.End.TimeOfDay==TimeSpan.Zero)last=last.AddDays(-1);
        int left=Math.Max(0,(ev.Start.Date-start).Days),right=Math.Min(6,(last-start).Days);
        if(right<left)continue;
        int lane=0;
        for(int d=left;d<=right;d++)lane=Math.Max(lane,nextLane[d]);
        for(int d=left;d<=right;d++){
          nextLane[d]=lane+1;
          totals[d]++;
        }
        if(lane>=capacity)continue;
        var first=cellRects[firstCell+left];var end=cellRects[firstCell+right];
        var bar=new RectangleF(first.Left+2*s,top+lane*pitch,end.Right-first.Left-4*s,13*s);
        var tint=ItemColor(ev.Item);
        Pill(g,bar,4*s,Color.FromArgb(light?74:125,tint),Color.Transparent);
        DrawCrispText(g,ev.Item.Title,"Microsoft YaHei UI",9*s,FontStyle.Regular,light?Color.FromArgb(31,42,49):Color.White,
          new RectangleF(bar.X+3*s,bar.Y,Math.Max(1,bar.Width-6*s),bar.Height));
      }
      for(int d=0;d<7;d++)if(totals[d]>0){
        var cell=cellRects[firstCell+d];
        var badge=new RectangleF(cell.Right-17*s,cell.Top+2*s,16*s,14*s);
        Pill(g,badge,4*s,Color.FromArgb(38,Color.White),Color.Transparent);
        DrawCrispText(g,totals[d].ToString(),"Segoe UI",8*s,FontStyle.Regular,secondary,badge,true);
      }
    }
  }
  RectangleF previousButton, todayButton, nextButton, addButton;
  RectangleF syncButton, appearanceButton, resizeGripRect;
  RectangleF[] cellRects = new RectangleF[42];

  int hoverCell = -1;
  bool hoverPrev, hoverToday, hoverNext, hoverAdd, hoverAppearance, hoverSync;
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
    syncButton = new RectangleF(14f * s, fBtnY, 86f * s, fBtnH);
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

      // 网页版 bg-white/[0.03] 对应 Alpha = 8，极其通透，不遮挡背后毛玻璃色彩
      Color cellFill = Color.FromArgb(i == hoverCell ? 26 : (active ? 8 : 3), light ? Color.Black : Color.White);
      Color cellBorder = Color.Transparent;
      float borderW = 1f;

      if (sel && !today) {
        cellFill = Color.FromArgb(28, 56, 189, 248);
        cellBorder = Color.FromArgb(110, 56, 189, 248);
      }
      Pill(g, r, 10f * s, cellFill, cellBorder, borderW);
      var number = new RectangleF(r.X+3*s,r.Y+s,19*s,19*s);
      if(today)using(var brush=new SolidBrush(Color.FromArgb(229,74,76)))g.FillEllipse(brush,number);
      var ink=active?(i%7>=5?secondary:fg):Color.FromArgb(95,fg);
      DrawCrispText(g,d.Day.ToString(),"Segoe UI",11*s,FontStyle.Bold,today?Color.White:ink,number,true);
      var lunar= LunarLabel(d);
      if(r.Width>46*s)DrawCrispText(g,lunar,"Microsoft YaHei UI",8*s,FontStyle.Regular,secondary,new RectangleF(number.Right,r.Y+s,r.Right-number.Right,19*s));
    }
    DrawWeekBars(g,s,light,secondary);
    // 4. 底部栏（完全对齐下方网页版：绿点 + 提示语 + 尺寸显示 + 设置按钮）
    float footY = H - footerH;
    Pill(g, syncButton, 5f * s, Color.FromArgb(hoverSync ? 42 : 20, light ? Color.Black : Color.White), Color.Transparent);
    DrawCrispText(g, "同步 iCloud", "Microsoft YaHei UI", 10f * s, FontStyle.Regular, fg, syncButton, true);

    DrawCrispText(g, ClientSize.Width + " × " + ClientSize.Height, "Consolas", 9.5f * s, FontStyle.Regular, Color.FromArgb(140, secondary),
      new RectangleF(appearanceButton.X - 80f * s, footY, 74f * s, footerH), false, true);

    Pill(g, appearanceButton, 5f * s, Color.FromArgb(hoverAppearance ? 42 : 20, light ? Color.Black : Color.White), Color.Transparent);
    DrawCrispText(g, "设置", "Microsoft YaHei UI", 10f * s, FontStyle.Regular, fg, appearanceButton, true);

    // 注意：此处彻底移除了之前导致四周出现突兀亮框的 DrawPath 外边框画笔！
  }
}



