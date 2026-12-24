using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

public class MainForm : Form
{
    // Opcoes guardadas como bits no arquivo de configuracao
    const int Programas = 1, Cache = 2, Compactar = 4, FecharBandeja = 8, Avisos = 16, LimparClip = 32, Escuro = 64, Porcento = 128, SoOcioso = 256, Atalho = 512, ModoJogo = 1024, Buscar = 2048;
    const int Padrao = Cache | Escuro | ModoJogo | Buscar;
    const int Pequena = 340, Larga = 700, Alta = 508, X = 360, W = 320;

    int flags = Padrao, minutes; // minutes: limpeza programada; 0 = desligada
    string versaoVista = "";
    readonly List<string> meusJogos = new List<string>();
    readonly bool isAdmin = Mem.IsAdmin();
    readonly string config = Inicio.ArquivoConfig();

    readonly Ring ring = new Ring();
    readonly Pilula pilula = new Pilula();
    readonly Rows stats = new Rows(), procs = new Rows();
    readonly Grafico grafico = new Grafico();
    readonly Label status = new Label();
    readonly Botao main = new Botao(), drop = new Botao(), full = new Botao(), jogosBtn = new Botao(), more = new Botao(), foot = new Botao(), sino = new Botao();
    readonly Chave jogoOn = new Chave(), auto = new Chave();
    readonly Passo freeLimit = new Passo(), standbyMin = new Passo();
    readonly ListBox log = new ListBox();
    readonly NotifyIcon tray = new NotifyIcon();
    readonly ContextMenuStrip menuFuncoes = new ContextMenuStrip(), menuOpcoes = new ContextMenuStrip(), menuJogos = new ContextMenuStrip();
    readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer(), desliza = new System.Windows.Forms.Timer();

    DateTime lastClean = DateTime.MinValue, lastPeriodic = DateTime.Now, lastSearch = DateTime.MinValue;
    bool reading, cleaning, quitting, aberto;
    int ticks, candidato, vezes;
    IntPtr trayHandle;
    Jogo jogo;
    Versao nova;

    public MainForm()
    {
        LoadConfig();
        if (!Has(Escuro)) Tema.Claro();
        Tema.CriarFundo(Tema.E(Larga), Tema.E(Alta));
        Text = "LeveRAM";
        AutoScaleMode = AutoScaleMode.None;
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(Tema.E(Pequena), Tema.E(Alta));
        StartPosition = FormStartPosition.CenterScreen;
        Font = Tema.Fonte("Segoe UI", 9);
        BackColor = Tema.Fundo; ForeColor = Tema.Texto;
        DoubleBuffered = true;
        Icon = MakeIcon();

        MontarPrincipal();
        MontarAvancado();
        MontarMenus();
        MontarBandeja();

        FormClosing += delegate(object o, FormClosingEventArgs e)
        {
            if (quitting || !Has(FecharBandeja) || e.CloseReason != CloseReason.UserClosing) return;
            e.Cancel = true; Hide(); Notify("Continuo aqui, perto do relógio.");
        };
        FormClosed += delegate { timer.Stop(); desliza.Stop(); tray.Dispose(); };
        Resize += delegate { if (WindowState == FormWindowState.Minimized) Hide(); };
        VisibleChanged += delegate { timer.Interval = Visible ? 2000 : 4000; }; // escondido, trabalha menos

        desliza.Interval = 12; desliza.Tick += delegate { Deslizar(); };
        timer.Interval = 2000; timer.Tick += delegate { Tick(); };
        bool hidden = Environment.GetCommandLineArgs().Contains("/bandeja");
        if (hidden) Opacity = 0;
        Shown += delegate
        {
            Tick(); timer.Start(); SetHotkey();
            if (isAdmin) Try(Inicio.AtualizarCopia);
            if (hidden) BeginInvoke((Action)delegate { Hide(); Opacity = 1; });
        };
    }

    // ---------- montagem ----------

