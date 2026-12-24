using System;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Windows.Forms;

// Tarefa agendada que abre o programa no login, ja como administrador e sem perguntar.
// Por isso ela so aponta para uma copia em Arquivos de Programas, onde outros programas nao conseguem trocar o arquivo.
public static class Inicio
{
    const string Nome = "LeveRAM";
    public static readonly string Pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), Nome);
    static readonly string Copia = Path.Combine(Pasta, "LeveRAM.exe");

    static bool Instalado { get { return string.Equals(Application.ExecutablePath, Copia, StringComparison.OrdinalIgnoreCase); } }

    // Ao lado do programa quando portatil; na pasta do usuario quando instalado.
    public static string ArquivoConfig(bool instalado)
    {
        string p = instalado ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Nome) : AppDomain.CurrentDomain.BaseDirectory;
        return Path.Combine(p, "LeveRAM.cfg");
    }
    public static string ArquivoConfig() { return ArquivoConfig(Instalado); }

    static dynamic Raiz()
    {
        dynamic s = Activator.CreateInstance(Type.GetTypeFromProgID("Schedule.Service", true));
        s.Connect();
        return s.GetFolder("\\");
    }

    public static bool Ligado()
    {
        try { return Raiz().GetTask(Nome) != null; }
        catch (Exception) { return false; } // o Agendador responde com erro quando a tarefa nao existe
    }

    public static string Xml(string exe, string user)
    {
        Func<string, string> x = SecurityElement.Escape;
        return "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
            + "<Triggers><LogonTrigger><UserId>" + x(user) + "</UserId></LogonTrigger></Triggers>"
            + "<Principals><Principal id=\"Author\"><UserId>" + x(user) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>"
            + "<Settings><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings>"
            + "<Actions Context=\"Author\"><Exec><Command>" + x("\"" + exe + "\"") + "</Command><Arguments>/bandeja</Arguments></Exec></Actions></Task>";
    }

    public static void Ligar(string configAtual)
    {
        if (!Instalado)
        {
            Directory.CreateDirectory(Pasta);
            File.Copy(Application.ExecutablePath, Copia, true);
            string cfg = ArquivoConfig(true);
            Directory.CreateDirectory(Path.GetDirectoryName(cfg));
            if (File.Exists(configAtual)) File.Copy(configAtual, cfg, true);
        }
        // Registra direto no Agendador, sem arquivo temporario que outro programa possa alterar.
        Raiz().RegisterTask(Nome, Xml(Copia, WindowsIdentity.GetCurrent().Name), 6, null, null, 3, null);
    }

    // Quando o usuario abre uma versao mais nova, a copia que inicia com o Windows acompanha.
    public static void AtualizarCopia()
    {
        if (Instalado || !File.Exists(Copia)) return;
        Version daCopia = System.Reflection.AssemblyName.GetAssemblyName(Copia).Version;
        if (daCopia < System.Reflection.Assembly.GetExecutingAssembly().GetName().Version) File.Copy(Application.ExecutablePath, Copia, true);
    }

    public static void Desligar()
    {
        Raiz().DeleteTask(Nome, 0);
        if (!Instalado && File.Exists(Copia)) File.Delete(Copia);
    }
}
