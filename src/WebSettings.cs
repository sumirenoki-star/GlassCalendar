using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

public class WebPill : Button {
 public Color SurfaceColor=Color.FromArgb(30,47,60);
 protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(SurfaceColor);}
 public bool Selected;
 public Color Tone=Color.FromArgb(119,211,247);
 public WebPill(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint,true);FlatStyle=FlatStyle.Flat;Cursor=Cursors.Hand;}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(SurfaceColor);g.SmoothingMode=SmoothingMode.AntiAlias;var r=new RectangleF(1,1,Width-3,Height-3);bool hover=ClientRectangle.Contains(PointToClient(Cursor.Position));using(var path=WebSettingsForm.Round(r,Height*.36f)){using(var b=new SolidBrush(Selected?Color.FromArgb(46,104,131):hover?ControlPaint.Light(BackColor,.15f):BackColor))g.FillPath(b,path);using(var p=new Pen(Selected?Tone:Color.FromArgb(95,Tone),Math.Max(1,Height/30f)))g.DrawPath(p,path);}WebSettingsForm.DrawLabel(g,Text,Font,ForeColor,r);if(Focused && ShowFocusCues)using(var focusPath=WebSettingsForm.Round(new RectangleF(5,5,Width-11,Height-11),Height*.28f))using(var p=new Pen(Tone){DashStyle=DashStyle.Dot})g.DrawPath(p,focusPath);}
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);Invalidate();}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
}
public class WebSlider : Control {
 protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Color.FromArgb(30,47,60));}
 public string Caption,Suffix; public int Minimum,Maximum;int current;public event EventHandler ValueChanged;
 public int Value {get{return current;}set{int v=Math.Max(Minimum,Math.Min(Maximum,value));if(current==v)return;current=v;AccessibleDescription=v+Suffix;Invalidate();if(ValueChanged!=null)ValueChanged(this,EventArgs.Empty);}}
 public WebSlider(){SetStyle(ControlStyles.UserPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;}
 float Start {get{return Width*.30f;}} float End {get{return Width*.71f;}}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var p=WebSettingsForm.Round(new RectangleF(1,1,Width-3,Height-3),Height/2-2)){using(var b=new SolidBrush(Color.FromArgb(44,61,73)))g.FillPath(b,p);using(var pen=new Pen(Focused?Color.FromArgb(80,190,235):Color.FromArgb(65,83,96),1.2f))g.DrawPath(pen,p);}float cy=Height/2f,x=Start+(End-Start)*(Value-Minimum)/(float)(Maximum-Minimum);using(var p=new Pen(Color.FromArgb(141,153,161),Math.Max(3,Height*.09f)){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(p,Start,cy,End,cy);using(var p=new Pen(Color.FromArgb(94,206,245),Math.Max(2,Height*.06f)){StartCap=LineCap.Round,EndCap=LineCap.Round})g.DrawLine(p,Start,cy,x,cy);float radius=Height*.23f;using(var b=new SolidBrush(Color.FromArgb(49,188,235)))g.FillEllipse(b,x-radius,cy-radius,radius*2,radius*2);WebSettingsForm.DrawLabel(g,Caption,Font,Color.FromArgb(177,191,202),new RectangleF(8,0,Start-14,Height));WebSettingsForm.DrawLabel(g,Value+Suffix,Font,Color.FromArgb(115,211,251),new RectangleF(End+7,0,Width-End-12,Height));}
 void Change(int x){Value=Minimum+(int)Math.Round((x-Start)/(End-Start)*(Maximum-Minimum));}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){Focus();Capture=true;Change(e.X);}}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture&&e.Button==MouseButtons.Left)Change(e.X);}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Capture=false;}
 protected override bool IsInputKey(Keys key){return key==Keys.Left||key==Keys.Right||key==Keys.Home||key==Keys.End||base.IsInputKey(key);}
 protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);if(e.KeyCode==Keys.Left)Value--;if(e.KeyCode==Keys.Right)Value++;if(e.KeyCode==Keys.Home)Value=Minimum;if(e.KeyCode==Keys.End)Value=Maximum;}
 protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}
 protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
}
public class WebSettingsForm : Form {
 public float ScaleFactor;
 public static GraphicsPath Round(RectangleF r,float radius){var p=new GraphicsPath();float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
 public static void DrawLabel(Graphics g,string text,Font font,Color color,RectangleF rect){using(var b=new SolidBrush(color))using(var f=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(text,font,b,rect,f);}
 public WebSettingsForm(float scale){ScaleFactor=scale;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;DoubleBuffered=true;BackColor=Color.FromArgb(30,47,60);ClientSize=new Size((int)(600*scale),(int)(202*scale));Font=new Font("Microsoft YaHei UI",13*scale,FontStyle.Regular,GraphicsUnit.Pixel);using(var p=Round(new RectangleF(0,0,Width,Height),22*scale))Region=new Region(p);KeyPreview=true;KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape)Close();};}
 public Rectangle Box(int x,int y,int w,int h){return new Rectangle((int)(x*ScaleFactor),(int)(y*ScaleFactor),(int)(w*ScaleFactor),(int)(h*ScaleFactor));}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using(var p=Round(new RectangleF(1,1,Width-3,Height-3),22*ScaleFactor))using(var pen=new Pen(Color.FromArgb(83,103,115),1.3f*ScaleFactor))e.Graphics.DrawPath(pen,p);using(var path=Round(Box(18,18,328,40),19*ScaleFactor)){using(var b=new SolidBrush(Color.FromArgb(44,61,73)))e.Graphics.FillPath(b,path);using(var p=new Pen(Color.FromArgb(65,83,96),ScaleFactor))e.Graphics.DrawPath(p,path);}DrawLabel(e.Graphics,"窗口尺寸",Font,Color.FromArgb(177,191,202),Box(25,18,86,40));DrawLabel(e.Graphics,"拖动空白处移动 · 设置自动保存",Font,Color.FromArgb(133,155,169),Box(18,166,395,23));}
}
public partial class CalendarWindow {
 static void WriteStartupShortcut(string path,string executable){
  var shellType=Type.GetTypeFromProgID("WScript.Shell",true);
  dynamic shell=Activator.CreateInstance(shellType);
  try{
   dynamic link=shell.CreateShortcut(path);
   try{
    link.TargetPath=executable;
    link.WorkingDirectory=System.IO.Path.GetDirectoryName(executable);
    link.IconLocation=executable+",0";
    link.Save();
   }finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(link);}
  }finally{System.Runtime.InteropServices.Marshal.FinalReleaseComObject(shell);}
 }
 WebSettingsForm BuildWebSettings(float scale){
  var f=new WebSettingsForm(scale);var refresh=new Timer{Interval=65};refresh.Tick+=(s,e)=>{refresh.Stop();ApplyAppearance();};
  Action changed=()=>{refresh.Stop();refresh.Start();};
  Func<string,Rectangle,Color,Color,WebPill> button=(text,bounds,bg,tone)=>{var b=new WebPill{Text=text,Bounds=bounds,BackColor=bg,Tone=tone,ForeColor=tone,Font=f.Font,AccessibleName=text};f.Controls.Add(b);return b;};
  var sizes=new WebPill[3];for(int i=0;i<3;i++){int index=i;string key=new[]{"S","M","L"}[i];sizes[i]=button(new[]{"小 S","中 M","大 L"}[i],f.Box(118+i*72,23,66,30),Color.FromArgb(44,61,73),Color.FromArgb(207,218,225));sizes[i].SurfaceColor=Color.FromArgb(44,61,73);sizes[i].Selected=settings.WindowSize==key&&settings.WindowWidth==0;sizes[i].Click+=(s,e)=>{settings.WindowSize=key;settings.WindowWidth=settings.WindowHeight=0;for(int j=0;j<3;j++){sizes[j].Selected=j==index;sizes[j].Invalidate();}changed();};}
  Action<string,Rectangle,int,int,int,string,Action<int>> slider=(caption,bounds,min,max,val,suffix,set)=>{var c=new WebSlider{Caption=caption,Bounds=bounds,Minimum=min,Maximum=max,Value=val,Suffix=suffix,Font=f.Font,AccessibleName=caption};c.ValueChanged+=(s,e)=>{set(c.Value);changed();};f.Controls.Add(c);};
  slider("缩放",f.Box(358,18,224,40),75,135,settings.Zoom,"%",v=>{settings.Zoom=v;settings.WindowWidth=settings.WindowHeight=0;});
  slider("透明度",f.Box(18,70,276,40),5,85,(int)Math.Round(settings.Opacity*100),"%",v=>settings.Opacity=v/100.0);
  slider("毛玻璃",f.Box(306,70,276,40),0,36,settings.Blur,"px",v=>settings.Blur=v);
  var theme=button(settings.Light?"☀ 浅色玻璃":"☾ 深色玻璃",f.Box(18,122,132,34),Color.FromArgb(50,67,80),Color.FromArgb(234,241,247));theme.Click+=(s,e)=>{settings.Light=!settings.Light;theme.Text=settings.Light?"☀ 浅色玻璃":"☾ 深色玻璃";changed();};
  var import=button("↓ 导入 ICS 文件",f.Box(160,122,160,34),Color.FromArgb(28,73,86),Color.FromArgb(116,212,250));import.Click+=(s,e)=>ShowImportDialog();
  var locked=button(settings.Locked?"已锁定 · 解锁":"锁定挂件",f.Box(330,122,140,34),Color.FromArgb(78,69,43),Color.FromArgb(247,208,80));locked.Click+=(s,e)=>{settings.Locked=!settings.Locked;locked.Text=settings.Locked?"已锁定 · 解锁":"锁定挂件";Invalidate();};
  var startup=button("",f.Box(420,164,162,28),Color.FromArgb(44,61,73),Color.FromArgb(116,212,250));
  string startupFolder=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
  string shortcut=System.IO.Path.Combine(startupFolder,"GlassCalendar.lnk");
  Action updateStartup=()=>{
   startup.Selected=System.IO.File.Exists(shortcut);
   startup.Text=startup.Selected?"开机自启 · 已开启":"开机自启 · 已关闭";
   startup.AccessibleName=startup.Text;
   startup.Invalidate();
  };
  updateStartup();
  startup.Click+=(sender,args)=>{
   try{
    if(startup.Selected)System.IO.File.Delete(shortcut);
    else WriteStartupShortcut(shortcut,Application.ExecutablePath);
   }catch(Exception error){MessageBox.Show(f,error.GetBaseException().Message,"开机自启设置失败");}
   updateStartup();
  };
  var done=button("完成",f.Box(480,122,102,34),Color.FromArgb(29,76,65),Color.FromArgb(133,229,194));done.Click+=(s,e)=>f.Close();f.AcceptButton=done;
  f.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(f.Handle,0xA1,new IntPtr(2),IntPtr.Zero);}};
  f.FormClosed+=(s,e)=>{refresh.Stop();refresh.Dispose();ApplyAppearance();Save();appearance=null;};return f;
 }
}