    void MontarPrincipal()
    {
        Botao close = new Botao(), min = new Botao();
        Flat(close, "✕", 302, 5, 32, 28, Tema.Fundo); close.Sobre = Tema.Alerta; close.Click += delegate { Close(); };
        Flat(min, "—", 268, 5, 32, 28, Tema.Fundo); min.Click += delegate { WindowState = FormWindowState.Minimized; };
        Flat(sino, "", 234, 5, 32, 28, Tema.Fundo); sino.Sino = true; sino.Novo = versaoVista != Atualizacao.Atual;
        sino.Click += delegate { AbrirNovidades(); };
        close.AccessibleName = "Fechar"; min.AccessibleName = "Minimizar"; sino.AccessibleName = "Novidades e atualizações";

        Put(pilula, 20, 44, 300, 25); MostrarModo();
        Put(ring, 72, 74, 196, 196);
        Put(stats, 30, 278, 280, 88); stats.Cartao = true; stats.Dots = new[] { Tema.Roxo, Tema.Ciano, Tema.Trilho };
        Put(status, 14, 373, 312, 20); status.TextAlign = ContentAlignment.MiddleCenter; status.AutoEllipsis = true;
        Status(isAdmin ? "Pronto para limpar" : "Precisa de permissão de administrador", false);

        Flat(main, isAdmin ? "Deixar leve" : "Liberar acesso", 30, 400, 232, 48, Tema.Roxo);
        main.CorFim = Desenho.Mistura(Tema.Roxo, Tema.Ciano, 0.35); main.Raio = drop.Raio = 13; main.Dir = drop.Esq = false;
        main.Font = Tema.Fonte("Segoe UI Semibold", 12); main.ForeColor = Tema.Fundo;
        main.Click += delegate { if (isAdmin) Clean(flags & 7, "Manual"); else Elevate(); };
        Flat(drop, "▾", 263, 400, 47, 48, main.CorFim); drop.CorFim = Desenho.Mistura(Tema.Roxo, Tema.Ciano, 0.42);
        drop.ForeColor = Tema.Fundo; drop.AccessibleName = "Escolher funções";
        drop.Click += delegate { menuFuncoes.Show(drop, new Point(0, drop.Height)); };

        Flat(foot, "v" + Atualizacao.Atual + "  ·  Alahor Lab", 22, 468, 176, 28, Tema.Fundo); foot.ForeColor = Tema.Fraco;
        foot.Click += delegate { AbrirNovidades(); };
        Flat(more, "Avançado  ›", 214, 468, 104, 28, Tema.Fundo); more.ForeColor = Tema.Ciano;
        more.Click += delegate { ToggleAdvanced(); };
    }

    void MontarAvancado()
    {
        Put(jogoOn, X, 40, W, 26); jogoOn.Text = "Modo jogo"; jogoOn.Checked = Has(ModoJogo);
        AddLabel("Limpa o cache quando um jogo abre e cuida dele depois", X, 67, W);
        Put(auto, X, 90, W, 26); auto.Text = "Limpar sozinho quando faltar memória"; auto.Enabled = isAdmin;
        AddLabel("Memória livre abaixo de", X, 124, 180); Put(freeLimit, X + 190, 120, 130, 27); freeLimit.AccessibleName = "Memória livre abaixo de";
        AddLabel("e cache acima de", X, 155, 180); Put(standbyMin, X + 190, 151, 130, 27); standbyMin.AccessibleName = "Cache acima de";
        Flat(jogosBtn, "Meus jogos  ▾", X, 188, 156, 32, Tema.Painel); jogosBtn.Click += delegate { AbrirMenuJogos(); };
        Flat(full, "Opções  ▾", X + 164, 188, 156, 32, Tema.Painel); full.Click += delegate { menuOpcoes.Show(full, new Point(0, full.Height)); };
        AddLabel("Uso de memória nos últimos minutos", X, 231, W).ForeColor = Tema.Texto;
        Put(grafico, X, 252, W, 56);
        AddLabel("O que mais usa memória", X, 317, W).ForeColor = Tema.Texto;
        Put(procs, X, 338, W, 96);
        Put(log, X, 441, W, 54); log.Font = Tema.Fonte("Segoe UI", 8); log.BorderStyle = BorderStyle.None; log.BackColor = Tema.Fundo; log.ForeColor = Tema.Fraco;
        if (Has(Escuro)) log.HandleCreated += delegate { Mem.SetWindowTheme(log.Handle, "DarkMode_Explorer", null); };

        jogoOn.CheckedChanged += delegate { SetOption(ModoJogo, jogoOn.Checked); if (!jogoOn.Checked) FimDoJogo(); MostrarModo(); };
        auto.CheckedChanged += delegate { SaveConfig(); };
        freeLimit.ValueChanged += delegate { SaveConfig(); };
        standbyMin.ValueChanged += delegate { SaveConfig(); };
    }

