using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

static class Tema
{
    public static Color Fundo = Color.FromArgb(14, 15, 24), Painel = Color.FromArgb(27, 30, 46), Trilho = Color.FromArgb(52, 58, 84);
    public static Color Texto = Color.FromArgb(238, 240, 250), Fraco = Color.FromArgb(156, 163, 190);
    public static Color Roxo = Color.FromArgb(139, 124, 255), Roxo2 = Color.FromArgb(204, 120, 255), Ciano = Color.FromArgb(56, 214, 232), Ciano2 = Color.FromArgb(84, 150, 255);
    public static Color Alerta = Color.FromArgb(255, 92, 122);
    public static float K = 1; // escala do Windows (1,25 = 125%)
    public static Bitmap ImagemFundo;
    static readonly Dictionary<string, Font> fontes = new Dictionary<string, Font>();

    public static void Claro()
    {
        Fundo = Color.FromArgb(246, 247, 252); Painel = Color.FromArgb(228, 231, 242); Trilho = Color.FromArgb(200, 205, 222);
        Texto = Color.FromArgb(28, 30, 44); Fraco = Color.FromArgb(88, 94, 118);
        Roxo = Color.FromArgb(104, 88, 228); Roxo2 = Color.FromArgb(150, 72, 214); Ciano = Color.FromArgb(0, 118, 138); Ciano2 = Color.FromArgb(40, 104, 214);
        Alerta = Color.FromArgb(206, 40, 76);
    }

    public static void LerEscala() { using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) K = g.DpiX / 96f; }
    public static int E(int v) { return (int)Math.Round(v * K); }
    public static float E(float v) { return v * K; }

    // Fontes em pixels ja na escala certa; ficam guardadas para nao recriar a cada desenho.
    public static Font Fonte(string nome, float pt)
    {
        string c = nome + pt + "x" + K; Font f;
        if (!fontes.TryGetValue(c, out f)) fontes[c] = f = new Font(nome, pt * 96 / 72 * K, FontStyle.Regular, GraphicsUnit.Pixel);
        return f;
    }

    // Fundo da janela com brilhos suaves atras do anel e do botao.
    public static void CriarFundo(int w, int h)
    {
        if (ImagemFundo != null) ImagemFundo.Dispose();
        ImagemFundo = new Bitmap(w, h);
        using (Graphics g = Graphics.FromImage(ImagemFundo))
        {
            g.Clear(Fundo);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            Brilho(g, new RectangleF(E(-20f), E(-10f), E(300f), E(340f)), Color.FromArgb(46, Roxo));
            Brilho(g, new RectangleF(E(100f), E(60f), E(236f), E(280f)), Color.FromArgb(30, Ciano));
            Brilho(g, new RectangleF(E(30f), E(410f), E(280f), E(62f)), Color.FromArgb(90, Roxo));
        }
    }

    static void Brilho(Graphics g, RectangleF r, Color c)
    {
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddEllipse(r);
            using (PathGradientBrush b = new PathGradientBrush(p)) { b.CenterColor = c; b.SurroundColors = new[] { Color.FromArgb(0, c) }; g.FillPath(b, p); }
        }
    }
}

static class Desenho
{
    public const TextFormatFlags Centro = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter;

    public static Color Mistura(Color a, Color b, double t)
    {
        t = Math.Max(0, Math.Min(1, t));
        return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }

    // Pinta atras do controle o mesmo pedaco do fundo da janela.
    public static void Fundo(Graphics g, Control c)
    {
        if (Tema.ImagemFundo == null || !(c.Parent is MainForm)) { g.Clear(Tema.Fundo); return; }
        g.DrawImage(Tema.ImagemFundo, new Rectangle(-c.Left, -c.Top, Tema.ImagemFundo.Width, Tema.ImagemFundo.Height));
    }

