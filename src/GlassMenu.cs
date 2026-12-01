using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

internal sealed class GlassMenu : ContextMenuStrip
{
    internal static readonly Color Surface = Color.FromArgb(30, 47, 60);
    readonly float scale;

    internal GlassMenu(float dpiScale)
    {
        scale = dpiScale;
        ShowImageMargin = true;
        ImageScalingSize = new Size(Pixels(24), Pixels(16));
        ShowCheckMargin = false;
        BackColor = Surface;
        ForeColor = Color.FromArgb(235, 244, 250);
        Font = new Font("Microsoft YaHei UI", 14 * scale, GraphicsUnit.Pixel);
        Padding = new Padding(Pixels(7));
        Renderer = new MenuPainter(scale);
        ItemAdded += delegate(object sender, ToolStripItemEventArgs args) {
            if (args.Item is ToolStripMenuItem)
                args.Item.Padding = new Padding(Pixels(12), Pixels(7), Pixels(14), Pixels(7));
        };
    }

    int Pixels(int value) { return (int)Math.Round(value * scale); }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if (scale <= 0 || Width < 8 || Height < 8) return;
        var old = Region;
        using (var path = WebSettingsForm.Round(ClientRectangle, Pixels(14)))
            Region = new Region(path);
        if (old != null) old.Dispose();
    }

    sealed class MenuPainter : ToolStripProfessionalRenderer
    {
        readonly float scale;
        internal MenuPainter(float scale) { this.scale = scale; RoundedEdges = false; }

        // Reserve a common leading gutter without drawing the system image strip.
        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
        {
            e.Graphics.Clear(Surface);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            var bounds = e.ToolStrip.ClientRectangle;
            bounds.Inflate(-1, -1);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = WebSettingsForm.Round(bounds, 14 * scale))
            using (var pen = new Pen(Color.FromArgb(74, 95, 109)))
                e.Graphics.DrawPath(pen, path);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected) return;
            var bounds = new Rectangle(1, 1, e.Item.Width - 3, e.Item.Height - 2);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var path = WebSettingsForm.Round(bounds, 9 * scale))
            using (var fill = new SolidBrush(Color.FromArgb(43, 83, 100)))
                e.Graphics.FillPath(fill, path);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Selected ? Color.FromArgb(134, 220, 251) : e.ToolStrip.ForeColor;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            int inset = (int)(10 * scale);
            using (var pen = new Pen(Color.FromArgb(65, 83, 96)))
                e.Graphics.DrawLine(pen, inset, e.Item.Height / 2, e.Item.Width - inset, e.Item.Height / 2);
        }
    }
}

