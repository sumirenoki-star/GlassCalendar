using System;using System.Globalization;using System.Drawing;using System.Windows.Forms;
public static class EventRange {
 public static bool IsAllDay(Item item){return item.AllDay??String.IsNullOrWhiteSpace(item.Time);}
 public static DateTime Start(Item item){DateTime d,t;if(!DateTime.TryParseExact(item.Date,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d))return DateTime.MinValue;if(!IsAllDay(item)&&DateTime.TryParseExact(item.Time,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out t))d=d.Add(t.TimeOfDay);return d;}
 public static DateTime End(Item item){DateTime d,t;if(String.IsNullOrEmpty(item.EndDate))return IsAllDay(item)?Start(item).Date:Start(item).AddHours(1);if(!DateTime.TryParseExact(item.EndDate,"yyyy-MM-dd",CultureInfo.InvariantCulture,DateTimeStyles.None,out d))return Start(item);if(!IsAllDay(item)&&DateTime.TryParseExact(item.EndTime,"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out t))d=d.Add(t.TimeOfDay);return d;}
 public static bool Occurs(Item item,DateTime date){var start=Start(item);if(start==DateTime.MinValue)return false;var end=End(item);if(IsAllDay(item))return date.Date>=start.Date&&date.Date<=end.Date;return start<date.Date.AddDays(1)&&end>date.Date;}
 public static string Label(Item item){if(IsAllDay(item))return "全天";var start=Start(item);var end=End(item);return start.ToString("HH:mm")+"–"+(end.Date>start.Date?(end.Date==start.Date.AddDays(1)?"次日 ":end.ToString("MM/dd ")):"")+end.ToString("HH:mm");}
}
public partial class DayManagerForm {
 public RoundedField EndTimeField;public DateSelector StartDate,EndDate;public WebPill AllDayButton;bool allDay;
 public void SetAllDay(bool value){allDay=value;AllDayButton.Text=value?"● 全天  开":"○ 全天  关";AllDayButton.Selected=value;AllDayButton.Invalidate();TimeField.Enabled=!value;EndTimeField.Enabled=!value;}
 void InitializeRange(){
  AllDayButton=Button("○ 全天  关",Box(390,320,158,30),Color.FromArgb(43,62,76),Color.FromArgb(116,212,250));AllDayButton.Click+=(s,e)=>SetAllDay(!allDay);
  StartDate=new DateSelector{Bounds=Box(98,355,270,40),Font=Font,AccessibleName="开始日期"};
  EndDate=new DateSelector{Bounds=Box(98,402,270,40),Font=Font,AccessibleName="结束日期"};Controls.Add(StartDate);Controls.Add(EndDate);
  EndTimeField=new RoundedField(scale){Bounds=Box(390,402,158,40)};EndTimeField.Input.AccessibleName="结束时间";Controls.Add(EndTimeField);
  foreach(var field in new[]{TimeField,EndTimeField}){
   var target=field;
   var select=Button("◷",new Rectangle(target.Right-(int)(34*scale),target.Top+(int)(4*scale),(int)(29*scale),(int)(30*scale)),Color.FromArgb(44,61,73),Color.FromArgb(116,212,250));
   select.AccessibleName=target.Input.AccessibleName+"选择";
   select.Click+=(s,e)=>{if(!allDay)PickerSurface.ShowTime(target,target.Input.Text,text=>target.Input.Text=text);};Controls.Remove(select);target.Controls.Add(select);select.Location=new Point(target.Width-(int)(34*scale),(int)(4*scale));select.SurfaceColor=target.Input.BackColor;target.Input.Width-=(int)(27*scale);select.BringToFront();
  }
 }
 void ResetRange(){StartDate.Value=DateTime.ParseExact(date,"yyyy-MM-dd",CultureInfo.InvariantCulture);EndDate.Value=StartDate.Value;TimeField.Input.Text="09:30";EndTimeField.Input.Text="10:30";SetAllDay(false);}
 void LoadRange(Item item){var start=EventRange.Start(item);var end=EventRange.End(item);StartDate.Value=start;EndDate.Value=end;TimeField.Input.Text=EventRange.IsAllDay(item)?"09:30":start.ToString("HH:mm");EndTimeField.Input.Text=EventRange.IsAllDay(item)?"10:30":end.ToString("HH:mm");SetAllDay(EventRange.IsAllDay(item));}
 public bool Commit(){
  if(editing!=null && occurrences.Contains(editing)){validation="请在 iCloud 中修改周期日程";Invalidate();return false;}
  if(editing!=null && editing.Color!=color && editing.Color.StartsWith("https://")){validation="云端日程暂不支持跨日历移动";Invalidate();return false;}
  string title=TitleField.Input.Text.Trim();if(title.Length==0){validation="请填写日程标题";Invalidate();return false;}
  DateTime start=StartDate.Value.Date,end=EndDate.Value.Date,st,et;
  if(!allDay){if(!DateTime.TryParseExact(TimeField.Input.Text.Trim(),"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out st)||!DateTime.TryParseExact(EndTimeField.Input.Text.Trim(),"HH:mm",CultureInfo.InvariantCulture,DateTimeStyles.None,out et)){validation="时间格式请填写 HH:mm";Invalidate();return false;}start=start.Add(st.TimeOfDay);end=end.Add(et.TimeOfDay);}
  if(allDay?end<start:end<=start){validation=allDay?"结束日期不能早于开始日期":"结束时间必须晚于开始时间";Invalidate();return false;}
  if(editing==null){editing=new Item{Id=Guid.NewGuid().ToString()};events.Add(editing);}editing.Title=title;editing.Date=start.ToString("yyyy-MM-dd");editing.Time=allDay?"":start.ToString("HH:mm");editing.EndDate=end.ToString("yyyy-MM-dd");editing.EndTime=allDay?"":end.ToString("HH:mm");editing.AllDay=allDay;editing.Color=color;persist();RefreshAgenda();ResetEditor();return true;
 }
}