    // Retangulo com cantos redondos; esq/dir dizem quais lados arredondar.
    public static GraphicsPath Redondo(RectangleF r, float raio, bool esq, bool dir)
    {
        GraphicsPath p = new GraphicsPath();
        float d = Math.Min(raio * 2, Math.Min(r.Width, r.Height));
        if (esq) p.AddArc(r.X, r.Y, d, d, 180, 90); else p.AddLine(r.X, r.Y, r.X, r.Y);
        if (dir) { p.AddArc(r.Right - d, r.Y, d, d, 270, 90); p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); }
        else p.AddLine(r.Right, r.Y, r.Right, r.Bottom);
        if (esq) p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); else p.AddLine(r.X, r.Bottom, r.X, r.Bottom);
        p.CloseFigure();
        return p;
    }

    public static void Caixa(Graphics g, RectangleF r, float raio, Color c)
    {
        using (GraphicsPath p = Redondo(r, raio, true, true)) using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
    }

    // Logo: uma pena de duas cores, desenhada numa grade de 100 x 100.
    public static void Pena(Graphics g, RectangleF r)
    {
        GraphicsState antes = g.Save();
        g.TranslateTransform(r.X, r.Y); g.ScaleTransform(r.Width / 100f, r.Height / 100f);
        PointF pe = new PointF(27, 76), ponta = new PointF(92, 6), c1 = new PointF(42, 56), c2 = new PointF(62, 30);
        using (GraphicsPath cima = new GraphicsPath()) using (GraphicsPath baixo = new GraphicsPath())
        using (GraphicsPath haste = new GraphicsPath())
        {
            cima.AddBezier(pe, new PointF(14, 48), new PointF(38, 10), ponta);
            cima.AddBezier(ponta, c2, c1, pe);
            cima.CloseFigure();
            baixo.AddBezier(pe, c1, c2, ponta);
            baixo.AddBezier(ponta, new PointF(96, 28), new PointF(90, 44), new PointF(81, 54));
            baixo.AddLine(81, 54, 66, 57); baixo.AddLine(66, 57, 74, 62);             // primeiro corte da pena
            baixo.AddBezier(new PointF(74, 62), new PointF(68, 68), new PointF(62, 72), new PointF(56, 74));
            baixo.AddLine(56, 74, 45, 72); baixo.AddLine(45, 72, 49, 77);             // segundo corte
            baixo.AddBezier(new PointF(49, 77), new PointF(41, 79), new PointF(34, 79), pe);
            baixo.CloseFigure();
            using (LinearGradientBrush b = new LinearGradientBrush(new PointF(20, 80), new PointF(95, 5), Tema.Roxo, Tema.Roxo2)) g.FillPath(b, cima);
            using (LinearGradientBrush b = new LinearGradientBrush(new PointF(25, 80), new PointF(95, 5), Tema.Ciano, Tema.Ciano2)) g.FillPath(b, baixo);
            haste.AddLine(9, 95, pe.X, pe.Y); haste.AddBezier(pe, c1, new PointF(56, 38), new PointF(74, 24));
            using (Pen p = new Pen(Tema.Texto, 5)) { p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round; g.DrawPath(p, haste); }
        }
        g.Restore(antes);
    }

    public static Bitmap Logo(int lado)
    {
        Bitmap b = new Bitmap(lado, lado);
        using (Graphics g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; Pena(g, new RectangleF(0, 0, lado, lado)); }
        return b;
    }

    public static void Cartao(Graphics g, int w, int h)
    {
        RectangleF r = new RectangleF(0.5f, 0.5f, w - 2, h - 2);
        using (GraphicsPath p = Redondo(r, Tema.E(10f), true, true))
        using (SolidBrush b = new SolidBrush(Tema.Painel)) using (Pen l = new Pen(Mistura(Tema.Painel, Tema.Trilho, 0.6))) { g.FillPath(b, p); g.DrawPath(l, p); }
    }
}

