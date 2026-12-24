using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("LeveRAM")]
[assembly: AssemblyProduct("LeveRAM")]
[assembly: AssemblyCompany("Alahor Lab")]
[assembly: AssemblyCopyright("Copyright (c) 2026 Alahor Lab - MIT")]
[assembly: AssemblyVersion("0.5.0.0")]
// Bibliotecas do Windows so da pasta do sistema, nunca da pasta do programa.
[assembly: DefaultDllImportSearchPaths(DllImportSearchPath.System32)]

static class Programa
{
    [STAThread]
    static void Main()
    {
        Mutex mx = null; bool primeiro;
        try
        {
            mx = new Mutex(false, "RespiraPC_instancia"); // nome antigo mantido: evita abrir junto com versoes de antes da 0.5
            // Espera um pouco: ao reabrir como administrador, a janela antiga ainda esta fechando.
            try { primeiro = mx.WaitOne(3000); } catch (AbandonedMutexException) { primeiro = true; }
        }
        catch (UnauthorizedAccessException) { primeiro = false; } // ja aberto como administrador
        if (!primeiro) { MessageBox.Show("O LeveRAM, ou o antigo Respira PC, já está aberto. Veja perto do relógio.", "LeveRAM"); return; }
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Tema.LerEscala();
        Atualizacao.LimparAntigo();
        Application.Run(new MainForm());
        mx.ReleaseMutex();
    }
}
