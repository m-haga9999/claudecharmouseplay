// Clawd とあそぶ: a silent little room where the orange Clawd reacts to your mouse.
// Build with build.ps1 (uses the C# compiler that ships with Windows).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Clawd とあそぶ")]
[assembly: System.Reflection.AssemblyProduct("Clawd とあそぶ")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly: System.Reflection.AssemblyFileVersion("1.0.0.0")]

static class Art
{
    public static readonly Color Face = Color.FromArgb(253, 247, 244);
    public static readonly Color Floor = Color.FromArgb(243, 234, 228);
    public static readonly Color Shadow = Color.FromArgb(230, 218, 210);
    public static readonly Color Ink = Color.FromArgb(43, 42, 40);
    public static readonly Color Soft = Color.FromArgb(140, 132, 126);
    public static readonly Color Orange = Color.FromArgb(217, 119, 87);
    public static readonly Color Treat = Color.FromArgb(240, 186, 70);
    public static readonly Color Heart = Color.FromArgb(226, 92, 112);

    // Clawd, as Claude Code draws him with block characters.
    static readonly string[] ART = { " ▐▛███▜▌", "▝▜█████▛▘", "  ▘▘ ▝▝" };
    public const int Cols = 18, Rows = 6; // in quarter cells

    static string Quarters(char c)
    {
        switch (c)
        {
            case '█': return "1111";
            case '▐': return "0101";
            case '▌': return "1010";
            case '▛': return "1110";
            case '▜': return "1101";
            case '▝': return "0100";
            case '▘': return "1000";
            default: return "0000";
        }
    }

    // Draws Clawd centred on (cx, cy); each quarter is pw x ph. eyesClosed fills the eye holes.
    public static void Clawd(Graphics g, Brush b, float cx, float cy, float pw, float ph, bool eyesClosed)
    {
        float x0 = cx - Cols * pw / 2, y0 = cy - Rows * ph / 2;
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        for (int r = 0; r < ART.Length; r++)
            for (int c = 0; c < ART[r].Length; c++)
            {
                string q = Quarters(ART[r][c]);
                for (int i = 0; i < 4; i++)
                    if (q[i] == '1')
                        g.FillRectangle(b, x0 + (c * 2 + i % 2) * pw, y0 + (r * 2 + i / 2) * ph, pw + 0.5f, ph + 0.5f);
            }
        if (eyesClosed)
        {
            g.FillRectangle(b, x0 + 5 * pw, y0 + ph, pw + 0.5f, ph + 0.5f);
            g.FillRectangle(b, x0 + 12 * pw, y0 + ph, pw + 0.5f, ph + 0.5f);
        }
        g.SmoothingMode = old;
    }

    public static readonly string[] HEART = { ".X.X.", "XXXXX", "XXXXX", ".XXX.", "..X.." };
    public static readonly string[] STAR = { "..X..", ".XXX.", "XXXXX", ".XXX.", "..X.." };
    public static readonly string[] COOKIE = { ".XX.", "XXXX", "XXXX", ".XX." };

    public static void Sprite(Graphics g, Brush b, string[] s, float cx, float cy, float px)
    {
        var old = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.None;
        float x0 = cx - s[0].Length * px / 2, y0 = cy - s.Length * px / 2;
        for (int r = 0; r < s.Length; r++)
            for (int c = 0; c < s[r].Length; c++)
                if (s[r][c] == 'X') g.FillRectangle(b, x0 + c * px, y0 + r * px, px + 0.5f, px + 0.5f);
        g.SmoothingMode = old;
    }