// Base dos controles desenhados aqui.
abstract class Desenhado : Control
{
    protected Desenhado() { SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Desenho.Fundo(e.Graphics, this);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        Pintar(e.Graphics);
    }
    protected abstract void Pintar(Graphics g);
}

// Anel com tres partes: em uso, cache e livre. A animacao so roda enquanto algo muda, para nao gastar CPU.
class Ring : Desenhado
{
    public float Uso, Cache;  // graus mostrados agora
    float usoAlvo, cacheAlvo; // graus para onde a animacao vai
    bool temDados;
    public double Fase;
    public bool Respirando;
    readonly Timer anima = new Timer();

    public Ring()
    {
        anima.Interval = 25;
        anima.Tick += delegate
        {
            Uso += (usoAlvo - Uso) * 0.14f; Cache += (cacheAlvo - Cache) * 0.14f;
            if (Respirando || Fase > 0) Fase += 0.02;
            if (Fase >= 1) Fase = Respirando ? Fase - 1 : 0;
            if (Math.Abs(usoAlvo - Uso) + Math.Abs(cacheAlvo - Cache) < 0.4f) { Uso = usoAlvo; Cache = cacheAlvo; if (!Respirando && Fase == 0) anima.Stop(); }
            Invalidate();
        };
    }

    protected override void Dispose(bool d) { if (d) anima.Dispose(); base.Dispose(d); }

    public void Respirar(bool sim) { Respirando = sim; if (sim && Visible) anima.Start(); }

    public void Mostrar(MemInfo m)
    {
        if (m.TotalMB <= 0) return;
        usoAlvo = 360f * (m.TotalMB - m.AvailableMB) / m.TotalMB;
        cacheAlvo = Math.Min(360f - usoAlvo, 360f * m.StandbyMB / m.TotalMB);
        temDados = true;
        if (Visible) anima.Start(); else { Uso = usoAlvo; Cache = cacheAlvo; Fase = 0; anima.Stop(); }
    }

    static void Ponto(Graphics g, RectangleF r, float graus, float d, Color c)
    {
        double a = (graus - 90) * Math.PI / 180; float raio = r.Width / 2;
        using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, r.X + raio + (float)Math.Cos(a) * raio - d / 2, r.Y + raio + (float)Math.Sin(a) * raio - d / 2, d, d);
    }

    // Fatia em degrade com pontas redondas. Fatias pequenas viram bolinha: arcos minusculos fazem o GDI+ falhar com "Memória insuficiente".
    static void Fatia(Graphics g, RectangleF r, float inicio, float graus, float w, Color a, Color b)
    {
        if (graus < 1) return;
        float ponta = (float)(w / r.Width * 180 / Math.PI) + 1.5f, meio = graus - 2 * ponta;
        if (meio < 2) { Ponto(g, r, inicio + graus / 2, Math.Max(3, w * graus / (2 * ponta + 2)), a); return; }
        float de = inicio + ponta; int n = (int)Math.Ceiling(meio / 5); float passo = meio / n;
        Ponto(g, r, de, w, a); Ponto(g, r, de + meio, w, b);
        for (int i = 0; i < n; i++)
            using (Pen p = new Pen(Desenho.Mistura(a, b, (i + 0.5) / n), w))
                g.DrawArc(p, r, de + i * passo - 90, i == n - 1 ? passo : passo + 0.7f);
    }

    protected override void Pintar(Graphics g)
    {
        float cx = Width / 2f, cy = Height / 2f, raio = Width / 2f - Tema.E(20f);
        float w = Tema.E(12f) + (float)Math.Sin(Fase * 2 * Math.PI) * Tema.E(2f);
        // marcas em volta, como num painel de carro
        using (Pen p = new Pen(Tema.Trilho, Tema.E(1.4f)))
            for (int i = 0; i < 60; i++)
            {
                double a = i * Math.PI / 30; float r1 = raio + Tema.E(12f), r2 = r1 + Tema.E(i % 5 == 0 ? 6f : 3f);
                g.DrawLine(p, cx + (float)Math.Cos(a) * r1, cy + (float)Math.Sin(a) * r1, cx + (float)Math.Cos(a) * r2, cy + (float)Math.Sin(a) * r2);
            }
        // ondas durante a limpeza
        if (Fase > 0)
            for (int i = 0; i < 2; i++)
            {
                double t = (Fase + i * 0.5) % 1; float o = Tema.E(20f) + (raio - Tema.E(26f)) * (float)t;
                using (Pen p = new Pen(Color.FromArgb((int)(110 * (1 - t)), Tema.Ciano), Tema.E(2f))) g.DrawEllipse(p, cx - o, cy - o, 2 * o, 2 * o);
            }
        RectangleF r = new RectangleF(cx - raio, cy - raio, 2 * raio, 2 * raio);
        using (Pen p = new Pen(Tema.Painel, Tema.E(12f))) g.DrawEllipse(p, r);
        Fatia(g, r, Uso, Cache, w, Tema.Ciano, Tema.Ciano2);
        Fatia(g, r, 0, Uso, w, Tema.Roxo, Tema.Roxo2);
        string pct = temDados ? Math.Round(Uso / 3.6f) + "%" : "--";
        TextRenderer.DrawText(g, pct, Tema.Fonte("Segoe UI Light", 33), new Rectangle(0, Height / 2 - Tema.E(40), Width, Tema.E(58)), Tema.Texto, Desenho.Centro);
        TextRenderer.DrawText(g, "em uso", Tema.Fonte("Segoe UI", 9), new Rectangle(0, Height / 2 + Tema.E(17), Width, Tema.E(20)), Tema.Fraco, Desenho.Centro);
    }
}

