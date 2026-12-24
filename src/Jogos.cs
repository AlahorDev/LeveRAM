using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

public class Jogo
{
    public int Pid, Limpezas;
    public string Nome, Caminho;
    public DateTime Inicio = DateTime.Now;
}

// Descobre se o programa em primeiro plano e um jogo. Le so o caminho do executavel; nunca toca na memoria do jogo.
public static class Jogos
{
    // Pastas onde as lojas instalam jogos
    static readonly string[] Pastas = {
        @"\steamapps\common\", @"\epic games\", @"\riot games\", @"\xboxgames\", @"\gog galaxy\games\", @"\gog games\",
        @"\ubisoft game launcher\games\", @"\ea games\", @"\origin games\", @"\rockstar games\", @"\roblox\versions\" };
    // Ficam nas mesmas pastas, mas nao sao jogos
    static readonly string[] NaoJogos = { "launcher", "crash", "anticheat", "riotclient", "riot client", "wallpaper", "setup", "install", "webhelper", "overlay" };
    // Costumam abrir em tela cheia sem ser jogo
    static readonly string[] TelaCheiaComum = {
        "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "mpc-hc", "mpc-hc64", "mpc-be64", "mpv", "potplayermini64", "netflix", "spotify", "discord",
        "powerpnt", "acrobat", "acrord32", "obs64", "mstsc", "teamviewer", "anydesk", "code", "devenv", "photoshop", "resolve" };

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int L, T, R, B; }
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out int pid);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int i);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr h, out int code);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder s, ref int len);

    const int ConsultaLimitada = 0x1000; // a menor permissao que existe para isso

    public static string Caminho(int pid)
    {
        IntPtr h = OpenProcess(ConsultaLimitada, false, pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            StringBuilder s = new StringBuilder(1024); int n = s.Capacity;
            return QueryFullProcessImageName(h, 0, s, ref n) ? s.ToString() : null;
        }
        finally { CloseHandle(h); }
    }

    public static bool Aberto(int pid)
    {
        IntPtr h = OpenProcess(ConsultaLimitada, false, pid);
        if (h == IntPtr.Zero) return false;
        try { int c; return GetExitCodeProcess(h, out c) && c == 259; } // 259 = ainda rodando
        finally { CloseHandle(h); }
    }

    static bool Contem(string texto, IEnumerable<string> partes) { return partes.Any(p => texto.IndexOf(p, StringComparison.OrdinalIgnoreCase) >= 0); }

    // Regra pura, facil de testar.
    public static bool EhJogo(string caminho, ICollection<string> meus, bool telaCheia)
    {
        if (string.IsNullOrEmpty(caminho)) return false;
        if (meus.Contains(caminho, StringComparer.OrdinalIgnoreCase)) return true;
        string nome = Path.GetFileNameWithoutExtension(caminho);
        if (Contem(nome, NaoJogos) || Contem(caminho, new[] { @"\riot client\", @"\epic games\launcher\", @"\rockstar games\launcher\" })) return false;
        if (Contem(caminho, Pastas)) return true;
        string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows) + "\\";
        return telaCheia && !caminho.StartsWith(windows, StringComparison.OrdinalIgnoreCase) && !TelaCheiaComum.Contains(nome, StringComparer.OrdinalIgnoreCase);
    }

    static bool TelaCheia(IntPtr h)
    {
        RECT r;
        if (!GetWindowRect(h, out r) || (GetWindowLong(h, -16) & 0xC00000) == 0xC00000) return false; // tem barra de titulo
        Rectangle tela = Screen.FromHandle(h).Bounds;
        return r.L <= tela.Left && r.T <= tela.Top && r.R >= tela.Right && r.B >= tela.Bottom;
    }

    // Jogo em primeiro plano agora, ou null.
    public static Jogo Procurar(ICollection<string> meus)
    {
        IntPtr h = GetForegroundWindow(); int pid;
        if (h == IntPtr.Zero || GetWindowThreadProcessId(h, out pid) == 0) return null;
        string c = Caminho(pid);
        if (!EhJogo(c, meus, TelaCheia(h))) return null;
        return new Jogo { Pid = pid, Caminho = c, Nome = Path.GetFileNameWithoutExtension(c) };
    }
}
