using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

public class Versao { public string Numero, Notas, Url, Sha256; }

// Procura versoes novas nas Releases do GitHub. So instala quando o usuario clica.
public static class Atualizacao
{
    public const string Repo = "AlahorDev/LeveRAM";
    const int TamanhoMaximo = 20 * 1024 * 1024;

    public static string Atual { get { return Assembly.GetExecutingAssembly().GetName().Version.ToString(3); } }

    public static string NotasAtuais()
    {
        using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream("novidades"))
        using (StreamReader r = new StreamReader(s, Encoding.UTF8)) return r.ReadToEnd().Replace("\r\n", "\n");
    }

    public static bool MaisNova(string a, string b)
    {
        Version x, y;
        return Version.TryParse((a ?? "").TrimStart('v', 'V'), out x) && Version.TryParse(b, out y) && x > y;
    }

    // Le a resposta do GitHub. Devolve null se nao houver versao mais nova.
    public static Versao Ler(string json, string repo, string atual)
    {
        Dictionary<string, object> o = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
        if (o == null || !o.ContainsKey("tag_name")) return null;
        Versao v = new Versao { Numero = ((string)o["tag_name"]).TrimStart('v', 'V'), Notas = o.ContainsKey("body") ? o["body"] as string ?? "" : "" };
        if (!MaisNova(v.Numero, atual)) return null;
        if (o.ContainsKey("assets"))
            foreach (Dictionary<string, object> a in (IEnumerable)o["assets"])
            {
                string url = a["browser_download_url"] as string, dig = a.ContainsKey("digest") ? a["digest"] as string : null;
                if ((string)a["name"] != "LeveRAM.exe" || url == null || dig == null) continue;
                if (!url.StartsWith("https://github.com/" + repo + "/releases/download/", StringComparison.OrdinalIgnoreCase) || !dig.StartsWith("sha256:")) continue;
                v.Url = url; v.Sha256 = dig.Substring(7);
            }
        return v;
    }

    static WebClient Cliente()
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
        WebClient c = new WebClient(); c.Encoding = Encoding.UTF8;
        c.Headers[HttpRequestHeader.UserAgent] = "LeveRAM";
        return c;
    }

    public static Versao Procurar()
    {
        if (Repo == "") return null;
        using (WebClient c = Cliente()) return Ler(c.DownloadString("https://api.github.com/repos/" + Repo + "/releases/latest"), Repo, Atual);
    }

    public static bool Confere(byte[] dados, string sha256)
    {
        using (SHA256 h = SHA256.Create())
            return dados.Length > 2 && dados.Length <= TamanhoMaximo && dados[0] == 'M' && dados[1] == 'Z'
                && string.Equals(BitConverter.ToString(h.ComputeHash(dados)).Replace("-", ""), sha256, StringComparison.OrdinalIgnoreCase);
    }

    // Troca o arquivo do programa; se algo falhar, a versao antiga volta.
    public static void Trocar(string exe, byte[] dados)
    {
        string velho = exe + ".old";
        File.Delete(velho);
        File.Move(exe, velho);
        try { File.WriteAllBytes(exe, dados); }
        catch { File.Delete(exe); File.Move(velho, exe); throw; }
    }

    public static void Instalar(Versao v)
    {
        if (v.Url == null) throw new Exception("Esta versão não tem um arquivo que eu possa conferir. Baixe pela página do GitHub.");
        byte[] dados;
        using (WebClient c = Cliente()) dados = c.DownloadData(v.Url);
        if (!Confere(dados, v.Sha256)) throw new Exception("O arquivo baixado não passou na conferência. Nada foi alterado.");
        Trocar(Application.ExecutablePath, dados);
    }

    public static void LimparAntigo() { try { File.Delete(Application.ExecutablePath + ".old"); } catch (Exception) { } }
}