    // The app icon: Clawd with a small heart.
    public static Bitmap IconBitmap(int n)
    {
        var bmp = new Bitmap(n, n, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        using (var face = new SolidBrush(Face))
        using (var orange = new SolidBrush(Orange))
        using (var heart = new SolidBrush(Heart))
        {
            g.Clear(Color.Transparent);
            g.ScaleTransform(n / 256f, n / 256f);
            g.FillRectangle(face, 8, 8, 240, 240);
            Clawd(g, orange, 128, 150, 12, 24, false);
            Sprite(g, heart, HEART, 200, 52, 12);
        }
        return bmp;
    }

    // Writes a .ico holding one 256px PNG image (supported since Windows Vista).
    public static void SaveIco(string path)
    {
        using (var bmp = IconBitmap(256))
        using (var ms = new MemoryStream())
        {
            bmp.Save(ms, ImageFormat.Png);
            byte[] png = ms.ToArray();
            using (var w = new BinaryWriter(File.Create(path)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)1);
                w.Write((byte)0); w.Write((byte)0); w.Write((byte)0); w.Write((byte)0);
                w.Write((short)1); w.Write((short)32); w.Write(png.Length); w.Write(22);
                w.Write(png);
            }
        }
    }
}

class Particle { public float X, Y, VX, VY; public int Life, Max, Kind; } // Kind: 0 heart, 1 star, 2 z
class Treat { public float X, Y, VY; public bool Landed; }