// Botao redondo com degrade e transicao suave. A borda so aparece ao navegar pelo teclado.
class Botao : Button
{
    public Color Cor, CorFim, Sobre;
    public bool Esq = true, Dir = true, Sino, Novo;
    public float Raio = 8;
    bool mouse, baixo; float brilho;
    readonly Timer anima = new Timer();

    public Botao()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        anima.Interval = 15;
        anima.Tick += delegate { brilho += mouse ? 0.14f : -0.14f; if (brilho <= 0 || brilho >= 1) { brilho = mouse ? 1 : 0; anima.Stop(); } Invalidate(); };
    }
    protected override void Dispose(bool d) { if (d) anima.Dispose(); base.Dispose(d); }
    protected override void OnMouseEnter(EventArgs e) { mouse = true; anima.Start(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { mouse = baixo = false; anima.Start(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { baixo = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { baixo = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        Desenho.Fundo(g, this);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        bool grad = Cor != CorFim, liso = Cor == Tema.Fundo; Color a = Cor, b = CorFim, t = ForeColor;
        if (!Enabled) { a = b = Tema.Painel; t = Tema.Fraco; liso = false; }
        else
        {
            a = Desenho.Mistura(a, grad ? Color.White : Sobre, grad ? brilho * 0.14 : brilho); b = Desenho.Mistura(b, grad ? Color.White : Sobre, grad ? brilho * 0.14 : brilho);
            if (baixo) { a = Desenho.Mistura(a, Color.Black, 0.12); b = Desenho.Mistura(b, Color.Black, 0.12); }
        }
        RectangleF r = new RectangleF(0, 0, Width - 1, Height - 1);
        using (GraphicsPath p = Desenho.Redondo(r, Tema.E(Raio), Esq, Dir))
        {
            // botao sem cor propria so aparece quando o mouse passa
            int alfa = liso ? (int)(255 * brilho) : 255;
            using (LinearGradientBrush br = new LinearGradientBrush(new RectangleF(-1, -1, Width + 2, Height + 2), Color.FromArgb(alfa, a), Color.FromArgb(alfa, b), 0f)) g.FillPath(br, p);
            if (Focused && ShowFocusCues) using (Pen f = new Pen(Tema.Texto)) g.DrawPath(f, p);
        }
        if (Sino) DesenharSino(g, t); else TextRenderer.DrawText(g, Text, Font, ClientRectangle, t, Desenho.Centro);
    }

    void DesenharSino(Graphics g, Color c)
    {
        float x = Width / 2f, y = Height / 2f; Func<float, float> k = Tema.E;
        using (Pen p = new Pen(c, k(1.5f)))
        {
            p.StartCap = p.EndCap = LineCap.Round; p.LineJoin = LineJoin.Round;
            using (GraphicsPath s = new GraphicsPath())
            {
                s.AddLine(x - k(6.5f), y + k(3.5f), x - k(4.5f), y + k(1f));
                s.AddLine(x - k(4.5f), y + k(1f), x - k(4.5f), y - k(2f));
                s.AddArc(x - k(4.5f), y - k(6.5f), k(9f), k(9f), 180, 180);
                s.AddLine(x + k(4.5f), y - k(2f), x + k(4.5f), y + k(1f));
                s.AddLine(x + k(4.5f), y + k(1f), x + k(6.5f), y + k(3.5f));
                s.CloseFigure();
                g.DrawPath(p, s);
            }
            g.DrawArc(p, x - k(2f), y + k(3.5f), k(4f), k(3.5f), 10, 160);
        }
        if (Novo) using (SolidBrush b = new SolidBrush(Tema.Alerta)) g.FillEllipse(b, x + k(2.5f), y - k(8.5f), k(7f), k(7f));
    }
}

// Etiqueta arredondada com bolinha de estado.
class Pilula : Desenhado
{
    public Color Cor = Color.Gray;
    public void Mostrar(string t, Color c) { if (Text == t && Cor == c) return; Text = t; Cor = c; Invalidate(); }
    protected override void Pintar(Graphics g)
    {
        int largura = Math.Min(Width - 1, TextRenderer.MeasureText(Text, Font).Width + Tema.E(30)), x = (Width - largura) / 2;
        Desenho.Caixa(g, new RectangleF(x, 0, largura, Height - 1), Height / 2f, Tema.Painel);
        using (SolidBrush b = new SolidBrush(Cor)) g.FillEllipse(b, x + Tema.E(11f), Height / 2f - Tema.E(4f), Tema.E(7f), Tema.E(7f));
        TextRenderer.DrawText(g, Text, Font, new Rectangle(x + Tema.E(20), 0, largura - Tema.E(24), Height - 1), Tema.Texto, Desenho.Centro | TextFormatFlags.EndEllipsis);
    }
}

// Caixa de marcar desenhada como interruptor, com movimento.
class Chave : CheckBox
{
    float pos; readonly Timer anima = new Timer();
    public Chave()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true); AutoSize = false; Cursor = Cursors.Hand;
        anima.Interval = 15;
        anima.Tick += delegate { pos += Checked ? 0.16f : -0.16f; if (pos <= 0 || pos >= 1) { pos = Checked ? 1 : 0; anima.Stop(); } Invalidate(); };
    }
    protected override void Dispose(bool d) { if (d) anima.Dispose(); base.Dispose(d); }
    protected override void OnCheckedChanged(EventArgs e) { anima.Start(); base.OnCheckedChanged(e); }
    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics; Desenho.Fundo(g, this); g.SmoothingMode = SmoothingMode.AntiAlias;
        float h = Tema.E(19f), w = Tema.E(37f); RectangleF r = new RectangleF(Width - w - 1, (Height - h) / 2f, w, h);
        Desenho.Caixa(g, r, h / 2, Enabled ? Desenho.Mistura(Tema.Trilho, Tema.Roxo, pos) : Tema.Trilho);
        using (SolidBrush b = new SolidBrush(Enabled ? Color.White : Tema.Fraco)) g.FillEllipse(b, r.X + Tema.E(3f) + (w - h) * pos, r.Y + Tema.E(3f), h - Tema.E(6f), h - Tema.E(6f));
        TextRenderer.DrawText(g, Text, Font, new Rectangle(0, 0, Width - Tema.E(44), Height), Enabled ? Tema.Texto : Tema.Fraco, TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, ClientRectangle);
    }
}

// Valor em MB com botoes de menos e mais. A roda do mouse e as setas tambem mudam.
class Passo : Desenhado
{
    public const decimal Minimo = 256, Maximo = 262144, Salto = 256;
    decimal valor = 1024;
    public event EventHandler ValueChanged;
    public decimal Value
    {
        get { return valor; }
        set
        {
            decimal v = Math.Max(Minimo, Math.Min(Maximo, value));
            if (v == valor) return;
            valor = v; Invalidate();
            if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
        }
    }

    public Passo() { SetStyle(ControlStyles.Selectable, true); TabStop = true; Cursor = Cursors.Hand; }
    protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
    protected override void OnKeyDown(KeyEventArgs e) { if (e.KeyCode == Keys.Up) Value += Salto; if (e.KeyCode == Keys.Down) Value -= Salto; base.OnKeyDown(e); }
    protected override void OnMouseWheel(MouseEventArgs e) { if (Focused) Value += e.Delta > 0 ? Salto : -Salto; base.OnMouseWheel(e); }
    protected override void OnMouseDown(MouseEventArgs e) { Focus(); if (e.X < Tema.E(30)) Value -= Salto; else if (e.X > Width - Tema.E(30)) Value += Salto; base.OnMouseDown(e); }
    protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
    protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

    protected override void Pintar(Graphics g)
    {
        int b = Tema.E(30);
        Desenho.Caixa(g, new RectangleF(0, 0, Width - 1, Height - 1), Tema.E(7f), Focused ? Tema.Trilho : Tema.Painel);
        TextRenderer.DrawText(g, "−", Font, new Rectangle(0, 0, b, Height), Tema.Texto, Desenho.Centro);
        TextRenderer.DrawText(g, "+", Font, new Rectangle(Width - b, 0, b, Height), Tema.Texto, Desenho.Centro);
        TextRenderer.DrawText(g, (valor / 1024).ToString("0.00") + " GB", Font, new Rectangle(b, 0, Width - 2 * b, Height), Tema.Texto, Desenho.Centro);
    }
}

// Linhas "nome ... valor", com bolinha colorida ou barra de proporcao (3o item, de 0 a 100).
class Rows : Desenhado
{
    public List<string[]> Items = new List<string[]>();
    public Color[] Dots;
    public bool Cartao;

    protected override void Pintar(Graphics g)
    {
        int lado = Cartao ? Tema.E(14) : 0, topo = Cartao ? Tema.E(8) : 0, alt = Tema.E(24), val = Tema.E(90);
        if (Cartao) Desenho.Cartao(g, Width, Height);
        for (int i = 0; i < Items.Count; i++)
        {
            int y = topo + i * alt, x = lado; bool barra = Items[i].Length > 2;
            if (Dots != null) { using (SolidBrush b = new SolidBrush(Dots[i])) g.FillEllipse(b, x, y + alt / 2f - Tema.E(4.5f), Tema.E(9f), Tema.E(9f)); x += Tema.E(17); }
            int h = barra ? alt - Tema.E(5) : alt;
            TextRenderer.DrawText(g, Items[i][0], Font, new Rectangle(x, y, Width - lado - val - x, h), Tema.Fraco, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
            TextRenderer.DrawText(g, Items[i][1], Font, new Rectangle(Width - lado - val, y, val, h), Tema.Texto, TextFormatFlags.VerticalCenter | TextFormatFlags.Right | TextFormatFlags.NoPadding);
            if (!barra) continue;
            float bh = Tema.E(3f), w = Math.Max(bh, (Width - 1) * int.Parse(Items[i][2]) / 100f), by = y + alt - Tema.E(5f);
            Desenho.Caixa(g, new RectangleF(0, by, Width - 1, bh), bh / 2, Tema.Painel);
            Desenho.Caixa(g, new RectangleF(0, by, w, bh), bh / 2, Tema.Roxo);
        }
    }
}

// Uso de memoria nos ultimos minutos.
class Grafico : Desenhado
{
    const int Maximo = 90;
    readonly List<float> pontos = new List<float>();
    public void Somar(float pct) { pontos.Add(pct); if (pontos.Count > Maximo) pontos.RemoveAt(0); if (Visible) Invalidate(); }

    protected override void Pintar(Graphics g)
    {
        Desenho.Cartao(g, Width, Height);
        if (pontos.Count < 2) return;
        float m = Tema.E(8f), w = Width - 2 * m, h = Height - 2 * m;
        PointF[] p = new PointF[pontos.Count];
        for (int i = 0; i < p.Length; i++) p[i] = new PointF(m + w * (Maximo - p.Length + i) / (Maximo - 1), m + h * (1 - pontos[i] / 100f));
        using (GraphicsPath a = new GraphicsPath())
        {
            a.AddLines(p); a.AddLine(p[p.Length - 1].X, m + h, p[0].X, m + h); a.CloseFigure();
            using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(0, m - 1, Width, h + 2), Color.FromArgb(120, Tema.Roxo), Color.FromArgb(8, Tema.Roxo), 90f)) g.FillPath(b, a);
        }
        using (Pen l = new Pen(Tema.Roxo, Tema.E(1.8f))) { l.LineJoin = LineJoin.Round; g.DrawLines(l, p); }
        using (SolidBrush b = new SolidBrush(Tema.Texto)) g.FillEllipse(b, p[p.Length - 1].X - Tema.E(2.5f), p[p.Length - 1].Y - Tema.E(2.5f), Tema.E(5f), Tema.E(5f));
    }
}

