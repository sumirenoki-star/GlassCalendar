using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Runtime.InteropServices;using System.Windows.Forms;
public class CalendarCategory {public string Id,Name,Hex; public override string ToString(){return Name;}}
public static class CategoryCatalog {
 public static List<CalendarCategory> Defaults(){return new List<CalendarCategory>{new CalendarCategory{Id="emerald",Name="个人",Hex="#6EDAB7"},new CalendarCategory{Id="sky",Name="工作",Hex="#5ECDF5"},new CalendarCategory{Id="amber",Name="提醒",Hex="#F6CB68"},new CalendarCategory{Id="rose",Name="重要",Hex="#F6849E"},new CalendarCategory{Id="purple",Name="会议",Hex="#BD99F3"}};}
 public static Color Resolve(List<CalendarCategory> categories,string id){var c=categories.FirstOrDefault(x=>x.Id==id);try{return c==null?AgendaList.EventColor(id):ColorTranslator.FromHtml(c.Hex);}catch{return AgendaList.EventColor(id);}}
}
public class MovableDialog : Form {
 [DllImport("user32.dll")]static extern bool ReleaseCapture();
 [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);}}
}
public class CategoryEditor : MovableDialog {
 public ListBox List;public RoundedField NameInput;public WebPill SaveButton,AddButton,ColorButton;
 readonly List<CalendarCategory> categories;readonly Action saved;CalendarCategory editing;Color chosen;readonly float scale;
 Rectangle Box(int x,int y,int w,int h){return new Rectangle((int)(x*scale),(int)(y*scale),(int)(w*scale),(int)(h*scale));}
 WebPill Button(string text,Rectangle bounds,Color tone){var b=new WebPill{Text=text,Bounds=bounds,Font=Font,Tone=tone,ForeColor=tone,BackColor=Color.FromArgb(43,62,76)};Controls.Add(b);return b;}
 public CategoryEditor(List<CalendarCategory> data,Action persist,float dpi){scale=dpi;categories=data;saved=persist;Text="自定义日历分类";FormBorderStyle=FormBorderStyle.None;AutoScaleMode=AutoScaleMode.None;StartPosition=FormStartPosition.CenterParent;BackColor=Color.FromArgb(30,47,60);ForeColor=Color.White;Font=new Font("Microsoft YaHei UI",13*scale,FontStyle.Regular,GraphicsUnit.Pixel);ClientSize=new Size((int)(440*scale),(int)(420*scale));DoubleBuffered=true;using(var p=WebSettingsForm.Round(new RectangleF(0,0,Width,Height),22*scale))Region=new Region(p);
  List=new ListBox{Bounds=Box(22,62,396,172),DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=(int)(33*scale),BorderStyle=BorderStyle.None,BackColor=BackColor,ForeColor=ForeColor,Font=Font,IntegralHeight=false,AccessibleName="日历分类"};Controls.Add(List);
  List.DrawItem+=(s,e)=>{if(e.Index<0)return;var c=(CalendarCategory)List.Items[e.Index];using(var b=new SolidBrush(List.BackColor))e.Graphics.FillRectangle(b,e.Bounds);using(var path=WebSettingsForm.Round(new RectangleF(e.Bounds.X+1,e.Bounds.Y+1,e.Bounds.Width-3,e.Bounds.Height-3),8*scale))using(var b=new SolidBrush((e.State&DrawItemState.Selected)!=0?Color.FromArgb(42,84,101):Color.FromArgb(40,58,71)))e.Graphics.FillPath(b,path);using(var b=new SolidBrush(CategoryCatalog.Resolve(categories,c.Id)))e.Graphics.FillEllipse(b,12*scale,e.Bounds.Y+10*scale,12*scale,12*scale);WebSettingsForm.DrawLabel(e.Graphics,c.Name,Font,ForeColor,new RectangleF(32*scale,e.Bounds.Y,e.Bounds.Width-48*scale,e.Bounds.Height));};
  NameInput=new RoundedField(scale){Bounds=Box(22,268,270,40)};NameInput.Input.AccessibleName="分类名称";NameInput.Input.MaxLength=30;Controls.Add(NameInput);
  ColorButton=Button("选择颜色",Box(304,268,114,40),Color.FromArgb(110,218,183));ColorButton.Click+=(s,e)=>{using(var dialog=new ColorDialog{Color=chosen,FullOpen=true})if(dialog.ShowDialog(this)==DialogResult.OK)SetChosenColor(dialog.Color);};
  AddButton=Button("＋ 新分类",Box(22,327,114,34),Color.FromArgb(116,212,250));AddButton.Click+=(s,e)=>{List.ClearSelected();editing=null;NameInput.Input.Clear();SetChosenColor(Color.FromArgb(110,218,183));NameInput.Input.Focus();};
  SaveButton=Button("保存分类",Box(146,327,140,34),Color.FromArgb(116,212,250));SaveButton.Click+=(s,e)=>{string error;if(!Commit(out error))MessageBox.Show(this,error,"分类名称");};
  var done=Button("完成",Box(298,327,120,34),Color.FromArgb(133,229,194));done.Click+=(s,e)=>Close();CancelButton=done;done.DialogResult=DialogResult.Cancel;AcceptButton=SaveButton;
  List.SelectedIndexChanged+=(s,e)=>{editing=List.SelectedItem as CalendarCategory;if(editing==null)return;NameInput.Input.Text=editing.Name;SetChosenColor(CategoryCatalog.Resolve(categories,editing.Id));};
  Reload();if(List.Items.Count>0)List.SelectedIndex=0;else SetChosenColor(Color.FromArgb(110,218,183));
 }
 public void SetChosenColor(Color c){chosen=Color.FromArgb(c.R,c.G,c.B);ColorButton.BackColor=chosen;ColorButton.ForeColor=chosen.GetBrightness()>.58?Color.FromArgb(25,38,50):Color.White;ColorButton.Invalidate();}
 void Reload(){List.Items.Clear();foreach(var c in categories)List.Items.Add(c);}
 public bool Commit(out string error){string name=NameInput.Input.Text.Trim();error="";if(name.Length==0){error="请填写分类名称";return false;}if(categories.Any(c=>c!=editing&&String.Equals(c.Name,name,StringComparison.OrdinalIgnoreCase))){error="已有同名分类，请换一个名称";return false;}if(editing==null){editing=new CalendarCategory{Id=Guid.NewGuid().ToString("N")};categories.Add(editing);}editing.Name=name;editing.Hex=ColorTranslator.ToHtml(chosen);var selected=editing;saved();Reload();List.SelectedItem=selected;return true;}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);e.Graphics.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;using(var path=WebSettingsForm.Round(new RectangleF(1,1,Width-3,Height-3),22*scale))using(var pen=new Pen(Color.FromArgb(83,103,115)))e.Graphics.DrawPath(pen,path);WebSettingsForm.DrawLabel(e.Graphics,"自定义日历分类",Font,ForeColor,Box(22,18,396,30));WebSettingsForm.DrawLabel(e.Graphics,"名称",Font,Color.LightGray,Box(22,239,50,25));WebSettingsForm.DrawLabel(e.Graphics,"修改颜色会应用到该分类的所有日程",Font,Color.FromArgb(154,177,191),Box(22,374,396,25));}
}
