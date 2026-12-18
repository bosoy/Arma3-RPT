using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Arma3Rpt
{
    static class Icons
    {
        public static GraphicsPath RoundRect(Rectangle r, int radius)
        {
            var p = new GraphicsPath();
            int d = radius * 2;
            if (d <= 0 || r.Width < d || r.Height < d) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, Rectangle r, int radius, Color c)
        {
            using (var path = RoundRect(r, radius))
            using (var b = new SolidBrush(c)) g.FillPath(b, path);
        }

        public static void StrokeRound(Graphics g, Rectangle r, int radius, Color c, float w)
        {
            using (var path = RoundRect(r, radius))
            using (var p = new Pen(c, w)) g.DrawPath(p, path);
        }

        public static void Plane(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float x = r.X, y = r.Y, w = r.Width, h = r.Height;
            PointF nose = new PointF(x + w * 0.96f, y + h * 0.06f);
            PointF wing = new PointF(x + w * 0.05f, y + h * 0.42f);
            PointF tail = new PointF(x + w * 0.46f, y + h * 0.60f);
            PointF bot = new PointF(x + w * 0.60f, y + h * 0.95f);
            using (var b = new SolidBrush(c))
            {
                g.FillPolygon(b, new[] { nose, wing, tail });
                g.FillPolygon(b, new[] { nose, tail, bot });
            }
        }

        public static void Document(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float w = r.Width, h = r.Height, x = r.X, y = r.Y;
            using (var b = new SolidBrush(c))
            using (var path = new GraphicsPath())
            {
                path.AddPolygon(new[]
                {
                    new PointF(x + w * 0.08f, y),
                    new PointF(x + w * 0.62f, y),
                    new PointF(x + w * 0.92f, y + h * 0.28f),
                    new PointF(x + w * 0.92f, y + h),
                    new PointF(x + w * 0.08f, y + h)
                });
                g.FillPath(b, path);
            }
            using (var p = new Pen(Color.White, 1.1f))
            {
                g.DrawLine(p, x + w * 0.62f, y, x + w * 0.62f, y + h * 0.28f);
                g.DrawLine(p, x + w * 0.92f, y + h * 0.28f, x + w * 0.62f, y + h * 0.28f);
                g.DrawLine(p, x + w * 0.28f, y + h * 0.50f, x + w * 0.72f, y + h * 0.50f);
                g.DrawLine(p, x + w * 0.28f, y + h * 0.66f, x + w * 0.72f, y + h * 0.66f);
                g.DrawLine(p, x + w * 0.28f, y + h * 0.82f, x + w * 0.58f, y + h * 0.82f);
            }
        }

        public static void Folder(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(c))
            {
                g.FillRectangle(b, r.X + r.Width * 0.06f, r.Y + r.Height * 0.16f, r.Width * 0.42f, r.Height * 0.22f);
                g.FillRectangle(b, r.X + r.Width * 0.06f, r.Y + r.Height * 0.32f, r.Width * 0.88f, r.Height * 0.56f);
            }
        }

        public static void Person(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(c))
            {
                float d = r.Width * 0.44f;
                g.FillEllipse(b, r.X + (r.Width - d) / 2f, r.Y + r.Height * 0.04f, d, d);
                float bw = r.Width * 0.86f;
                g.FillEllipse(b, r.X + (r.Width - bw) / 2f, r.Y + r.Height * 0.62f, bw, r.Height * 0.75f);
            }
        }

        public static void Pencil(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var st = g.Save();
            g.TranslateTransform(r.X + r.Width / 2f, r.Y + r.Height / 2f);
            g.RotateTransform(-45f);
            float w = r.Width * 0.34f, h = r.Height * 0.90f;
            using (var b = new SolidBrush(c))
            {
                g.FillRectangle(b, -w / 2f, -h / 2f, w, h * 0.66f);
                g.FillPolygon(b, new[]
                {
                    new PointF(-w / 2f, -h / 2f + h * 0.66f),
                    new PointF(w / 2f, -h / 2f + h * 0.66f),
                    new PointF(0f, h / 2f)
                });
                g.FillRectangle(b, -w / 2f, -h / 2f - h * 0.10f, w, h * 0.08f);
            }
            g.Restore(st);
        }

        public static void InfoDot(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float d = Math.Min(r.Width, r.Height) * 0.5f;
            using (var b = new SolidBrush(c))
                g.FillEllipse(b, r.X + (r.Width - d) / 2f, r.Y + (r.Height - d) / 2f, d, d);
        }

        public static void CheckCircle(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(c)) g.FillEllipse(b, r);
            using (var p = new Pen(Color.White, Math.Max(1.6f, r.Width * 0.13f)))
            {
                p.LineJoin = LineJoin.Round;
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLines(p, new[]
                {
                    new PointF(r.X + r.Width * 0.27f, r.Y + r.Height * 0.52f),
                    new PointF(r.X + r.Width * 0.44f, r.Y + r.Height * 0.68f),
                    new PointF(r.X + r.Width * 0.74f, r.Y + r.Height * 0.34f)
                });
            }
        }

        public static void ErrorCircle(Graphics g, RectangleF r, Color c)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(c)) g.FillEllipse(b, r);
            using (var p = new Pen(Color.White, Math.Max(1.6f, r.Width * 0.13f)))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                g.DrawLine(p, r.X + r.Width * 0.33f, r.Y + r.Height * 0.33f, r.X + r.Width * 0.67f, r.Y + r.Height * 0.67f);
                g.DrawLine(p, r.X + r.Width * 0.67f, r.Y + r.Height * 0.33f, r.X + r.Width * 0.33f, r.Y + r.Height * 0.67f);
            }
        }
    }

    class RoundedPanel : Panel
    {
        public Color Fill = Color.White;
        public Color Border = Color.FromArgb(222, 228, 235);
        public int Radius = 12;

        public RoundedPanel()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = Icons.RoundRect(r, Radius))
            using (var b = new SolidBrush(Fill)) e.Graphics.FillPath(b, path);
            using (var path = Icons.RoundRect(r, Radius))
            using (var p = new Pen(Border, 1f)) e.Graphics.DrawPath(p, path);
        }
    }

    // kinds: 0 folder, 1 person, 2 pencil, 3 info dot, 4 check, 5 error
    class GlyphBox : Control
    {
        public int Kind = 3;
        public Color Tint = Color.FromArgb(120, 132, 148);

        public GlyphBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            Size = new Size(16, 16);
        }

        public void Set(int kind, Color tint)
        {
            Kind = kind;
            Tint = tint;
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new RectangleF(0, 0, Width, Height);
            switch (Kind)
            {
                case 0: Icons.Folder(g, r, Tint); break;
                case 1: Icons.Person(g, r, Tint); break;
                case 2: Icons.Pencil(g, r, Tint); break;
                case 3: Icons.InfoDot(g, r, Tint); break;
                case 4: Icons.CheckCircle(g, r, Tint); break;
                case 5: Icons.ErrorCircle(g, r, Tint); break;
            }
        }
    }

    class LogoBox : Control
    {
        public LogoBox()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var b = new SolidBrush(BackColor)) g.FillRectangle(b, ClientRectangle);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var box = new Rectangle(1, 1, Width - 3, Height - 3);
            Icons.FillRound(g, box, 12, Color.FromArgb(46, 150, 74));
            Icons.Plane(g, new RectangleF(Width * 0.22f, Height * 0.22f, Width * 0.56f, Height * 0.56f), Color.White);
        }
    }

    class IconButton : Button
    {
        public Color BaseColor = Color.FromArgb(40, 140, 70);
        public Color HoverColor = Color.FromArgb(33, 122, 60);
        public Color DisabledColor = Color.FromArgb(176, 184, 194);
        public bool ShowPlane = true;
        bool hover;

        public IconButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            MouseEnter += (s, e) => { hover = true; Invalidate(); };
            MouseLeave += (s, e) => { hover = false; Invalidate(); };
            EnabledChanged += (s, e) => Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color c = !Enabled ? DisabledColor : (hover ? HoverColor : BaseColor);
            using (var path = Icons.RoundRect(r, 12))
            using (var b = new SolidBrush(c)) g.FillPath(b, path);

            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                SizeF ts = g.MeasureString(Text, Font);
                float iconSize = Height * 0.40f;
                float gap = ShowPlane ? 10f : 0f;
                float total = ts.Width + (ShowPlane ? iconSize + gap : 0f);
                float x = (Width - total) / 2f;
                if (ShowPlane)
                    Icons.Plane(g, new RectangleF(x, (Height - iconSize) / 2f - 1f, iconSize, iconSize), Color.White);
                float tx = x + (ShowPlane ? iconSize + gap : 0f);
                using (var tb = new SolidBrush(Enabled ? Color.White : Color.FromArgb(245, 247, 250)))
                    g.DrawString(Text, Font, tb, new RectangleF(tx, 0, Width - tx, Height), sf);
            }
        }
    }

    class LogList : CheckedListBox
    {
        public LogList()
        {
            DrawMode = DrawMode.OwnerDrawFixed;
            ItemHeight = 30;
            BorderStyle = BorderStyle.None;
            BackColor = Color.White;
            IntegralHeight = false;
            CheckOnClick = true;
            Font = new Font("Segoe UI", 9.5f);
        }

        static bool CheckedAt(CheckedListBox lb, int i)
        {
            try { return lb.GetItemChecked(i); } catch { return false; }
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= Items.Count) return;
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var lf = (LogFile)Items[e.Index];
            bool chk = CheckedAt(this, e.Index);
            var b = e.Bounds;

            using (var bg = new SolidBrush(chk ? Color.FromArgb(241, 249, 243) : Color.White))
                g.FillRectangle(bg, b);
            using (var sep = new Pen(Color.FromArgb(236, 240, 244)))
                g.DrawLine(sep, b.Left + 10, b.Bottom - 1, b.Right - 10, b.Bottom - 1);

            var cb = new Rectangle(b.X + 12, b.Y + (b.Height - 16) / 2, 16, 16);
            if (chk)
            {
                Icons.FillRound(g, cb, 4, Color.FromArgb(46, 150, 74));
                using (var pen = new Pen(Color.White, 2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    pen.LineJoin = LineJoin.Round;
                    g.DrawLines(pen, new[]
                    {
                        new PointF(cb.X + 3.5f, cb.Y + 8.5f),
                        new PointF(cb.X + 6.8f, cb.Y + 11.8f),
                        new PointF(cb.X + 12.6f, cb.Y + 4.8f)
                    });
                }
            }
            else
            {
                Icons.FillRound(g, cb, 4, Color.White);
                Icons.StrokeRound(g, cb, 4, Color.FromArgb(182, 190, 200), 1.5f);
            }

            var ic = new RectangleF(cb.Right + 9, b.Y + (b.Height - 17) / 2f, 14, 17);
            Icons.Document(g, ic, lf.IsRpt ? Color.FromArgb(90, 122, 160) : Color.FromArgb(196, 152, 70));

            using (var tb = new SolidBrush(lf.IsRpt ? Color.FromArgb(34, 42, 54) : Color.FromArgb(134, 106, 58)))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                float nameX = ic.Right + 8;
                float metaW = 118f;
                g.DrawString(lf.Name, Font, tb, new RectangleF(nameX, b.Y, b.Right - metaW - nameX, b.Height), sf);
            }
            using (var mb = new SolidBrush(Color.FromArgb(132, 142, 155)))
            using (var mf = new Font("Segoe UI", 8.5f))
            using (var sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center })
                g.DrawString(LogFile.FormatSize(lf.Size) + "  ·  " + lf.Modified.ToString("dd.MM HH:mm"),
                    mf, mb, new RectangleF(b.X, b.Y, b.Width - 12, b.Height), sf);
        }
    }
}
