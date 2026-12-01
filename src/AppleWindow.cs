using System.Threading.Tasks;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Text;
using System.Security.Cryptography;
using System.Net;
using System.IO;

public partial class CalendarWindow {
 AppleDav Client(){return new AppleDav(settings.AppleUser,Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(settings.AppleSecret),null,DataProtectionScope.CurrentUser)));}
 void SetupApple(){if(syncing){MessageBox.Show(this,"请在本次同步完成后修改账户。","iCloud");return;}
  var area=Screen.FromControl(this).WorkingArea;
  float scale=Math.Min(DpiFactor,Math.Min((area.Width-24)/480f,(area.Height-24)/510f));
  Func<int,int,int,int,Rectangle> box=(x,y,w,h)=>new Rectangle((int)(x*scale),(int)(y*scale),(int)(w*scale),(int)(h*scale));
  Color panel=Color.FromArgb(30,47,60),field=Color.FromArgb(44,61,73),accent=Color.FromArgb(116,212,250);
  using(var f=new MovableDialog{Text="连接 iCloud 日历",AutoScaleMode=AutoScaleMode.None,FormBorderStyle=FormBorderStyle.None,ClientSize=box(0,0,480,510).Size,StartPosition=FormStartPosition.CenterParent,BackColor=panel,ForeColor=Color.White,Font=new Font("Microsoft YaHei UI",14*scale,GraphicsUnit.Pixel)}){
   using(var shape=WebSettingsForm.Round(f.ClientRectangle,22*scale))f.Region=new Region(shape);
   f.Paint+=(sender,e)=>{
    var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    using(var outline=WebSettingsForm.Round(new RectangleF(1,1,f.Width-3,f.Height-3),22*scale))using(var pen=new Pen(Color.FromArgb(83,103,115)))g.DrawPath(pen,outline);
    using(var heading=new Font(f.Font.FontFamily,20*scale,FontStyle.Bold,GraphicsUnit.Pixel))WebSettingsForm.DrawLabel(g,"连接 iCloud 日历",heading,f.ForeColor,box(20,16,300,36));
    WebSettingsForm.DrawLabel(g,"Apple 账户",f.Font,Color.LightGray,box(18,65,115,40));
    WebSettingsForm.DrawLabel(g,"App 专用密码",f.Font,Color.LightGray,box(18,116,115,40));
    WebSettingsForm.DrawLabel(g,"选择同步的日历",f.Font,Color.LightGray,box(18,221,164,30));
   };
   Func<string,Rectangle,Color,WebPill> pill=(label,bounds,tone)=>{var btn=new WebPill{Text=label,Bounds=bounds,BackColor=field,ForeColor=tone,Tone=tone,SurfaceColor=panel,Font=f.Font};f.Controls.Add(btn);return btn;};
   var close=pill("×",box(422,17,38,30),Color.LightGray);close.DialogResult=DialogResult.Cancel;f.CancelButton=close;
   var accountField=new RoundedField(scale){Bounds=box(144,65,312,40)};
   var secretField=new RoundedField(scale){Bounds=box(144,116,312,40)};
   var user=accountField.Input;user.Text=settings.AppleUser;user.AccessibleName="Apple 账户";
   var pass=secretField.Input;pass.UseSystemPasswordChar=true;pass.AccessibleName="App 专用密码";
   var cn=new CheckBox{Text="中国大陆账户（云上贵州）",Checked=settings.AppleChina,Bounds=box(26,170,260,32),FlatStyle=FlatStyle.Flat};
   var read=pill("读取日历",box(336,169,120,34),accent);
   var books=new CheckedListBox{CheckOnClick=true,IntegralHeight=false,BackColor=field,ForeColor=f.ForeColor,BorderStyle=BorderStyle.None,Bounds=box(25,259,430,167),AccessibleName="选择同步的日历",Font=f.Font};
   var save=pill("保存并同步",box(316,451,140,37),Color.FromArgb(133,229,194));save.Enabled=false;
   save.EnabledChanged+=(s,e)=>{save.ForeColor=save.Enabled?Color.FromArgb(133,229,194):Color.FromArgb(145,161,169);save.Invalidate();};save.ForeColor=Color.FromArgb(145,161,169);
   f.Controls.AddRange(new Control[]{accountField,secretField,cn,books});
   user.TextChanged+=(s,e)=>save.Enabled=false;pass.TextChanged+=(s,e)=>save.Enabled=false;cn.CheckedChanged+=(s,e)=>save.Enabled=false;
 read.Click+=(s,e)=>{try{if(settings.Books.Count>0&&!String.Equals(settings.AppleUser,user.Text.Trim(),StringComparison.OrdinalIgnoreCase))throw new Exception("请使用已连接的 Apple 账户");var client=pass.Text.Length==0?Client():new AppleDav(user.Text,pass.Text);books.Items.Clear();foreach(var book in client.Books(cn.Checked))books.Items.Add(book,settings.Books.Any(x=>x.Url==book.Url));save.Enabled=true;}catch(Exception ex){MessageBox.Show(f,ex.Message,"读取日历失败");}};
 save.Click+=(s,e)=>{var chosen=books.CheckedItems.Cast<CloudBook>().ToList();foreach(var old in settings.Books.Where(b=>!chosen.Any(n=>n.Url==b.Url))){if(settings.CloudRows.Where(r=>r.Book==old.Url).Any(r=>!settings.Events.Any(i=>i.Id==r.Id&&CloudIcs.Key(i)==r.Base))||settings.Events.Any(i=>i.Color==old.Url&&!settings.CloudRows.Any(r=>r.Id==i.Id))){MessageBox.Show("请先同步待提交的更改，再取消勾选。");return;}}
 if(pass.Text.Length>0)settings.AppleSecret=Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(pass.Text.Trim()),null,DataProtectionScope.CurrentUser));settings.AppleUser=user.Text.Trim();settings.AppleChina=cn.Checked;
 foreach(var old in settings.Books){if(!chosen.Any(n=>n.Url==old.Url)){settings.Events.RemoveAll(i=>i.Color==old.Url);settings.Occurrences.RemoveAll(i=>i.Color==old.Url);settings.CloudRows.RemoveAll(r=>r.Book==old.Url);}settings.Categories.RemoveAll(c=>c.Id==old.Url);}settings.Books=chosen;foreach(var b in chosen)settings.Categories.Add(new CalendarCategory{Id=b.Url,Name=b.Name+" · iCloud",Hex=b.Hex.Length==7?b.Hex:"#69bde1"});Save();f.DialogResult=DialogResult.OK;};if(f.ShowDialog(this)==DialogResult.OK)SyncApple(true);}}
 bool syncing;
 async void SyncApple(bool report){
  if(syncing){if(report)MessageBox.Show(this,"iCloud 正在同步，请稍候。","同步 iCloud");return;}
  if(settings.Books.Count==0)return;
  syncing=true;
  try{
   if(!report){await RunSync(null,null);return;}
   var area=Screen.FromControl(this).WorkingArea;
   float panelScale=Math.Min(DpiFactor,Math.Min((area.Width-20)/420f,(area.Height-20)/230f));
   string result;
   using(var dialog=new SyncPanel(settings.Books.Count,panelScale)){
    dialog.Shown+=async (sender,args)=>{
     await Task.Yield();
     await RunSync(dialog.Progress,dialog);
    };
    dialog.ShowDialog(this);
    result=dialog.ResultText;
   }
   if(result!=null)using(var summary=new SyncPanel(settings.Books.Count,panelScale,result,area.Height-20))summary.ShowDialog(this);
  }finally{syncing=false;}
 }
 async Task<T> SyncRequest<T>(bool manual,Func<T> request){
  var result=await Task.Run(request);
  while(!manual && !IsDisposed && (!Enabled || OwnedForms.Length>0))await Task.Delay(150);
  if(IsDisposed)throw new ObjectDisposedException("CalendarWindow");
  return result;
 }
 async Task RunSync(Action<int,string> progress,SyncPanel dialog){
 bool report=dialog!=null;
 try{var client=Client();var errors=new List<string>();int completed=0;int skipped=0,processed=0;foreach(var b in settings.Books.ToArray()){if(report)progress(processed,b.Name);try{var remote=await SyncRequest(report,()=>client.Read(b).ToDictionary(r=>r.Url));
 var series=new HashSet<string>(remote.Values.Where(r=>CloudIcs.IsSeries(r.Raw)).Select(r=>r.Url));
 foreach(var old in settings.CloudRows.Where(r=>r.Book==b.Url).ToArray()){var local=settings.Events.FirstOrDefault(i=>i.Id==old.Id);CloudEntry server;remote.TryGetValue(old.Url,out server);bool dirty=local==null||CloudIcs.Key(local)!=old.Base;
 if(dirty){if(!b.Writable||server==null||(server.Tag!=old.Tag && !(old.Tag==null && CloudIcs.Parse(server)!=null && CloudIcs.Key(CloudIcs.Parse(server))==old.Base))||local!=null&&local.Color!=old.Book)throw new IOException("待提交修改与云端或日历权限冲突："+b.Name+"。已保留两端数据。");if(local==null){await SyncRequest(report,()=>client.Request(old.Url,"DELETE",null,server.Tag,-1));settings.CloudRows.Remove(old);remote.Remove(old.Url);Save();continue;}var sentKey=CloudIcs.Key(local);var payload=CloudIcs.Write(local,server.Raw);await SyncRequest(report,()=>client.Request(old.Url,"PUT",payload,server.Tag,-1));old.Tag=null;old.Base=sentKey;Save();remote.Remove(old.Url);continue;}
 if(server==null){settings.Events.Remove(local);settings.CloudRows.Remove(old);continue;}server.Id=old.Id;var fresh=CloudIcs.Parse(server);settings.Events.Remove(local);settings.CloudRows.Remove(old);if(fresh!=null){settings.Events.Add(fresh);server.Base=CloudIcs.Key(fresh);settings.CloudRows.Add(server);}else skipped++;remote.Remove(old.Url);}
 foreach(var r in remote.Values){r.Id=Guid.NewGuid().ToString();var item=CloudIcs.Parse(r);if(item==null){if(!series.Contains(r.Url))skipped++;continue;}settings.Events.Add(item);r.Base=CloudIcs.Key(item);settings.CloudRows.Add(r);}
 foreach(var item in settings.Events.Where(i=>i.Color==b.Url&&!settings.CloudRows.Any(r=>r.Id==i.Id)).ToArray()){if(!b.Writable)throw new IOException("此日历只读："+b.Name);var url=b.Url.TrimEnd('/')+"/"+Uri.EscapeDataString(item.Id)+".ics";var raw=CloudIcs.Write(item,null);var sentKey=CloudIcs.Key(item);await SyncRequest(report,()=>client.Request(url,"PUT",raw,"*",-1));settings.CloudRows.Add(new CloudEntry{Url=url,Book=b.Url,Id=item.Id,Base=sentKey,Raw=raw});Save();}
 var instances=new List<Item>();
 if(series.Count>0){
  var from=month.AddMonths(-1);var until=month.AddMonths(13);
  instances=await SyncRequest(report,()=>client.Read(b,from,until).Where(r=>series.Contains(r.Url)).SelectMany(CloudIcs.Instances).ToList());
 }
 settings.Occurrences.RemoveAll(i=>i.Color==b.Url);settings.Occurrences.AddRange(instances);
 Save();completed++;}catch(Exception bookError){errors.Add(b.Name+" — "+bookError.Message);}processed++;if(report)progress(processed,null);}
 statusMessage="iCloud "+completed+"/"+settings.Books.Count+" 个日历 "+DateTime.Now.ToString("HH:mm")+(skipped>0?" · 跳过 "+skipped+" 项重复或不支持的日程":"");if(report)dialog.Finish(statusMessage+"\r\n"+CachedMonthSummary()+(errors.Count==0?"":"\r\n"+String.Join("\r\n",errors)));}catch(Exception ex){statusMessage="iCloud 同步失败";if(report)dialog.Finish(statusMessage+"\r\n"+ex.Message);}finally{UseWaitCursor=false;Invalidate();}}
 string CachedMonthSummary(){
  var today=DateTime.Today;
  var first=new DateTime(today.Year,today.Month,1);
  var rows=settings.Events.Where(i=>settings.CloudRows.Any(r=>r.Id==i.Id)).Concat(settings.Occurrences).ToList();
  var parts=new List<string>();
  for(int n=0;n<3;n++){
   var start=first.AddMonths(n);
   var next=start.AddMonths(1);
   int count=rows.Count(i=>EventRange.Start(i)<next && (EventRange.IsAllDay(i)?EventRange.End(i)>=start:EventRange.End(i)>start));
   parts.Add(start.ToString("yyyy-MM")+"  "+count+" 项");
  }
  return "本机已有的云端日程："+String.Join("，",parts);
 }
 void InitCloud(){ServicePointManager.SecurityProtocol|=(SecurityProtocolType)3072;menu.Items.Add("连接 iCloud / 选择日历…",null,(s,e)=>SetupApple());menu.Items.Add("立即同步 iCloud",null,(s,e)=>SyncApple(true));var clock=new Timer{Interval=180000};clock.Tick+=(s,e)=>{if(Enabled&&OwnedForms.Length==0)SyncApple(false);};clock.Start();Shown+=(s,e)=>BeginInvoke(new Action(()=>{if(!IsDisposed && Enabled)SyncApple(false);}));FormClosed+=(s,e)=>clock.Dispose();}
}