// Menus nas cores do tema.
class CoresMenu : ProfessionalColorTable
{
    public override Color ToolStripDropDownBackground { get { return Tema.Painel; } }
    public override Color ImageMarginGradientBegin { get { return Tema.Painel; } }
    public override Color ImageMarginGradientMiddle { get { return Tema.Painel; } }
    public override Color ImageMarginGradientEnd { get { return Tema.Painel; } }
    public override Color SeparatorDark { get { return Tema.Trilho; } }
    public override Color SeparatorLight { get { return Tema.Painel; } }
    public override Color MenuBorder { get { return Tema.Trilho; } }
    public override Color MenuItemBorder { get { return Tema.Trilho; } }
    public override Color MenuItemSelected { get { return Tema.Trilho; } }
    public override Color MenuItemSelectedGradientBegin { get { return Tema.Trilho; } }
    public override Color MenuItemSelectedGradientEnd { get { return Tema.Trilho; } }
}

class PintorMenu : ToolStripProfessionalRenderer
{
    public PintorMenu() : base(new CoresMenu()) { RoundedEdges = false; }
    public static void Vestir(ToolStripDropDown m) { m.Renderer = new PintorMenu(); m.Font = Tema.Fonte("Segoe UI", 9); m.ImageScalingSize = new Size(Tema.E(16), Tema.E(16)); }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = e.Item.Enabled ? Tema.Texto : Tema.Fraco; base.OnRenderItemText(e); }
    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Tema.Fraco; base.OnRenderArrow(e); }
    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        Rectangle r = e.ImageRectangle;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (Pen p = new Pen(Tema.Ciano, Tema.E(2f)))
            e.Graphics.DrawLines(p, new[] { new PointF(r.X + r.Width * 0.2f, r.Y + r.Height * 0.5f), new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.72f), new PointF(r.X + r.Width * 0.8f, r.Y + r.Height * 0.28f) });
    }
}
