using System;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;


public class MemInfo
{
    public long TotalMB, AvailableMB, StandbyMB, FreeMB;
}

public static class Mem
{
    const int SystemMemoryListInformation = 80;
    const int MemoryPurgeStandbyList = 4;

    [StructLayout(LayoutKind.Sequential)]
    class MEMORYSTATUSEX
    {
        public uint Length = 64;
        public uint Load;
        public ulong TotalPhys, AvailPhys, TotalPage, AvailPage, TotalVirt, AvailVirt, AvailExt;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct TokPriv { public int Count; public long Luid; public int Attr; }

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX m);
    [DllImport("ntdll.dll")]
    static extern int NtSetSystemInformation(int cls, ref int info, int len);
    [DllImport("psapi.dll", SetLastError = true)]
    static extern bool EmptyWorkingSet(IntPtr process);
    [DllImport("kernel32.dll")]
    static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")]
    static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr OpenProcess(int access, bool inherit, int pid);
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool OpenProcessToken(IntPtr h, int access, out IntPtr token);
    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool LookupPrivilegeValue(string host, string name, out long luid);
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool AdjustTokenPrivileges(IntPtr tok, bool disableAll, ref TokPriv p, int len, IntPtr prev, IntPtr ret);

    public static bool IsAdmin()
    {
        using (WindowsIdentity id = WindowsIdentity.GetCurrent())
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static MemInfo Read()
    {
        MEMORYSTATUSEX m = new MEMORYSTATUSEX();
        if (!GlobalMemoryStatusEx(m)) throw new System.ComponentModel.Win32Exception();
        MemInfo r = new MemInfo();
        r.TotalMB = (long)(m.TotalPhys >> 20);
        r.AvailableMB = (long)(m.AvailPhys >> 20);
        // Os nomes do WMI nao mudam com o idioma do Windows.
        using (ManagementObjectSearcher s = new ManagementObjectSearcher(
            "SELECT FreeAndZeroPageListBytes, StandbyCacheCoreBytes, StandbyCacheNormalPriorityBytes, StandbyCacheReserveBytes FROM Win32_PerfRawData_PerfOS_Memory"))
        using (ManagementObjectCollection rows = s.Get())
            foreach (ManagementObject o in rows)
            {
                r.FreeMB = Convert.ToInt64(o["FreeAndZeroPageListBytes"]) >> 20;
                r.StandbyMB = (Convert.ToInt64(o["StandbyCacheCoreBytes"])
                    + Convert.ToInt64(o["StandbyCacheNormalPriorityBytes"])
                    + Convert.ToInt64(o["StandbyCacheReserveBytes"])) >> 20;
                o.Dispose();
            }
        return r;
    }

    // Regra da limpeza automatica: pouca memoria realmente livre E muita em espera.
    public static bool ShouldClean(MemInfo m, long freeLimitMB, long standbyMinMB)
    {
        return m.FreeMB < freeLimitMB && m.StandbyMB >= standbyMinMB;
    }

    public static void PurgeStandby()
    {
        EnablePrivilege("SeProfileSingleProcessPrivilege");
        int cmd = MemoryPurgeStandbyList;
        int status = NtSetSystemInformation(SystemMemoryListInformation, ref cmd, 4);
        if (status != 0) throw new Exception("O Windows recusou a limpeza (0x" + status.ToString("X8") + ").");
    }

    [StructLayout(LayoutKind.Sequential)]
    struct CombineInfo { public IntPtr Handle; public UIntPtr Pages; }
    [DllImport("ntdll.dll", EntryPoint = "NtSetSystemInformation")]
    static extern int NtCombine(int cls, ref CombineInfo info, int len);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
    [DllImport("user32.dll")]
    public static extern bool DestroyIcon(IntPtr h);
    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint key);
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    public static extern int SetWindowTheme(IntPtr h, string app, string ids);
    [DllImport("user32.dll")]
    public static extern bool UnregisterHotKey(IntPtr h, int id);

    // Junta paginas de memoria identicas (recurso do proprio Windows). Devolve quantos MB foram unidos.
    public static long Combine()
    {
        EnablePrivilege("SeProfileSingleProcessPrivilege");
        CombineInfo c = new CombineInfo();
        int status = NtCombine(130, ref c, Marshal.SizeOf(typeof(CombineInfo)));
        if (status != 0) throw new Exception("O Windows recusou a compactação (0x" + status.ToString("X8") + ").");
        return (long)(c.Pages.ToUInt64() * (ulong)Environment.SystemPageSize >> 20);
    }

    static long lastIdle, lastTotal;
    // Uso do processador, em %, desde a chamada anterior.
    public static int CpuBusy()
    {
        long idle, kernel, user;
        if (!GetSystemTimes(out idle, out kernel, out user)) return 100;
        long total = kernel + user, dt = total - lastTotal, di = idle - lastIdle; // kernel ja inclui o tempo ocioso
        lastTotal = total; lastIdle = idle;
        return dt <= 0 ? 100 : (int)Math.Max(0, Math.Min(100, 100 - 100 * di / dt));
    }

    static void EnablePrivilege(string name)
    {
        IntPtr tok;
        if (!OpenProcessToken(GetCurrentProcess(), 0x28, out tok)) throw new System.ComponentModel.Win32Exception();
        try
        {
            TokPriv p = new TokPriv();
            p.Count = 1; p.Attr = 2;
            if (!LookupPrivilegeValue(null, name, out p.Luid)) throw new System.ComponentModel.Win32Exception();
            bool ok = AdjustTokenPrivileges(tok, false, ref p, 0, IntPtr.Zero, IntPtr.Zero);
            if (!ok || Marshal.GetLastWin32Error() != 0)
                throw new Exception("É preciso abrir o programa como administrador.");
        }
        finally { CloseHandle(tok); }
    }

    // Tira da RAM o que os programas do usuario nao estao usando agora. So na limpeza manual.
    public static int TrimPrograms()
    {
        int n = 0, session, self;
        using (Process me = Process.GetCurrentProcess()) { session = me.SessionId; self = me.Id; }
        string[] skip = { "dwm", "csrss", "winlogon", "audiodg" };
        foreach (Process p in Process.GetProcesses())
            using (p)
                try
                {
                    if (p.SessionId != session || p.Id == self) continue;
                    if (skip.Contains(p.ProcessName.ToLowerInvariant())) continue;
                    // So as permissoes necessarias: Process.Handle pediria acesso total ao outro programa.
                    IntPtr h = OpenProcess(0x1100, false, p.Id);
                    if (h == IntPtr.Zero) continue;
                    try { if (EmptyWorkingSet(h)) n++; } finally { CloseHandle(h); }
                }
                catch { } // processo protegido ou ja encerrado
        return n;
    }
}

