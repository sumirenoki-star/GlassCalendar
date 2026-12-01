using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class SyncPanel : MovableDialog
{
    readonly Timer animation = new Timer { Interval = 35 };
    readonly int total;
    readonly float scale;
    int processed, phase;
    bool finished;
    string caption = "正在连接 iCloud…";
    readonly TextBox details;
    readonly WebPill done;
    Rectangle Box(int x,int y,int w,int h) {
        return new Rectangle((int)(x*scale),(int)(y*scale),(int)(w*scale),(int)(h*scale));
    }
    public string ResultText { get; private set; }
    public SyncPanel(int total,float scale,string result=null,int availableHeight=900) {
        this.total=total; this.scale=scale;
        Text="同步 iCloud"; StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false;
        AutoScaleMode=AutoScaleMode.None; DoubleBuffered=true;
        BackColor=Color.FromArgb(30,47,60); ForeColor=Color.FromArgb(235,244,250);
        Font=new Font("Microsoft YaHei UI",14*scale,GraphicsUnit.Pixel);
        ClientSize=Box(0,0,420,143).Size;
        details=new TextBox { Multiline=true,ReadOnly=true,Visible=false,BorderStyle=BorderStyle.None,
            Bounds=Box(24,66,372,108),ScrollBars=ScrollBars.Vertical,BackColor=BackColor,ForeColor=ForeColor,Font=Font };
        done=new WebPill { Text="完成",Visible=false,Font=Font,Bounds=Box(300,187,94,34),
            SurfaceColor=BackColor,BackColor=Color.FromArgb(29,76,65),ForeColor=Color.FromArgb(133,229,194),Tone=Color.FromArgb(133,229,194) };
        done.Click+=(s,e)=>Close(); Controls.AddRange(new Control[]{details,done});
        if(result!=null){
            finished=true; Text="同步结果";
            int gap=Box(0,0,0,16).Height;
            int textHeight=TextRenderer.MeasureText(result,Font,new Size(details.Width-8,int.MaxValue),
                TextFormatFlags.WordBreak|TextFormatFlags.TextBoxControl|TextFormatFlags.NoPrefix).Height+Font.Height;
            int room=Math.Max(Font.Height,availableHeight-details.Top-done.Height-3*gap);
            details.Height=Math.Min(textHeight,room);
            details.ScrollBars=textHeight>room?ScrollBars.Vertical:ScrollBars.None;
            details.Text=result;done.Top=details.Bottom+gap;
            ClientSize=new Size(ClientSize.Width,done.Bottom+gap);
            details.Visible=done.Visible=true;AcceptButton=done;CancelButton=done;ActiveControl=done;
            Shape();return;
        }
        Shape(); animation.Tick+=(s,e)=>{phase=(phase+1)%100;Invalidate();};animation.Start();
    }
    void Shape(){var old=Region;using(var p=WebSettingsForm.Round(ClientRectangle,20*scale))Region=new Region(p);if(old!=null)old.Dispose();}
    public void Progress(int count,string name){
        processed=count;
        caption=name==null?"已处理 "+count+" / "+total+" 个日历":"正在同步 "+name+"（"+(count+1)+" / "+total+"）";
        if(count>0)animation.Stop();Invalidate();
    }
    public void Finish(string message){
        ResultText=message;finished=true;animation.Stop();Close();
    }
    protected override void OnFormClosing(FormClosingEventArgs e){base.OnFormClosing(e);if(!finished&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;}
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var path=WebSettingsForm.Round(new RectangleF(1,1,Width-3,Height-3),20*scale))
        using(var pen=new Pen(Color.FromArgb(83,103,115)))g.DrawPath(pen,path);
        using(var title=new Font(Font.FontFamily,19*scale,FontStyle.Bold,GraphicsUnit.Pixel))
            WebSettingsForm.DrawLabel(g,finished?"同步结果":"同步 iCloud",title,ForeColor,Box(24,15,370,36));
        if(finished)return;
        TextRenderer.DrawText(g,caption,Font,Box(24,56,372,34),ForeColor,TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine);
        var track=Box(24,106,372,8);
        using(var path=WebSettingsForm.Round(track,track.Height/2f)){
            using(var brush=new SolidBrush(Color.FromArgb(66,87,99)))g.FillPath(brush,path);
            var state=g.Save();g.SetClip(path);
            int w=processed==0?track.Width/4:track.Width*processed/Math.Max(1,total);
            int x=processed==0?(track.Width+w)*phase/100-w:0;
            using(var brush=new SolidBrush(Color.FromArgb(94,206,245)))g.FillRectangle(brush,track.X+x,track.Y,w,track.Height);
            g.Restore(state);
        }
    }
    protected override void Dispose(bool disposing){if(disposing)animation.Dispose();base.Dispose(disposing);}
}

