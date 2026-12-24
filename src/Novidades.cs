using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

// Janela do sininho: notas da versao e botao de atualizar.
class Novidades : Form
{
    readonly string titulo;
    public Novidades(Versao nova, Action reabrir)
    {
        titulo = nova == null ? "Novidades" : "Versão " + nova.Numero + " disponível";
        Text = titulo; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; KeyPreview = true;
        StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(Tema.E(380), Tema.E(400));
        BackColor = Tema.Fundo; ForeColor = Tema.Texto; Font = Tema.Fonte("Segoe UI", 9); DoubleBuffered = true;
        KeyDown += delegate(object o, KeyEventArgs e) { if (e.KeyCode == Keys.Escape) Close(); };

        // Texto puro: notas vindas da internet nunca sao interpretadas como formatacao.
        RichTextBox notas = new RichTextBox();
        notas.ReadOnly = true; notas.DetectUrls = false; notas.BorderStyle = BorderStyle.None; notas.TabStop = false;
        notas.BackColor = Tema.Fundo; notas.ForeColor = Tema.Texto;
        notas.Text = Limpar(nova == null ? Atualizacao.NotasAtuais() : nova.Notas);
        notas.SetBounds(Tema.E(22), Tema.E(58), Tema.E(344), Tema.E(248)); Controls.Add(notas);
        if (Tema.Fundo.GetBrightness() < 0.5f) notas.HandleCreated += delegate { Mem.SetWindowTheme(notas.Handle, "DarkMode_Explorer", null); };

        Label aviso = new Label(); aviso.ForeColor = Tema.Fraco; aviso.TextAlign = ContentAlignment.MiddleCenter; aviso.AutoEllipsis = true;
        aviso.Text = nova != null ? "Você está usando a " + Atualizacao.Atual : Atualizacao.Repo == "" ? "Atualizações chegam quando o projeto for publicado" : "Você já tem a versão mais nova que encontrei";
        aviso.SetBounds(Tema.E(14), Tema.E(314), Tema.E(352), Tema.E(20)); Controls.Add(aviso);

        Botao fechar = new Botao(); fechar.Text = nova == null ? "Fechar" : "Depois"; fechar.Cor = fechar.CorFim = Tema.Painel; fechar.Sobre = Tema.Trilho; fechar.ForeColor = Tema.Texto; fechar.Raio = 10;
        fechar.SetBounds(Tema.E(22), Tema.E(344), Tema.E(nova == null ? 336 : 110), Tema.E(38)); fechar.Click += delegate { Close(); }; Controls.Add(fechar);
        if (nova == null) return;

        Botao atualizar = new Botao(); atualizar.Text = "Atualizar agora"; atualizar.Cor = Tema.Roxo; atualizar.CorFim = Desenho.Mistura(Tema.Roxo, Tema.Ciano, 0.35); atualizar.ForeColor = Tema.Fundo; atualizar.Raio = 10;
        atualizar.SetBounds(Tema.E(142), Tema.E(344), Tema.E(216), Tema.E(38)); Controls.Add(atualizar);
        atualizar.Click += delegate
        {
            atualizar.Enabled = fechar.Enabled = false; aviso.Text = "Baixando e conferindo...";
            ThreadPool.QueueUserWorkItem(delegate
            {
                string erro = null;
                try { Atualizacao.Instalar(nova); } catch (Exception e) { erro = e.Message; }
                try
                {
                    BeginInvoke((Action)delegate
                    {
                        if (erro == null) { Close(); reabrir(); return; }
                        aviso.Text = erro; atualizar.Enabled = fechar.Enabled = true;
                    });
                }
                catch (InvalidOperationException) { } // janela ja fechada
            });
        };
    }

    // Tira as marcas de Markdown mais comuns para ler melhor.
    public static string Limpar(string s)
    {
        s = System.Text.RegularExpressions.Regex.Replace(s.Replace("\r\n", "\n"), @"(?m)^#+\s*", "");
        s = System.Text.RegularExpressions.Regex.Replace(s, @"(?m)^[-*] ", "•  ");
        return s.Replace("**", "").Replace("`", "").Trim();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        TextRenderer.DrawText(e.Graphics, titulo, Tema.Fonte("Segoe UI Semibold", 13), new Point(Tema.E(50), Tema.E(18)), Tema.Texto);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        Desenho.Pena(e.Graphics, new RectangleF(Tema.E(18f), Tema.E(16f), Tema.E(28f), Tema.E(28f)));
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.Default;
        using (Pen p = new Pen(Tema.Trilho)) e.Graphics.DrawRectangle(p, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }
}