class PlayForm : Form
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClawdPlay");
    static readonly string Cfg = Path.Combine(Dir, "settings.ini");

    enum St { Idle, Walk, Air, Held, Eat, Dizzy, Sleep }

    readonly float dpi;
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
    readonly Random rnd = new Random();
    readonly List<Particle> parts = new List<Particle>();
    readonly List<Treat> treats = new List<Treat>();
    readonly List<KeyValuePair<int, PointF>> trail = new List<KeyValuePair<int, PointF>>();
    readonly ToolStripMenuItem topItem;
    readonly Font hud, hint, zFont;

    St st = St.Idle;
    float x, y, vx, vy;          // y is where Clawd's feet are
    float pw;                    // one quarter cell, in pixels (Clawd is 18 x 12 of these)
    int facing = 1, frame, stateT, blinkLeft, happyLeft, nextBlink = 120;
    float spin = -1, squash, dangle, grabDx, grabDy, petDist;
    bool dizzyAfterLanding, down, downOnClawd, dragging, mouseIn, placed;
    Point mouse, downPt, lastMouse;
    DateTime lastInput = DateTime.Now;
    int eaten, pets;
    Treat eating;

    int Px(float v) { return (int)Math.Round(v * dpi); }
    float W { get { return pw * Art.Cols; } }
    float H { get { return pw * 12; } }
    float FloorY { get { return ClientSize.Height - Px(30); } }
    RectangleF Body { get { return new RectangleF(x - W / 2, y - H, W, H); } }
    float Grav { get { return pw * 0.16f; } }

    public PlayForm()
    {
        using (var g = CreateGraphics()) dpi = g.DpiX / 96f;
        Text = "Clawd とあそぶ";
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Art.Face;
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(Px(360), Px(260));
        hud = new Font("Yu Gothic UI", 10f, FontStyle.Bold);
        hint = new Font("Yu Gothic UI", 9f);
        zFont = new Font("Consolas", 11f, FontStyle.Bold);
        using (var b = Art.IconBitmap(64)) Icon = Icon.FromHandle(b.GetHicon());

        var menu = new ContextMenuStrip();
        topItem = new ToolStripMenuItem("最前面に表示", null, (s, e) => { TopMost = !TopMost; SaveSettings(); });
        menu.Items.Add(topItem);
        menu.Items.Add("おやつをばらまく", null, (s, e) => { for (int i = 0; i < 5; i++) DropTreat(rnd.Next(Px(30), ClientSize.Width - Px(30)), rnd.Next(Px(10), Px(80))); });
        menu.Items.Add("Clawd を真ん中に戻す", null, (s, e) => { st = St.Air; x = ClientSize.Width / 2f; y = FloorY - Px(60); vx = vy = 0; });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("終了", null, (s, e) => Close());
        menu.Opening += (s, e) => topItem.Checked = TopMost;
        ContextMenuStrip = menu;

        LoadSettings();
        timer.Interval = 16;
        timer.Tick += (s, e) => { Step(); Invalidate(); };
        timer.Start();
    }

    // ---------- mouse ----------

    bool Over(Point p)
    {
        var r = Body;
        r.Inflate(Px(6), Px(6));
        return r.Contains(p);
    }

    void Touch()
    {
        lastInput = DateTime.Now;
        if (st == St.Sleep) { st = St.Air; vy = -pw * 2.2f; Burst(1, 3); } // wakes with a little hop
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        Touch();
        mouseIn = true;
        mouse = e.Location;
        trail.Add(new KeyValuePair<int, PointF>(frame, e.Location));
        if (trail.Count > 8) trail.RemoveAt(0);

        if (down && downOnClawd && !dragging && Dist(e.Location, downPt) > Px(5))
        {
            dragging = true;
            st = St.Held;
            spin = -1;
            eating = null;
        }
        else if (!down && Over(e.Location) && (st == St.Idle || st == St.Walk))
        {
            // petting: moving the pointer over Clawd
            petDist += Dist(e.Location, lastMouse);
            if (petDist > Px(160))
            {
                petDist = 0;
                pets++;
                happyLeft = 40;
                Burst(0, 1);
            }
        }
        lastMouse = e.Location;
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); mouseIn = false; }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Touch();
        if (e.Button != MouseButtons.Left) return;
        down = true;
        downPt = e.Location;
        downOnClawd = Over(e.Location);
        if (downOnClawd) { grabDx = e.X - x; grabDy = e.Y - y; }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        if (dragging)
        {
            // throw with the speed the pointer had
            var v = PointerVelocity();
            float max = pw * 7;
            vx = Clamp(v.X * 0.9f, -max, max);
            vy = Clamp(v.Y * 0.9f, -max, max);
            st = St.Air;
            dizzyAfterLanding = false;
        }
        else if (downOnClawd)
        {
            if (st == St.Idle || st == St.Walk || st == St.Eat || st == St.Dizzy)
            {
                st = St.Air;
                vy = -pw * 3.1f;
                vx = 0;
                eating = null;
                Burst(1, 4);
            }
        }
        else if (e.Y < FloorY)
        {
            DropTreat(e.X, e.Y);
        }
        down = dragging = downOnClawd = false;
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (e.Button == MouseButtons.Left && Over(e.Location)) { spin = 0; Burst(1, 3); }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Touch();
        pw = Clamp(pw + (e.Delta > 0 ? 0.5f : -0.5f) * dpi, 2.5f * dpi, 10f * dpi);
        SaveSettings();
    }

    PointF PointerVelocity()
    {
        if (trail.Count < 2) return PointF.Empty;
        var last = trail[trail.Count - 1];
        var first = trail[0];
        for (int i = trail.Count - 2; i >= 0; i--)
        {
            first = trail[i];
            if (last.Key - trail[i].Key >= 4) break;
        }
        int frames = Math.Max(1, last.Key - first.Key);
        if (frame - last.Key > 6) return PointF.Empty; // pointer stopped before letting go
        return new PointF((last.Value.X - first.Value.X) / frames, (last.Value.Y - first.Value.Y) / frames);
    }

    void DropTreat(float tx, float ty)
    {
        if (treats.Count >= 10) return;
        treats.Add(new Treat { X = Clamp(tx, Px(12), ClientSize.Width - Px(12)), Y = ty });
    }

    // ---------- simulation ----------

    void Step()
    {
        frame++;
        stateT++;
        float floor = FloorY, cw = ClientSize.Width;

        if (st != St.Held && st != St.Air && st != St.Sleep && (DateTime.Now - lastInput).TotalSeconds > 25 && treats.Count == 0)
        {
            st = St.Sleep;
            stateT = 0;
        }

        switch (st)
        {
            case St.Held:
                {
                    float nx = Clamp(mouse.X - grabDx, W / 2, cw - W / 2);
                    float ny = Clamp(mouse.Y - grabDy, H, floor);
                    dangle = dangle * 0.8f + Clamp((nx - x) * 2.5f, -25, 25) * 0.2f;
                    x = nx; y = ny;
                    break;
                }
            case St.Air:
                vy += Grav;
                x += vx; y += vy;
                if (x - W / 2 < 0) { x = W / 2; vx = -vx * 0.6f; }
                if (x + W / 2 > cw) { x = cw - W / 2; vx = -vx * 0.6f; }
                if (y - H < 0) { y = H; vy = -vy * 0.5f; }
                if (y >= floor)
                {
                    y = floor;
                    if (vy > pw * 4.5f) dizzyAfterLanding = true; // a hard landing makes him dizzy
                    if (vy > pw * 1.2f)
                    {
                        vy = -vy * 0.42f;
                        vx *= 0.75f;
                        squash = 1;
                    }
                    else
                    {
                        vy = 0; vx = 0;
                        squash = Math.Max(squash, 0.6f);
                        st = dizzyAfterLanding ? St.Dizzy : St.Idle;
                        dizzyAfterLanding = false;
                        stateT = 0;
                    }
                }
                break;
            case St.Dizzy:
                if (stateT > 110) { st = St.Idle; stateT = 0; }
                break;
            case St.Eat:
                if (eating == null || !treats.Contains(eating)) { st = St.Idle; break; }
                if (stateT > 36)
                {
                    treats.Remove(eating);
                    eating = null;
                    eaten++;
                    happyLeft = 40;
                    Burst(0, 2);
                    st = St.Idle;
                    stateT = 0;
                }
                break;
            case St.Sleep:
                if (stateT % 50 == 1) parts.Add(new Particle { X = x + W * 0.4f, Y = y - H, VX = pw * 0.12f, VY = -pw * 0.18f, Life = 90, Max = 90, Kind = 2 });
                break;
            default: // Idle or Walk: go for a treat first, otherwise follow the pointer
                {
                    Treat target = treats.Where(t => t.Landed).OrderBy(t => Math.Abs(t.X - x)).FirstOrDefault();
                    float? tx = null;
                    if (target != null) tx = target.X;
                    else if (mouseIn && !down && !Over(mouse)) tx = mouse.X;
                    if (tx.HasValue && Math.Abs(tx.Value - x) > (target != null ? pw * 2 : W * 0.6f))
                    {
                        float dx = tx.Value - x, speed = pw * 0.55f;
                        facing = dx > 0 ? 1 : -1;
                        x += Math.Sign(dx) * Math.Min(speed, Math.Abs(dx));
                        x = Clamp(x, W / 2, cw - W / 2);
                        if (st != St.Walk) { st = St.Walk; stateT = 0; }
                    }
                    else if (target != null)
                    {
                        eating = target;
                        st = St.Eat;
                        stateT = 0;
                    }
                    else if (st != St.Idle) { st = St.Idle; stateT = 0; }
                    break;
                }
        }

        if (st != St.Held) dangle *= 0.85f;
        if (spin >= 0) { spin += 1 / 40f; if (spin >= 1) spin = -1; }
        squash *= 0.86f;
        if (happyLeft > 0) happyLeft--;
        if (blinkLeft > 0) blinkLeft--;
        else if (--nextBlink <= 0) { blinkLeft = 8; nextBlink = rnd.Next(150, 360); }

        foreach (var t in treats)
            if (!t.Landed)
            {
                t.VY += Grav;
                t.Y += t.VY;
                if (t.Y >= floor - pw * 1.6f) { t.Y = floor - pw * 1.6f; t.Landed = true; }
            }

        for (int i = parts.Count - 1; i >= 0; i--)
        {
            var p = parts[i];
            p.X += p.VX; p.Y += p.VY;
            if (p.Kind == 1) p.VY += Grav * 0.5f;
            if (--p.Life <= 0) parts.RemoveAt(i);
        }
    }

    void Burst(int kind, int n)
    {
        for (int i = 0; i < n; i++)
            parts.Add(new Particle
            {
                X = x + (float)(rnd.NextDouble() - 0.5) * W * 0.6f,
                Y = y - H * 0.9f,
                VX = (float)(rnd.NextDouble() - 0.5) * pw * 1.2f,
                VY = -pw * (kind == 1 ? 1.4f : 0.35f) - (float)rnd.NextDouble() * pw * 0.4f,
                Life = 50, Max = 50, Kind = kind
            });
    }

    // ---------- drawing ----------

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        float floor = FloorY, cw = ClientSize.Width;

        if (!placed) { x = cw / 2; y = floor; placed = true; }
        if (st != St.Held && st != St.Air) y = floor;

        g.Clear(Art.Face);
        using (var fb = new SolidBrush(Art.Floor)) g.FillRectangle(fb, 0, floor, cw, ClientSize.Height - floor);
        using (var fp = new Pen(Art.Ink, Math.Max(1f, dpi * 1.5f))) g.DrawLine(fp, 0, floor, cw, floor);

        // treats
        using (var tb = new SolidBrush(Art.Treat))
            foreach (var t in treats)
            {
                float s = pw * 0.8f;
                if (t == eating) s *= Math.Max(0.2f, 1 - stateT / 36f);
                Art.Sprite(g, tb, Art.COOKIE, t.X, t.Y, s);
            }

        // shadow, smaller the higher he is
        float lift = Math.Max(0, floor - y);
        float sw = W * 0.8f * Math.Max(0.35f, 1 - lift / (H * 4));
        using (var sb = new SolidBrush(Art.Shadow)) g.FillEllipse(sb, x - sw / 2, floor - pw * 0.6f, sw, pw * 1.2f);

        // Clawd
        float sx = facing, sy = 1, bob = 0, rot = 0;
        if (spin >= 0)
        {
            double c = Math.Cos(2 * Math.PI * spin);
            sx *= (float)(Math.Abs(c) < 0.08 ? 0.08 * (c < 0 ? -1 : 1) : c);
            bob -= (float)Math.Sin(Math.PI * spin) * pw * 2;
        }
        sx *= 1 + 0.22f * squash;
        sy *= 1 - 0.28f * squash;
        if (st == St.Walk) bob -= (float)Math.Abs(Math.Sin(frame * 0.35)) * pw * 0.7f;
        if (st == St.Sleep) sy *= 1 + 0.035f * (float)Math.Sin(frame * 0.06);
        if (st == St.Eat) bob += (float)Math.Abs(Math.Sin(stateT * 0.5)) * pw * 0.5f;
        if (st == St.Dizzy) rot = (float)Math.Sin(frame * 0.25) * 8;
        if (st == St.Held) rot = dangle;
        bool closed = blinkLeft > 0 || happyLeft > 0 || st == St.Sleep;

        var gs = g.Save();
        g.TranslateTransform(x, y + bob);
        g.RotateTransform(rot);
        g.ScaleTransform(sx, sy);
        using (var ob = new SolidBrush(Art.Orange)) Art.Clawd(g, ob, 0, -H / 2, pw, pw * 2, closed);
        g.Restore(gs);

        // dizzy stars circling his head
        if (st == St.Dizzy)
            using (var yb = new SolidBrush(Art.Treat))
                for (int i = 0; i < 3; i++)
                {
                    double a = frame * 0.15 + i * 2 * Math.PI / 3;
                    Art.Sprite(g, yb, Art.STAR, x + (float)Math.Cos(a) * W * 0.4f, y - H - pw * 1.5f + (float)Math.Sin(a) * pw, pw * 0.45f);
                }

        // particles
        foreach (var p in parts)
        {
            int alpha = (int)(255 * Math.Min(1f, p.Life / (p.Max * 0.5f)));
            if (p.Kind == 2)
                using (var zb = new SolidBrush(Color.FromArgb(alpha, Art.Soft))) g.DrawString("z", zFont, zb, p.X, p.Y);
            else
                using (var pb = new SolidBrush(Color.FromArgb(alpha, p.Kind == 0 ? Art.Heart : Art.Treat)))
                    Art.Sprite(g, pb, p.Kind == 0 ? Art.HEART : Art.STAR, p.X, p.Y, pw * 0.6f);
        }

        // counters and a short how-to
        using (var ib = new SolidBrush(Art.Ink))
            g.DrawString("おやつ " + eaten + "　なでなで " + pets, hud, ib, Px(10), Px(8));
        using (var hb = new SolidBrush(Art.Soft))
        {
            // the longest how-to line that fits the window
            string[] lines = {
                "クリック：ジャンプ　ドラッグ：なげる　ダブルクリック：くるっ　上でマウスを動かす：なでる　空いている所：おやつ　ホイール：大きさ",
                "クリック：ジャンプ　ドラッグ：なげる　ダブルクリック：くるっ　なでる　空いている所：おやつ",
                "クリック：ジャンプ　ドラッグ：なげる　空いている所：おやつ" };
            string h = lines[lines.Length - 1];
            foreach (var l in lines)
                if (g.MeasureString(l, hint).Width <= cw - Px(12)) { h = l; break; }
            var sz = g.MeasureString(h, hint);
            g.DrawString(h, hint, hb, Math.Max(Px(6), (cw - sz.Width) / 2), floor + (ClientSize.Height - floor - sz.Height) / 2);
        }
    }

    // ---------- settings ----------

    void LoadSettings()
    {
        int w = Px(640), h = Px(420), sx = int.MinValue, sy = int.MinValue;
        bool top = false;
        pw = 5 * dpi;
        try
        {
            if (File.Exists(Cfg))
                foreach (var line in File.ReadAllLines(Cfg))
                {
                    var kv = line.Split(new[] { '=' }, 2);
                    if (kv.Length != 2) continue;
                    float n;
                    if (!float.TryParse(kv[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out n)) continue;
                    if (kv[0] == "x") sx = (int)n;
                    else if (kv[0] == "y") sy = (int)n;
                    else if (kv[0] == "w") w = (int)n;
                    else if (kv[0] == "h") h = (int)n;
                    else if (kv[0] == "top") top = n == 1;
                    else if (kv[0] == "pw") pw = Clamp(n, 2.5f * dpi, 10f * dpi);
                }
        }
        catch { }
        var area = Screen.PrimaryScreen.WorkingArea;
        var r = new Rectangle(sx, sy, w, h);
        if (sx == int.MinValue || !Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(r)))
            r = new Rectangle(area.Left + (area.Width - w) / 2, area.Top + (area.Height - h) / 2, w, h);
        Bounds = r;
        TopMost = top;
    }

    void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Dir);
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            File.WriteAllLines(Cfg, new[] {
                "x=" + Left, "y=" + Top, "w=" + Width, "h=" + Height,
                "top=" + (TopMost ? "1" : "0"), "pw=" + pw.ToString(ci) });
        }
        catch { }
    }

    protected override void OnResizeEnd(EventArgs e) { base.OnResizeEnd(e); SaveSettings(); }
    protected override void OnFormClosing(FormClosingEventArgs e) { SaveSettings(); base.OnFormClosing(e); }

    static float Clamp(float v, float lo, float hi) { return v < lo ? lo : v > hi ? hi : v; }
    static float Dist(Point a, Point b) { float dx = a.X - b.X, dy = a.Y - b.Y; return (float)Math.Sqrt(dx * dx + dy * dy); }

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--make-icon") { Art.SaveIco(args[1]); return; }
        SetProcessDPIAware();
        bool created;
        using (var mutex = new Mutex(true, "ClawdPlay.SingleInstance", out created))
        {
            if (!created) return; // already running
            Application.EnableVisualStyles();
            Application.Run(new PlayForm());
        }
    }
}
