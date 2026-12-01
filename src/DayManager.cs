using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

public class RoundedField : Panel {
 public readonly TextBox Input=new TextBox();
 public RoundedField(float scale){DoubleBuffered=true;BackColor=Color.FromArgb(30,47,60);Input.BorderStyle=BorderStyle.None;Input.BackColor=Color.FromArgb(44,61,73);Input.ForeColor=Color.FromArgb(235,244,250);Input.Font=new Font("Microsoft YaHei UI",13*scale,FontStyle.Regular,GraphicsUnit.Pixel);Controls.Add(Input);Resize+=(s,e)=>{Input.Left=(int)(12*scale);Input.Top=(Height-Input.PreferredHeight)/2;Input.Width=Width-(int)(24*scale);};Input.GotFocus+=(s,e)=>Invalidate();Input.LostFocus+=(s,e)=>Invalidate();}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;using(var path=WebSettingsForm.Round(new RectangleF(1,1,Width-3,Height-3),Height*.3f)){using(var b=new SolidBrush(Input.Focused?Color.FromArgb(45,65,78):Input.BackColor))g.FillPath(b,path);using(var p=new Pen(Input.Focused?Color.FromArgb(80,193,235):Color.FromArgb(65,83,96),1))g.DrawPath(p,path);}}
}
public class AgendaList : ListBox {
 public Func<string,Color> ColorResolver=EventColor;
 public float ScaleFactor;
 public AgendaList(float scale){ScaleFactor=scale;DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=(int)(43*scale);BorderStyle=BorderStyle.None;BackColor=Color.FromArgb(30,47,60);ForeColor=Color.White;IntegralHeight=false;Font=new Font("Microsoft YaHei UI",13*scale,FontStyle.Regular,GraphicsUnit.Pixel);}
 public static Color EventColor(string key){switch(key){case "sky":return Color.FromArgb(94,205,245);case "purple":return Color.FromArgb(189,153,243);case "rose":return Color.FromArgb(246,132,158);case "amber":return Color.FromArgb(246,203,104);default:return Color.FromArgb(110,218,183);}}
 protected override void OnDrawItem(DrawItemEventArgs e){if(e.Index<0)return;var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var b=new SolidBrush(BackColor))g.FillRectangle(b,e.Bounds);var item=(Item)Items[e.Index];var r=new RectangleF(e.Bounds.X+1,e.Bounds.Y+2,e.Bounds.Width-3,e.Bounds.Height-5);bool selected=(e.State&DrawItemState.Selected)!=0;using(var path=WebSettingsForm.Round(r,10*ScaleFactor)){using(var b=new SolidBrush(selected?Color.FromArgb(41,83,101):Color.FromArgb(40,58,71)))g.FillPath(b,path);using(var pen=new Pen(selected?Color.FromArgb(77,172,211):Color.FromArgb(60,79,93)))g.DrawPath(pen,path);}using(var b=new SolidBrush(ColorResolver(item.Color)))g.FillEllipse(b,r.X+12*ScaleFactor,r.Y+r.Height/2-3*ScaleFactor,6*ScaleFactor,6*ScaleFactor);WebSettingsForm.DrawLabel(g,EventRange.Label(item),Font,Color.FromArgb(158,207,225),new RectangleF(r.X+24*ScaleFactor,r.Y,125*ScaleFactor,r.Height));using(var b=new SolidBrush(ForeColor))using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(item.Title,Font,b,new RectangleF(r.X+160*ScaleFactor,r.Y,r.Width-175*ScaleFactor,r.Height),fmt);}
}
public partial class DayManagerForm : MovableDialog {
 readonly List<Item> occurrences;readonly string defaultColor;readonly float scale;readonly List<Item> events;readonly string date;readonly Action persist;Item editing;string color="emerald";string validation="";
 public AgendaList Agenda;public RoundedField TitleField,TimeField;public WebPill SaveButton,NewButton,DeleteButton;
 readonly List<CalendarCategory> categories;FlowLayoutPanel categoryFlow;
 readonly List<WebPill> colorButtons=new List<WebPill>();
 public Func<bool> ConfirmDelete;
 Rectangle Box(int x,int y,int w,int h){return new Rectangle((int)(x*scale),(int)(y*scale),(int)(w*scale),(int)(h*scale));}
 WebPill Button(string text,Rectangle bounds,Color back,Color tone){var b=new WebPill{Text=text,Bounds=bounds,BackColor=back,Tone=tone,ForeColor=tone,Font=Font,AccessibleName=text};Controls.Add(b);return b;}
 public DayManagerForm(DateTime day,List<Item> items,Action saved,float dpi,List<CalendarCategory> catalog=null,string defaultCategory="emerald",List<Item> recurring=null){
  occurrences=recurring??new List<Item>();defaultColor=defaultCategory;categories=catalog??CategoryCatalog.Defaults();
  scale=dpi;events=items;persist=saved;date=day.ToString("yyyy-MM-dd");Text=date+" 日程管理";AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;DoubleBuffered=true;BackColor=Color.FromArgb(30,47,60);ForeColor=Color.FromArgb(236,243,248);Font=new Font("Microsoft YaHei UI",13*scale,FontStyle.Regular,GraphicsUnit.Pixel);ClientSize=new Size((int)(570*scale),(int)(628*scale));using(var p=WebSettingsForm.Round(new RectangleF(0,0,Width,Height),22*scale))Region=new Region(p);
  var close=Button("×",Box(512,18,36,30),BackColor,Color.FromArgb(180,199,210));close.Click+=(s,e)=>Close();
  NewButton=Button("＋ 新建",Box(322,65,99,30),Color.FromArgb(28,73,86),Color.FromArgb(116,212,250));NewButton.Click+=(s,e)=>ResetEditor();
  DeleteButton=Button("删除选中",Box(431,65,117,30),Color.FromArgb(81,49,63),Color.FromArgb(246,165,186));
  Agenda=new AgendaList(scale){ColorResolver=key=>CategoryCatalog.Resolve(categories,key),Bounds=Box(22,107,526,130),AccessibleName="当天日程列表"};Controls.Add(Agenda);
  TitleField=new RoundedField(scale){Bounds=Box(22,276,526,40)};TitleField.Input.AccessibleName="日程标题";Controls.Add(TitleField);
  TimeField=new RoundedField(scale){Bounds=Box(390,355,158,40)};TimeField.Input.AccessibleName="开始时间";Controls.Add(TimeField);
  InitializeRange();
  categoryFlow=new FlowLayoutPanel{Bounds=Box(22,485,526,82),AutoScroll=true,BackColor=BackColor};Controls.Add(categoryFlow);
  var manage=Button("管理分类",Box(438,457,110,25),Color.FromArgb(28,73,86),Color.FromArgb(116,212,250));
  manage.Click+=(sender,args)=>{using(var editor=new CategoryEditor(categories,()=>{persist();Agenda.Invalidate();},scale)){editor.ShowDialog(this);}RebuildCategories();};
  RebuildCategories();
  SaveButton=Button("保存新日程",Box(292,578,142,32),Color.FromArgb(28,73,86),Color.FromArgb(116,212,250));SaveButton.Click+=(s,e)=>Commit();
  var done=Button("完成",Box(444,578,104,32),Color.FromArgb(29,76,65),Color.FromArgb(133,229,194));done.Click+=(s,e)=>Close();AcceptButton=SaveButton;CancelButton=done;done.DialogResult=DialogResult.Cancel;
  Agenda.SelectedIndexChanged+=(s,e)=>{var item=Agenda.SelectedItem as Item;if(item==null)return;editing=item;TitleField.Input.Text=item.Title;LoadRange(item);SetColor(item.Color);SaveButton.Text="保存修改";validation="";Invalidate();};
  ConfirmDelete=()=>MessageBox.Show(this,"删除选中的日程？","确认删除",MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes;
  DeleteButton.Click+=(s,e)=>{var item=Agenda.SelectedItem as Item;if(item==null){validation="请先选择一条日程";Invalidate();return;}if(occurrences.Contains(item)){validation="请在 iCloud 中修改周期日程";Invalidate();return;}if(!ConfirmDelete())return;events.Remove(item);persist();RefreshAgenda();ResetEditor();};
  RefreshAgenda();ResetEditor();
 }
 void RebuildCategories(){foreach(var b in colorButtons)b.Dispose();colorButtons.Clear();categoryFlow.Controls.Clear();foreach(var c in categories){string key=c.Id;var b=new WebPill{Text=c.Name,AccessibleName=c.Name,Tag=key,Size=new Size((int)(98*scale),(int)(31*scale)),Margin=new Padding(0,0,(int)(7*scale),(int)(6*scale)),BackColor=Color.FromArgb(43,62,76),Tone=CategoryCatalog.Resolve(categories,key),ForeColor=CategoryCatalog.Resolve(categories,key),Font=Font};b.Click+=(s,e)=>SetColor(key);colorButtons.Add(b);categoryFlow.Controls.Add(b);}SetColor(color);}
 void SetColor(string key){color=categories.Any(c=>c.Id==key)?key:categories[0].Id;foreach(var b in colorButtons){b.Selected=(string)b.Tag==color;b.Invalidate();}}
 void RefreshAgenda(){Agenda.BeginUpdate();Agenda.Items.Clear();foreach(var ev in events.Concat(occurrences).Where(ev=>EventRange.Occurs(ev,DateTime.ParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture))).OrderBy(ev=>ev.Time))Agenda.Items.Add(ev);Agenda.EndUpdate();Invalidate();}
 void ResetEditor(){Agenda.ClearSelected();editing=null;TitleField.Input.Clear();ResetRange();SaveButton.Text="保存新日程";validation="";SetColor(defaultColor);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;using(var path=WebSettingsForm.Round(new RectangleF(1,1,Width-3,Height-3),22*scale))using(var pen=new Pen(Color.FromArgb(83,103,115),1.2f*scale))g.DrawPath(pen,path);using(var heading=new Font(Font.FontFamily,18*scale,FontStyle.Bold,GraphicsUnit.Pixel))WebSettingsForm.DrawLabel(g,date+"  日程管理",heading,ForeColor,Box(20,18,295,32));WebSettingsForm.DrawLabel(g,"当天日程  ·  "+Agenda.Items.Count+" 项",Font,Color.FromArgb(154,177,191),Box(22,66,185,28));WebSettingsForm.DrawLabel(g,editing==null?"新建日程标题":"编辑日程标题",Font,Color.FromArgb(165,189,203),Box(22,246,120,25));WebSettingsForm.DrawLabel(g,"开始",Font,Color.FromArgb(165,189,203),Box(22,360,65,30));WebSettingsForm.DrawLabel(g,"结束",Font,Color.FromArgb(165,189,203),Box(22,407,65,30));WebSettingsForm.DrawLabel(g,"日历分类",Font,Color.FromArgb(165,189,203),Box(22,458,80,24));WebSettingsForm.DrawLabel(g,validation.Length>0?validation:"拖动标题移动 · 点击日程编辑",Font,validation.Length>0?Color.FromArgb(246,165,186):Color.FromArgb(137,163,180),Box(22,579,261,30));}
}
public partial class CalendarWindow {
 void OpenDayManager(DateTime targetDate){selected=targetDate;var area=Screen.FromControl(this).WorkingArea;float scale=Math.Min(DpiFactor,Math.Min((area.Width-24)/570f,(area.Height-24)/628f));using(var f=new DayManagerForm(targetDate,settings.Events,()=>{Save();Invalidate();},scale,settings.Categories,settings.Books.Where(b=>b.Writable).Select(b=>b.Url).FirstOrDefault()??"emerald",settings.Occurrences)){f.Left=Math.Max(area.Left+8,Math.Min(Left+(Width-f.Width)/2,area.Right-f.Width-8));f.Top=Math.Max(area.Top+8,Math.Min(Top+(Height-f.Height)/2,area.Bottom-f.Height-8));f.ShowDialog(this);}}
}