    void MontarMenus()
    {
        AddOption(menuFuncoes, "Liberar RAM dos programas (antes do jogo)", Programas);
        AddOption(menuFuncoes, "Esvaziar cache em espera (standby)", Cache);
        AddOption(menuFuncoes, "Compactar RAM (juntar páginas repetidas)", Compactar);

        AddOption(menuOpcoes, "Continuar perto do relógio ao fechar", FecharBandeja);
        AddOption(menuOpcoes, "Mostrar notificações", Avisos);
        AddOption(menuOpcoes, "Limpar área de transferência ao clicar em Deixar leve", LimparClip);
        AddOption(menuOpcoes, "Mostrar % de memória perto do relógio", Porcento);
        AddOption(menuOpcoes, "Limpeza automática só com o processador ocioso", SoOcioso);
        AddOption(menuOpcoes, "Atalho Ctrl+Alt+R para limpar o cache", Atalho);
        AddOption(menuOpcoes, "Avisar quando houver versão nova", Buscar);
        AddOption(menuOpcoes, "Modo escuro", Escuro);
        menuOpcoes.Items.Add(new ToolStripSeparator());
        ToolStripMenuItem every = new ToolStripMenuItem("Limpar o cache de tempos em tempos"); every.Enabled = isAdmin;
        foreach (int n in new[] { 0, 5, 10, 30, 60 })
        {
            int v = n;
            ToolStripMenuItem i = new ToolStripMenuItem(v == 0 ? "Desligado" : "A cada " + v + " minutos");
            i.Click += delegate { SetMinutes(v); };
            every.DropDownItems.Add(i);
            menuOpcoes.Opening += delegate { i.Checked = minutes == v; };
        }
        menuOpcoes.Items.Add(every);
        ToolStripMenuItem boot = new ToolStripMenuItem("Iniciar com o Windows"); boot.Enabled = isAdmin;
        boot.Click += delegate { MudarInicio(!boot.Checked); };
        menuOpcoes.Opening += delegate { boot.Checked = Inicio.Ligado(); };
        menuOpcoes.Items.Add(boot);
        menuOpcoes.Items.Add("Ver o que abre com o Windows", null, delegate { Try(delegate { Process.Start(Path.Combine(Environment.SystemDirectory, "taskmgr.exe"), "/0 /startup"); }); });
        foreach (ToolStripDropDown m in new[] { menuFuncoes, menuOpcoes, menuJogos, every.DropDown }) PintorMenu.Vestir(m);
    }

    void MontarBandeja()
    {
        tray.Icon = Icon; tray.Text = Text; tray.Visible = true;
        ContextMenuStrip m = new ContextMenuStrip(); PintorMenu.Vestir(m); tray.ContextMenuStrip = m;
        m.Items.Add("Abrir", null, delegate { Restore(); });
        m.Items.Add("Limpar agora", null, delegate { if (isAdmin) Clean(flags & 7, "Manual"); else { Restore(); Elevate(); } });
        m.Items.Add("Sair", null, delegate { quitting = true; Close(); });
        tray.DoubleClick += delegate { Restore(); };
    }

    void Put(Control c, int x, int y, int w, int h) { c.SetBounds(Tema.E(x), Tema.E(y), Tema.E(w), Tema.E(h)); Controls.Add(c); if (c is Label) c.BackColor = Color.Transparent; }
    Label AddLabel(string t, int x, int y, int w) { Label l = new Label(); l.Text = t; l.ForeColor = Tema.Fraco; l.Padding = Padding.Empty; Put(l, x - 3, y, w, 20); return l; }
    void Flat(Botao b, string t, int x, int y, int w, int h, Color back)
    {
        b.Text = t; b.Cor = b.CorFim = back; b.Sobre = back == Tema.Fundo ? Tema.Painel : Tema.Trilho;
        b.ForeColor = Tema.Texto; b.Cursor = Cursors.Hand; Put(b, x, y, w, h);
    }

    static Icon MakeIcon()
    {
        using (Bitmap b = Desenho.Logo(32)) return Icon.FromHandle(b.GetHicon());
    }

    // ---------- janela ----------

