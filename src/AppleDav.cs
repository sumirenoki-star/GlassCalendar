using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Xml.Linq;

public class CloudBook {
 public string Url,Name,Hex;
 public bool Writable;
 public override string ToString(){return Name+(Writable?"":"（只读）");}
}
public class CloudEntry { public string Url,Tag,Base,Raw,Book,Id; }
public class AppleDav {
 readonly string auth;
 static readonly XNamespace D="DAV:", C="urn:ietf:params:xml:ns:caldav";
 public AppleDav(string user,string password){auth="Basic "+Convert.ToBase64String(Encoding.UTF8.GetBytes(user.Trim()+":"+password.Trim()));}
 static Uri Safe(string url){var u=new Uri(url);if(u.Scheme!="https"||!u.IsDefaultPort||u.UserInfo!=""||!Regex.IsMatch(u.Host,@"^(p[0-9]+-)?caldav\.icloud\.com(\.cn)?$"))throw new IOException("日历服务器地址无效");return u;}
 public string Request(string url,string method,string body,string match,int depth){
  for(int i=0;i<5;i++){var r=(HttpWebRequest)WebRequest.Create(Safe(url));r.Method=method;r.Timeout=15000;r.ReadWriteTimeout=15000;r.AllowAutoRedirect=false;r.Headers["Authorization"]=auth;
   if(depth>=0)r.Headers["Depth"]=depth.ToString();if(match!=null)r.Headers[match=="*"?"If-None-Match":"If-Match"]=match;
   if(body!=null){r.ContentType=method=="PUT"?"text/calendar; charset=utf-8":"application/xml; charset=utf-8";var bytes=Encoding.UTF8.GetBytes(body);using(var w=r.GetRequestStream())w.Write(bytes,0,bytes.Length);}
   using(var result=(HttpWebResponse)r.GetResponse()){if((int)result.StatusCode>=300){url=new Uri(Safe(url),result.Headers["Location"]).AbsoluteUri;continue;}using(var reader=new StreamReader(result.GetResponseStream()))return reader.ReadToEnd();}
  }throw new IOException("服务器重定向次数过多");
 }
 XElement[] Props(string url,string fields,int depth){string xml=Request(url,"PROPFIND","<d:propfind xmlns:d='DAV:' xmlns:c='urn:ietf:params:xml:ns:caldav' xmlns:a='http://apple.com/ns/ical/'><d:prop>"+fields+"</d:prop></d:propfind>",null,depth);return XDocument.Parse(xml).Descendants(D+"response").ToArray();}
 string Discover(string url,string field){var node=Props(url,field,0).SelectMany(x=>x.Descendants(D+"prop")).Descendants(D+"href").First();return new Uri(Safe(url),node.Value).AbsoluteUri;}
 public List<CloudBook> Books(bool china){string root=china?"https://caldav.icloud.com.cn/":"https://caldav.icloud.com/";var principal=Discover(root,"<d:current-user-principal/>");var home=Discover(principal,"<c:calendar-home-set/>");return Props(home,"<d:resourcetype/><d:displayname/><a:calendar-color/><d:current-user-privilege-set/>",1).Where(x=>x.Descendants(C+"calendar").Any()).Select(x=>new CloudBook{Url=new Uri(Safe(home),x.Element(D+"href").Value).AbsoluteUri,Name=(string)x.Descendants(D+"displayname").FirstOrDefault()??"日历",Hex=Regex.Match((string)x.Descendants(XName.Get("calendar-color","http://apple.com/ns/ical/")).FirstOrDefault()??"","#......").Value,Writable=x.Descendants(D+"write").Any()||x.Descendants(D+"all").Any()||x.Descendants(D+"write-content").Any()}).ToList();}
 public IEnumerable<CloudEntry> Read(CloudBook book,DateTime? from=null,DateTime? until=null){string query="<c:calendar-query xmlns:c='urn:ietf:params:xml:ns:caldav' xmlns:d='DAV:'><d:prop><d:getetag/><c:calendar-data/></d:prop><c:filter><c:comp-filter name='VCALENDAR'><c:comp-filter name='VEVENT'/></c:comp-filter></c:filter></c:calendar-query>";
 if(from.HasValue){
  string range="start='"+from.Value.ToUniversalTime().ToString("yyyyMMddTHHmmssZ")+"' end='"+until.Value.ToUniversalTime().ToString("yyyyMMddTHHmmssZ")+"'";
  query=query.Replace("<c:calendar-data/>","<c:calendar-data><c:expand "+range+"/></c:calendar-data>").Replace("<c:comp-filter name='VEVENT'/>","<c:comp-filter name='VEVENT'><c:time-range "+range+"/></c:comp-filter>");
 }
 var result=Request(book.Url,"REPORT",query,null,1);
 foreach(var x in XDocument.Parse(result).Descendants(D+"response")){var data=x.Descendants(C+"calendar-data").FirstOrDefault();var tag=x.Descendants(D+"getetag").FirstOrDefault();if(data==null||tag==null)throw new IOException("日历数据读取不完整");yield return new CloudEntry{Book=book.Url,Url=new Uri(Safe(book.Url),x.Element(D+"href").Value).AbsoluteUri,Tag=tag.Value,Raw=data.Value};}}
}
public static class CloudIcs {
 public static bool IsSeries(string raw){
  return Regex.Matches(raw,@"(?ims)^BEGIN:VEVENT\r?\n.*?^END:VEVENT").Cast<Match>().Any(m=>Regex.IsMatch(m.Value,@"(?im)^(RRULE|RDATE|RECURRENCE-ID)[;:]"));
 }
 public static IEnumerable<Item> Instances(CloudEntry resource){
  foreach(Match part in Regex.Matches(resource.Raw,@"(?ims)^BEGIN:VEVENT\r?\n.*?^END:VEVENT")){
   if(Regex.IsMatch(part.Value,@"(?im)^STATUS:CANCELLED\s*$"))continue;
   if(Regex.IsMatch(part.Value,@"(?im)^(RRULE|RDATE)[;:]"))throw new IOException("服务器未展开周期日程");
   string raw=Regex.Replace(part.Value,@"(?im)^RECURRENCE-ID[^\r\n]*(\r?\n[ \t][^\r\n]*)*\r?\n","");
   var item=Parse(new CloudEntry{Raw=raw,Book=resource.Book});
   if(item==null)throw new IOException("无法解析周期日程日期");
   yield return item;
  }
 }
 public static string Key(Item i){return String.Join("|",i.Date,i.Time,i.EndDate,i.EndTime,i.Title,i.Color);}
 static string Line(string raw,string name){return Regex.Match(raw,"(?im)^"+name+"(?:;[^:\r\n]*)?:(.*)$").Groups[1].Value.TrimEnd('\r');}
 static DateTime When(string raw,string key){string v=Line(raw,key);var d=DateTime.ParseExact(v.TrimEnd('Z'),new[]{"yyyyMMdd","yyyyMMdd'T'HHmmss"},CultureInfo.InvariantCulture,DateTimeStyles.None);if(v.EndsWith("Z"))return DateTime.SpecifyKind(d,DateTimeKind.Utc).ToLocalTime();var tz=Regex.Match(raw,"(?im)^"+key+";TZID=\"?([^\":;]+)");if(tz.Success){string id=tz.Groups[1].Value.Trim();if(id=="Asia/Shanghai")id="China Standard Time";return TimeZoneInfo.ConvertTime(d,TimeZoneInfo.FindSystemTimeZoneById(id),TimeZoneInfo.Local);}return d;}
 public static Item Parse(CloudEntry r){string raw=Regex.Replace(r.Raw,"\r?\n[ \t]","");var component=Regex.Match(raw,@"(?ims)^BEGIN:VEVENT\r?\n(.*?)^END:VEVENT");if(!component.Success)return null;raw=Regex.Replace(component.Groups[1].Value,@"(?ims)^BEGIN:VALARM\r?\n.*?^END:VALARM\r?$","");if(Regex.IsMatch(raw,"(?im)^(RRULE|RDATE|RECURRENCE-ID)[;:]"))return null;try{var start=When(raw,"DTSTART");bool all=Line(raw,"DTSTART").Length==8;var end=Line(raw,"DTEND")==""?(all?start.AddDays(1):start.AddHours(1)):When(raw,"DTEND");return new Item{Id=r.Id,Color=r.Book,Title=Regex.Replace(Line(raw,"SUMMARY"),@"\\([nN,;\\])",m=>m.Groups[1].Value.ToLower()=="n"?"\n":m.Groups[1].Value),AllDay=all,Date=start.ToString("yyyy-MM-dd"),Time=all?"":start.ToString("HH:mm"),EndDate=(all?end.AddDays(-1):end).ToString("yyyy-MM-dd"),EndTime=all?"":end.ToString("HH:mm")};}catch(FormatException){return null;}catch(TimeZoneNotFoundException){return null;}}
 public static string Write(Item i,string original){bool all=EventRange.IsAllDay(i);var start=EventRange.Start(i);var end=EventRange.End(i);string title=i.Title.Replace("\\","\\\\").Replace("\r","").Replace("\n","\\n").Replace(",","\\,").Replace(";","\\;");string fields="SUMMARY:"+title+"\r\n"+(all?"DTSTART;VALUE=DATE:"+start.ToString("yyyyMMdd")+"\r\nDTEND;VALUE=DATE:"+end.AddDays(1).ToString("yyyyMMdd"):"DTSTART:"+start.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'")+"\r\nDTEND:"+end.ToUniversalTime().ToString("yyyyMMdd'T'HHmmss'Z'"))+"\r\nDTSTAMP:"+DateTime.UtcNow.ToString("yyyyMMdd'T'HHmmss'Z'")+"\r\n";
 string raw=!String.IsNullOrEmpty(original)?original:("BEGIN:VCALENDAR\r\nVERSION:2.0\r\nPRODID:-//GlassCalendar//EN\r\nBEGIN:VEVENT\r\nUID:"+i.Id+"\r\nEND:VEVENT\r\nEND:VCALENDAR\r\n");var lines=Regex.Split(Regex.Replace(raw,"\r?\n[ \t]",""),"\r?\n");var b=new StringBuilder();bool ev=false;int nested=0;foreach(var l in lines){if(l=="BEGIN:VEVENT")ev=true;else if(ev&&l.StartsWith("BEGIN:"))nested++;if(l=="END:VEVENT"){b.Append(fields);ev=false;}if(!(ev&&nested==0&&Regex.IsMatch(l,"^(SUMMARY|DTSTART|DTEND|DURATION|DTSTAMP)[;:]"))&&l.Length>0)b.Append(l+"\r\n");if(ev&&l.StartsWith("END:"))nested--;}return b.ToString();}
}