    protected override CreateParams CreateParams
    {
        get { CreateParams c = base.CreateParams; c.Style |= 0x20000; c.ClassStyle |= 0x20000; return c; } // minimizar pela barra + sombra
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x312) { if (isAdmin) Clean(Cache, "Atalho"); else Status("Libere o acesso de administrador primeiro", false); }
        if (m.Msg == 0x84 && (int)m.Result == 1) // arrastar pela faixa de cima
        {
            long lp = m.LParam.ToInt64();
            if (PointToClient(new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF))).Y < Tema.E(38)) m.Result = (IntPtr)2;
        }
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Tema.ImagemFundo == null) base.OnPaintBackground(e);
        else e.Graphics.DrawImage(Tema.ImagemFundo, new Rectangle(0, 0, Tema.ImagemFundo.Width, Tema.ImagemFundo.Height));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Desenho.Pena(e.Graphics, new RectangleF(Tema.E(11f), Tema.E(9f), Tema.E(20f), Tema.E(20f)));
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;
        TextRenderer.DrawText(e.Graphics, Text, Tema.Fonte("Segoe UI Semibold", 9.5f), new Point(Tema.E(35), Tema.E(10)), Tema.Texto);
        using (Pen p = new Pen(Tema.Trilho))
        {
            e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            if (ClientSize.Width > Tema.E(Pequena)) e.Graphics.DrawLine(p, Tema.E(Pequena), Tema.E(44), Tema.E(Pequena), Tema.E(Alta - 16));
        }
    }

    void ToggleAdvanced()
    {
        aberto = !aberto;
        more.Text = aberto ? "‹  Fechar" : "Avançado  ›";
        if (aberto)
        {
            Rectangle area = Screen.FromControl(this).WorkingArea;
            if (Left < area.Right && Left + Tema.E(Larga) > area.Right) Left = Math.Max(area.Left, area.Right - Tema.E(Larga));
            ticks = 0;
        }
        desliza.Start();
    }

    void Deslizar()
    {
        int alvo = Tema.E(aberto ? Larga : Pequena), falta = alvo - ClientSize.Width;
        int passo = Math.Abs(falta) < 4 ? falta : (int)(falta * 0.28);
        if (passo == 0) passo = falta;
        ClientSize = new Size(ClientSize.Width + passo, ClientSize.Height);
        Invalidate();
        if (ClientSize.Width == alvo) desliza.Stop();
    }

    void Restore() { Show(); WindowState = FormWindowState.Normal; Activate(); }
    void Reabrir() { Try(delegate { Process.Start(Application.ExecutablePath); quitting = true; Close(); }); }
    void Status(string s, bool destaque) { status.Text = s; status.ForeColor = destaque ? Tema.Ciano : Tema.Fraco; }
    void Log(string s) { log.Items.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "  " + s); while (log.Items.Count > 200) log.Items.RemoveAt(200); }
    void Try(Action a) { try { a(); } catch (Exception e) { Log("Erro: " + e.Message); Status(e.Message, false); } }
    void Notify(string s) { if (Has(Avisos) && jogo == null) tray.ShowBalloonTip(3000, Text, s, ToolTipIcon.Info); } // nunca por cima do jogo
    static string Size_(long mb) { return Math.Abs(mb) >= 1024 ? (mb / 1024.0).ToString("0.00") + " GB" : mb + " MB"; }

    void Ui(Action a)
    {
        try { if (IsHandleCreated && !IsDisposed) BeginInvoke(a); }
        catch (InvalidOperationException) { } // janela fechando
    }

    // ---------- opcoes ----------

    bool Has(int f) { return (flags & f) != 0; }

    void AddOption(ContextMenuStrip menu, string text, int f)
    {
        ToolStripMenuItem i = new ToolStripMenuItem(text); i.Checked = Has(f);
        i.Click += delegate { SetOption(f, !Has(f)); i.Checked = Has(f); };
        menu.Items.Add(i);
    }

    void SetOption(int f, bool on)
    {
        if (f == Programas && on && MessageBox.Show(this, "Esta função mexe na memória dos programas abertos e pode causar uma travada curta.\n\nDurante um jogo reconhecido pelo Modo jogo ela não é usada. Ligar?",
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        flags = on ? flags | f : flags & ~f;
        SaveConfig();
        if (f == Porcento && !on) SetTrayIcon(null);
        if (f == Atalho) SetHotkey();
        if (f == Escuro) Reabrir(); // reabre com o outro tema
    }

    void SetMinutes(int n) { minutes = n; lastPeriodic = DateTime.Now; SaveConfig(); }

    void SetHotkey()
    {
        Mem.UnregisterHotKey(Handle, 1);
        if (Has(Atalho) && !Mem.RegisterHotKey(Handle, 1, 0x4003, (uint)Keys.R)) // Ctrl+Alt, sem repetir
            Status("Ctrl+Alt+R já é usado por outro programa", false);
    }

    void MudarInicio(bool ligar)
    {
        if (ligar && MessageBox.Show(this, "O programa será copiado para:\n" + Inicio.Pasta + "\n\nEssa cópia abre junto com o Windows, já como administrador, sem perguntar. Nessa pasta outros programas não conseguem trocar o arquivo.\n\nContinuar?",
            Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Try(delegate
        {
            if (ligar) Inicio.Ligar(config); else Inicio.Desligar();
            Status(ligar ? "Vou abrir junto com o Windows" : "Não abro mais com o Windows", true);
        });
    }

    // Linha 1: opcoes separadas por ";". Linhas seguintes: jogos adicionados pelo usuario.
    void LoadConfig()
    {
        try
        {
            string arquivo = File.Exists(config) ? config : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RespiraPC.cfg"); // nome de antes da 0.5
            if (!File.Exists(arquivo)) return;
            string[] linhas = File.ReadAllLines(arquivo), v = linhas[0].Split(';');
            freeLimit.Value = decimal.Parse(v[1]); standbyMin.Value = decimal.Parse(v[2]); auto.Checked = v[0] == "1";
            if (v.Length > 3) flags = int.Parse(v[3]);
            if (v.Length > 4) minutes = Math.Max(0, int.Parse(v[4]));
            if (v.Length > 5) versaoVista = v[5]; else flags |= ModoJogo | Buscar; // configuracao de antes da 0.4
            meusJogos.AddRange(linhas.Skip(1).Where(l => l.Trim() != "").Take(200));
        }
        catch (Exception) { Log("Configuração inválida; usando os valores padrão."); }
    }

    void SaveConfig()
    {
        Try(delegate
        {
            Directory.CreateDirectory(Path.GetDirectoryName(config));
            string um = string.Join(";", new object[] { auto.Checked ? 1 : 0, (int)freeLimit.Value, (int)standbyMin.Value, flags, minutes, versaoVista });
            File.WriteAllLines(config, new[] { um }.Concat(meusJogos));
        });
    }

    // Numero desenhado no icone perto do relogio; null volta ao icone normal.
    void SetTrayIcon(string number)
    {
        IntPtr old = trayHandle; trayHandle = IntPtr.Zero;
        if (number == null) tray.Icon = Icon;
        else
            using (Bitmap b = new Bitmap(16, 16)) using (Graphics g = Graphics.FromImage(b)) using (Font f = new Font("Segoe UI", 11f, FontStyle.Bold, GraphicsUnit.Pixel))
            {
                g.Clear(Color.FromArgb(17, 19, 28));
                TextRenderer.DrawText(g, number, f, new Rectangle(-2, 0, 20, 16), Color.White, Desenho.Centro | TextFormatFlags.NoPadding);
                trayHandle = b.GetHicon(); tray.Icon = Icon.FromHandle(trayHandle);
            }
        if (old != IntPtr.Zero) Mem.DestroyIcon(old);
    }

    // ---------- atualizacoes ----------

    void AbrirNovidades()
    {
        if (versaoVista != Atualizacao.Atual) { versaoVista = Atualizacao.Atual; SaveConfig(); }
        sino.Novo = false; sino.Invalidate();
        using (Novidades n = new Novidades(nova, Reabrir)) n.ShowDialog(this);
    }

    void ProcurarVersao()
    {
        if (!Has(Buscar) || Atualizacao.Repo == "" || (DateTime.Now - lastSearch).TotalHours < 24) return;
        lastSearch = DateTime.Now;
        ThreadPool.QueueUserWorkItem(delegate
        {
            Versao v = null;
            try { v = Atualizacao.Procurar(); } catch (Exception) { } // sem internet: tenta de novo amanha
            if (v != null) Ui(delegate { MostrarNova(v); });
        });
    }

    void MostrarNova(Versao v)
    {
        nova = v; sino.Novo = true; sino.Invalidate();
        foot.Text = "Atualizar para v" + v.Numero; foot.ForeColor = Tema.Ciano;
        Notify("A versão " + v.Numero + " está disponível.");
    }

    // ---------- modo jogo ----------

    void MostrarModo()
    {
        if (jogo != null) pilula.Mostrar("Jogando: " + jogo.Nome, Tema.Ciano);
        else if (!Has(ModoJogo)) pilula.Mostrar("Modo jogo desligado", Tema.Fraco);
        else if (!isAdmin) pilula.Mostrar("Modo jogo espera a permissão", Tema.Alerta);
        else pilula.Mostrar("Modo jogo pronto", Tema.Roxo);
    }

    void VerJogo()
    {
        if (!Has(ModoJogo)) return;
        if (jogo != null && Jogos.Aberto(jogo.Pid)) return;
        if (jogo != null) FimDoJogo();
        Jogo j = Jogos.Procurar(meusJogos);
        // confirma em duas leituras seguidas, para nao reagir a uma janela que so passou
        if (j == null || j.Pid == Process.GetCurrentProcess().Id) { candidato = 0; return; }
        if (j.Pid != candidato) { candidato = j.Pid; vezes = 1; return; }
        if (++vezes < 2) return;
        ComecoDoJogo(j);
    }

    void ComecoDoJogo(Jogo j)
    {
        jogo = j; candidato = 0; MostrarModo(); Log("Jogo aberto: " + j.Nome);
        if (isAdmin && (DateTime.Now - lastClean).TotalSeconds > 30) Clean(Cache, "Modo jogo");
    }

    void FimDoJogo()
    {
        if (jogo == null) return;
        TimeSpan t = DateTime.Now - jogo.Inicio;
        string s = jogo.Nome + ": " + (int)t.TotalHours + "h" + t.Minutes.ToString("00") + " de jogo, " + jogo.Limpezas + (jogo.Limpezas == 1 ? " limpeza" : " limpezas");
        jogo = null; MostrarModo(); Log(s); Notify(s);
    }

    void AbrirMenuJogos()
    {
        menuJogos.Items.Clear();
        menuJogos.Items.Add("Adicionar jogo...", null, delegate { AdicionarJogo(); });
        menuJogos.Items.Add(new ToolStripSeparator());
        foreach (string c in meusJogos)
        {
            string caminho = c;
            menuJogos.Items.Add("Remover " + Path.GetFileNameWithoutExtension(c), null, delegate { meusJogos.Remove(caminho); SaveConfig(); });
        }
        ToolStripMenuItem info = new ToolStripMenuItem("Steam, Epic, Riot, Xbox e outros já são reconhecidos"); info.Enabled = false;
        menuJogos.Items.Add(info);
        menuJogos.Show(jogosBtn, new Point(0, jogosBtn.Height));
    }

    void AdicionarJogo()
    {
        using (OpenFileDialog d = new OpenFileDialog())
        {
            d.Title = "Escolha o programa do jogo"; d.Filter = "Programas (*.exe)|*.exe";
            if (d.ShowDialog(this) != DialogResult.OK || meusJogos.Contains(d.FileName, StringComparer.OrdinalIgnoreCase)) return;
            meusJogos.Add(d.FileName); SaveConfig(); Status(Path.GetFileNameWithoutExtension(d.FileName) + " adicionado", true);
        }
    }

    // ---------- leitura e limpeza ----------

    void Tick()
    {
        VerJogo();
        ProcurarVersao();
        if (reading) return;
        reading = true;
        bool list = Visible && aberto && ticks++ % 3 == 0; // so com o painel aberto
        ThreadPool.QueueUserWorkItem(delegate
        {
            MemInfo m = null; List<string[]> top = null; string err = null;
            try { m = Mem.Read(); if (list) top = TopPrograms(); }
            catch (Exception e) { err = e.Message; }
            Ui(delegate
            {
                reading = false;
                if (err != null) { Status("Não consegui ler a memória: " + err, false); return; }
                Mostrar(m, top);
                Decidir(m, Mem.CpuBusy());
            });
        });
    }

    void Mostrar(MemInfo m, List<string[]> top)
    {
        int pct = (int)Math.Round(100.0 * (m.TotalMB - m.AvailableMB) / m.TotalMB);
        ring.Mostrar(m); grafico.Somar(pct);
        stats.Items = new List<string[]> {
            new[] { "Em uso", Size_(m.TotalMB - m.AvailableMB) }, new[] { "Cache em espera", Size_(m.StandbyMB) }, new[] { "Livre", Size_(m.FreeMB) } };
        stats.Invalidate();
        if (top != null) { procs.Items = top; procs.Invalidate(); }
        tray.Text = Text + ": " + pct + "% em uso";
        if (Has(Porcento)) SetTrayIcon(Math.Min(99, pct).ToString());
    }

    void Decidir(MemInfo m, int cpu)
    {
        if (!isAdmin || cleaning) return;
        bool falta = Mem.ShouldClean(m, (long)freeLimit.Value, (long)standbyMin.Value) && (DateTime.Now - lastClean).TotalSeconds >= 60;
        if (jogo != null) // no jogo, so quando falta memoria de verdade; a limpeza programada espera
        {
            lastPeriodic = DateTime.Now;
            if (falta) Clean(Cache, "Modo jogo");
        }
        else if (minutes > 0 && (DateTime.Now - lastPeriodic).TotalMinutes >= minutes) { lastPeriodic = DateTime.Now; Clean(Cache, "Programada"); }
        else if (auto.Checked && falta && (!Has(SoOcioso) || cpu < 20)) Clean(Cache, "Automática");
    }

    static List<string[]> TopPrograms()
    {
        Dictionary<string, long> d = new Dictionary<string, long>();
        foreach (Process p in Process.GetProcesses())
            using (p)
                try { long v; d.TryGetValue(p.ProcessName, out v); d[p.ProcessName] = v + p.PrivateMemorySize64; }
                catch { }
        long maior = Math.Max(1, d.Values.Max());
        return d.OrderByDescending(x => x.Value).Take(4).Select(x => new[] { x.Key, Size_(x.Value >> 20), (100 * x.Value / maior).ToString() }).ToList();
    }

    // Com o cache esvaziado o que cresce e a memoria livre; sem isso, a disponivel.
    static long Gain(MemInfo m, int what) { return (what & Cache) != 0 ? m.FreeMB : m.AvailableMB; }

    void Clean(int what, string origin)
    {
        if (cleaning) return;
        if (what == 0) { Status("Escolha uma função na setinha ▾", false); return; }
        if (jogo != null) { what = Cache; jogo.Limpezas++; } // nunca mexe nos programas durante o jogo
        if (origin == "Manual" && Has(LimparClip)) Try(delegate { Clipboard.Clear(); });
        string kind = (what & Cache) != 0 ? "livre" : "disponível";
        cleaning = true; lastClean = DateTime.Now;
        main.Enabled = false; Status("Limpando...", false); ring.Respirar(true);
        ThreadPool.QueueUserWorkItem(delegate
        {
            string msg, brief; long before = 0; bool ok = false;
            try
            {
                before = Gain(Mem.Read(), what);
                string extra = "";
                if ((what & Programas) != 0) { Mem.TrimPrograms(); Thread.Sleep(500); }
                if ((what & Compactar) != 0) extra = ", " + Size_(Mem.Combine()) + " compactados";
                if ((what & Cache) != 0) Mem.PurgeStandby();
                Thread.Sleep(500);
                long after = Gain(Mem.Read(), what);
                msg = origin + ": " + Size_(before) + " → " + Size_(after) + " " + kind + extra;
                brief = "Liberou " + Size_(Math.Max(0, after - before)) + " às " + DateTime.Now.ToString("HH:mm:ss");
                ok = true;
            }
            catch (Exception e) { msg = origin + ": falhou. " + e.Message; brief = "A limpeza falhou: " + e.Message; }
            Ui(delegate { cleaning = false; main.Enabled = true; ring.Respirar(false); Status(brief, ok); Notify(brief); Log(msg); });
            if (!ok) return;
            // Mostra se o ganho durou, em vez de so exibir o numero do momento da limpeza.
            Thread.Sleep(30000);
            try { long later = Gain(Mem.Read(), what); Ui(delegate { Log("30 s depois: " + Size_(later) + " " + kind); }); }
            catch { }
        });
    }

    void Elevate()
    {
        try
        {
            ProcessStartInfo i = new ProcessStartInfo(Application.ExecutablePath);
            i.Verb = "runas"; i.UseShellExecute = true;
            Process.Start(i); quitting = true; Close();
        }
        catch (System.ComponentModel.Win32Exception) { Status("Permissão não concedida", false); }
    }
}
