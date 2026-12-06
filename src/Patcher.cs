// FF7EC Deutsch-Patch - Patcher
// Baut die deutschen Texte direkt in die vorhandenen Spieldateien ein (keine Original-Spieldateien im Patch).
//   Patcher.exe check     <Spielordner>   prueft Ordner + ob Spiel/Server laufen
//   Patcher.exe install   <Spielordner>   sichert Originale nach _DE_Patch\backup und patcht
//   Patcher.exe uninstall <Spielordner>   stellt die Originale wieder her und loescht die Sicherung
// Ausgabe zeilenweise: STEP <text> | PROGRESS <n> <gesamt> | WARN <text> | ERROR <text>
// Exitcodes: 0 ok, 1 Fehler, 2 Spiel/Server laeuft, 3 kein gueltiger Spielordner, 4 keine Sicherung vorhanden
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

public static class Patcher
{
    static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);
    static readonly byte[] Key = Convert.FromBase64String("ZtV6ceJZqRqChLynCi0GBnl6llNbRoSZoT2QabU+SJA=");
    static string dataDir;
    static int warnings;

    static int Main(string[] args)
    {
        try { Console.OutputEncoding = Utf8; } catch { }
        if (args.Length < 2) { Console.WriteLine("Aufruf: Patcher.exe check|install|uninstall <Spielordner>"); return 1; }
        string mode = args[0].ToLowerInvariant();
        string game = Path.GetFullPath(args[1].TrimEnd('\\', '"'));
        dataDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "data");
        try
        {
            if (!IsGameDir(game)) { Out("ERROR Im gewaehlten Ordner wurde FF7EC (Offline-Version) nicht gefunden: " + game); return 3; }
            if (IsRunning()) { Out("ERROR Bitte zuerst das Spiel (FF7EC.exe) und den Server (FF7ECServer.exe) schliessen."); return 2; }
            if (mode == "check") return 0;
            if (mode == "install") { Install(game); Out("STEP Fertig." + (warnings > 0 ? " (" + warnings + " Hinweise)" : "")); return 0; }
            if (mode == "uninstall") return Uninstall(game);
            Out("ERROR Unbekannter Modus: " + mode); return 1;
        }
        catch (Exception ex) { Out("ERROR " + ex.Message); Log(ex.ToString()); return 1; }
    }

    // ---------- Hilfsfunktionen ----------
    static StreamWriter log;
    static void Out(string s) { Console.WriteLine(s); Console.Out.Flush(); Log(s); }
    static void Log(string s) { if (log != null) { log.WriteLine(s); log.Flush(); } }
    static void Warn(string s) { warnings++; Out("WARN " + s); }

    static bool IsGameDir(string g)
    {
        return File.Exists(Path.Combine(g, "FF7EC.exe"))
            && File.Exists(Path.Combine(g, @"save\LocalizeText\En\text_catalog.json"))
            && Directory.Exists(Path.Combine(g, @"octo\v1\3001"));
    }
    static bool IsRunning()
    {
        return Process.GetProcessesByName("FF7EC").Length > 0 || Process.GetProcessesByName("FF7ECServer").Length > 0;
    }
    static string BackupDir(string g) { return Path.Combine(g, @"_DE_Patch\backup"); }

    static Dictionary<string, string> ReadTsv(string p)
    {
        var h = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var l in File.ReadAllLines(p, Utf8))
        {
            int i = l.IndexOf('\t');
            if (i > 0) h[l.Substring(0, i)] = l.Substring(i + 1);
        }
        return h;
    }

    // ---------- LocalizeText (AES-CBC + GZip) ----------
    static Aes NewAes(byte[] iv) { var a = Aes.Create(); a.Key = Key; a.IV = iv; a.Mode = CipherMode.CBC; a.Padding = PaddingMode.PKCS7; return a; }
    static byte[] Iv(byte[] b) { var iv = new byte[16]; Buffer.BlockCopy(b, 0, iv, 0, 16); return iv; }
    static byte[] Unprotect(byte[] b) { using (var a = NewAes(Iv(b))) return a.CreateDecryptor().TransformFinalBlock(b, 16, b.Length - 16); }
    static byte[] Protect(byte[] p, byte[] iv)
    {
        byte[] e; using (var a = NewAes(iv)) e = a.CreateEncryptor().TransformFinalBlock(p, 0, p.Length);
        var r = new byte[16 + e.Length]; Buffer.BlockCopy(iv, 0, r, 0, 16); Buffer.BlockCopy(e, 0, r, 16, e.Length); return r;
    }
    static bool IsGz(byte[] b) { return b.Length > 2 && b[0] == 0x1f && b[1] == 0x8b; }
    static byte[] Gunzip(byte[] b)
    {
        using (var i = new MemoryStream(b)) using (var g = new GZipStream(i, CompressionMode.Decompress)) using (var o = new MemoryStream()) { g.CopyTo(o); return o.ToArray(); }
    }
    static byte[] Gzip(byte[] b)
    {
        var o = new MemoryStream();
        using (var g = new GZipStream(o, CompressionLevel.Optimal, true)) g.Write(b, 0, b.Length);
        return o.ToArray();
    }
    static string ToB32(byte[] bytes)
    {
        const string al = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567"; var sb = new StringBuilder(); int buf = 0, bits = 0;
        foreach (byte x in bytes) { buf = ((buf << 8) | x) & 0xFFFF; bits += 8; while (bits >= 5) { bits -= 5; sb.Append(al[(buf >> bits) & 31]); } }
        if (bits > 0) sb.Append(al[(buf << (5 - bits)) & 31]);
        return sb.ToString();
    }

    static readonly Regex EntryRx = new Regex("\\{\"id\":(\\d+),\"value\":\"((?:[^\"\\\\]|\\\\.)*)\"\\}", RegexOptions.Compiled);

    static int PatchTexts(string game, string bak, ref int done, int total)
    {
        string en = Path.Combine(game, @"save\LocalizeText\En");
        string bakEn = Path.Combine(bak, "LocalizeText");
        if (!Directory.Exists(bakEn))
        {
            Directory.CreateDirectory(bakEn);
            foreach (var f in Directory.GetFiles(en)) File.Copy(f, Path.Combine(bakEn, Path.GetFileName(f)), true);
        }
        string catBak = Path.Combine(bakEn, "text_catalog.json");
        byte[] catOld = File.ReadAllBytes(catBak);
        string cat = Utf8.GetString(Unprotect(catOld));
        int n = 0;
        var sha = SHA256.Create();
        foreach (var t in Directory.GetFiles(Path.Combine(dataDir, "text"), "*.tsv"))
        {
            string name = Path.GetFileNameWithoutExtension(t) + ".json";
            done++; Out("PROGRESS " + done + " " + total);
            string src = Path.Combine(bakEn, name);
            if (!File.Exists(src)) { Warn("Textdatei fehlt im Spiel: " + name); continue; }
            var tr = ReadTsv(t);
            byte[] old = File.ReadAllBytes(src);
            byte[] oldPlain = Unprotect(old);
            byte[] json = IsGz(oldPlain) ? Gunzip(oldPlain) : oldPlain;
            string s = Utf8.GetString(json);
            int hit = 0;
            string outJson = EntryRx.Replace(s, delegate (Match m)
            {
                string v;
                if (tr.TryGetValue(m.Groups[1].Value, out v)) { hit++; return "{\"id\":" + m.Groups[1].Value + ",\"value\":\"" + v + "\"}"; }
                return m.Value;
            });
            byte[] gz = Gzip(Utf8.GetBytes(outJson));
            byte[] enc = Protect(gz, Iv(old));
            string oldHash = ToB32(sha.ComputeHash(oldPlain));
            string newHash = ToB32(sha.ComputeHash(gz));
            var rx = new Regex("(\"hash\":\")" + oldHash + "(\",\"path\":\"[^\"]*\",\"size\":)\\d+");
            if (!rx.IsMatch(cat)) { Warn("Katalogeintrag fuer " + name + " nicht gefunden - Datei uebersprungen"); continue; }
            File.WriteAllBytes(Path.Combine(en, name), enc);
            int encLen = enc.Length;
            cat = rx.Replace(cat, delegate (Match m) { return m.Groups[1].Value + newHash + m.Groups[2].Value + encLen; });
            n++;
        }
        File.WriteAllBytes(Path.Combine(en, "text_catalog.json"), Protect(Utf8.GetBytes(cat), Iv(catOld)));
        return n;
    }

    // ---------- Story / Untertitel (octo-Bundles) ----------
    class Bundle { public int Id; public string Md5, Kind, Name, Data; public long Size; }

    static string OctoPath(string game, int id, string md5)
    {
        var hex = new StringBuilder(); foreach (char c in "A" + id) hex.Append(((int)c).ToString("x2"));
        return Path.Combine(game, @"octo\v1\3001", (id % 10).ToString(), hex.ToString(), md5);
    }

    static readonly Regex TxtRx = new Regex("(TXT_\\w+) = \"((?:[^\"\\\\]|\\\\.)*)\"", RegexOptions.Compiled);

    static void PatchBundle(string game, string bakOcto, Bundle b)
    {
        string path = OctoPath(game, b.Id, b.Md5);
        string bk = Path.Combine(bakOcto, b.Id + "_" + b.Md5);
        if (!File.Exists(bk))
        {
            if (!File.Exists(path)) { Warn("Spieldatei fehlt (" + b.Name + ") - uebersprungen"); return; }
            if (new FileInfo(path).Length != b.Size) { Warn("Spieldatei hat eine andere Version (" + b.Name + ") - uebersprungen"); return; }
            File.Copy(path, bk, true);
        }
        byte[] orig = File.ReadAllBytes(bk);
        var u = Ufs.Read(Octo.Decode(orig, b.Name, orig.Length));
        var sf = Sf.Read(u.Data);
        string dataFile = Path.Combine(dataDir, b.Data);
        if (b.Kind == "story")
        {
            var tr = ReadTsv(dataFile);
            foreach (var o in sf.Objs)
            {
                string nm; string sc = TextAssetUtil.GetScript(o.Bytes, out nm);
                if (sc == null || nm == null || !nm.StartsWith("lua_localize_")) continue;
                string ns = TxtRx.Replace(sc, delegate (Match m)
                {
                    string v; string k = m.Groups[1].Value;
                    return tr.TryGetValue(k, out v) ? k + " = \"" + v + "\"" : m.Value;
                });
                o.Bytes = TextAssetUtil.Build(nm, ns);
            }
        }
        else
        {
            string txt = File.ReadAllText(dataFile, Utf8);
            string want = Path.GetFileNameWithoutExtension(dataFile);
            foreach (var o in sf.Objs)
            {
                string nm; string sc = TextAssetUtil.GetScript(o.Bytes, out nm);
                if (sc != null && nm == want) o.Bytes = TextAssetUtil.Build(nm, txt);
            }
        }
        u.Data = sf.Write(); u.Nodes[0].Size = u.Data.Length;
        byte[] alone = Lzma.EncodeAlone(u.Data);
        byte[] plain = UfsSized.WriteLzma(u, alone, orig.Length);
        if (plain == null) { Warn(b.Name + ": passt nicht in die Originalgroesse - Original bleibt"); File.WriteAllBytes(path, orig); return; }
        byte[] enc = Octo.Decode(plain, b.Name, plain.Length); enc[0] = orig[0];
        File.WriteAllBytes(path, enc);
    }

    static List<Bundle> LoadBundles()
    {
        var list = new List<Bundle>();
        foreach (var l in File.ReadAllLines(Path.Combine(dataDir, "bundles.tsv"), Utf8))
        {
            var p = l.Split('\t'); if (p.Length < 6 || l.StartsWith("#")) continue;
            list.Add(new Bundle { Id = int.Parse(p[0]), Md5 = p[1], Size = long.Parse(p[2]), Kind = p[3], Name = p[4], Data = p[5] });
        }
        return list;
    }

    // ---------- Installation ----------
    static void Install(string game)
    {
        string bak = BackupDir(game);
        Directory.CreateDirectory(bak);
        log = new StreamWriter(Path.Combine(game, @"_DE_Patch\patch_log.txt"), false, Utf8);
        Log("Installation " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " in " + game);
        var bundles = LoadBundles();
        int textCount = Directory.GetFiles(Path.Combine(dataDir, "text"), "*.tsv").Length;
        int total = textCount + bundles.Count, done = 0;

        Out("STEP Menue- und Systemtexte werden eingespielt ...");
        int n = PatchTexts(game, bak, ref done, total);
        Log(n + " Textdateien gepatcht");

        Out("STEP Story-Dialoge und Untertitel werden eingespielt ...");
        string bakOcto = Path.Combine(bak, "octo"); Directory.CreateDirectory(bakOcto);
        foreach (var b in bundles)
        {
            done++; Out("PROGRESS " + done + " " + total);
            try { PatchBundle(game, bakOcto, b); }
            catch (Exception ex) { Warn(b.Name + ": " + ex.Message); }
        }
        File.WriteAllText(Path.Combine(bak, "installed.txt"), "FF7EC Deutsch-Patch installiert " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Utf8);
        log.Close(); log = null;
    }

    static int Uninstall(string game)
    {
        string bak = BackupDir(game);
        if (!Directory.Exists(bak)) { Out("WARN Keine Sicherung gefunden - nichts wiederherzustellen."); return 4; }
        string bakEn = Path.Combine(bak, "LocalizeText");
        string bakOcto = Path.Combine(bak, "octo");
        var files = new List<string>();
        if (Directory.Exists(bakEn)) files.AddRange(Directory.GetFiles(bakEn));
        if (Directory.Exists(bakOcto)) files.AddRange(Directory.GetFiles(bakOcto));
        Out("STEP Originaldateien werden wiederhergestellt ...");
        string en = Path.Combine(game, @"save\LocalizeText\En");
        int done = 0, failed = 0;
        foreach (var f in files)
        {
            done++; Out("PROGRESS " + done + " " + files.Count);
            try
            {
                if (Path.GetDirectoryName(f) == bakEn) File.Copy(f, Path.Combine(en, Path.GetFileName(f)), true);
                else
                {
                    string fn = Path.GetFileName(f); int us = fn.IndexOf('_');
                    File.Copy(f, OctoPath(game, int.Parse(fn.Substring(0, us)), fn.Substring(us + 1)), true);
                }
            }
            catch (Exception ex) { failed++; Out("WARN " + Path.GetFileName(f) + ": " + ex.Message); }
        }
        if (failed > 0) { Out("ERROR " + failed + " Datei(en) konnten nicht wiederhergestellt werden. Die Sicherung bleibt in " + bak); return 1; }
        Directory.Delete(bak, true);
        string logf = Path.Combine(game, @"_DE_Patch\patch_log.txt"); if (File.Exists(logf)) File.Delete(logf);
        Out("STEP Originaltexte wiederhergestellt.");
        return 0;
    }
}

// ---------- LZMA ("xz --format=lzma -9e", dict 1 MiB) ueber liblzma ----------
public static class Lzma
{
    [DllImport("liblzma-5.dll", CallingConvention = CallingConvention.Cdecl)] static extern byte lzma_lzma_preset(IntPtr options, uint preset);
    [DllImport("liblzma-5.dll", CallingConvention = CallingConvention.Cdecl)] static extern int lzma_alone_encoder(IntPtr strm, IntPtr options);
    [DllImport("liblzma-5.dll", CallingConvention = CallingConvention.Cdecl)] static extern int lzma_code(IntPtr strm, int action);
    [DllImport("liblzma-5.dll", CallingConvention = CallingConvention.Cdecl)] static extern void lzma_end(IntPtr strm);

    public static byte[] EncodeAlone(byte[] data)
    {
        IntPtr opt = Marshal.AllocHGlobal(512), strm = Marshal.AllocHGlobal(512);
        GCHandle hin = GCHandle.Alloc(data, GCHandleType.Pinned);
        byte[] outBuf = new byte[data.Length + data.Length / 2 + 65536];
        GCHandle hout = GCHandle.Alloc(outBuf, GCHandleType.Pinned);
        try
        {
            for (int i = 0; i < 512; i++) { Marshal.WriteByte(opt, i, 0); Marshal.WriteByte(strm, i, 0); }
            if (lzma_lzma_preset(opt, 9u | 0x80000000u) != 0) throw new Exception("lzma preset");
            Marshal.WriteInt32(opt, 0, 1 << 20); // dict_size = 1 MiB
            Marshal.WriteInt32(opt, 20, 3);      // lc
            Marshal.WriteInt32(opt, 24, 0);      // lp
            Marshal.WriteInt32(opt, 28, 2);      // pb
            int r = lzma_alone_encoder(strm, opt); if (r != 0) throw new Exception("lzma_alone_encoder " + r);
            // lzma_stream: next_in(0) avail_in(8) total_in(16) next_out(24) avail_out(32) total_out(40)
            Marshal.WriteIntPtr(strm, 0, hin.AddrOfPinnedObject()); Marshal.WriteInt64(strm, 8, data.Length);
            Marshal.WriteIntPtr(strm, 24, hout.AddrOfPinnedObject()); Marshal.WriteInt64(strm, 32, outBuf.Length);
            r = lzma_code(strm, 3); // LZMA_FINISH
            if (r != 1) throw new Exception("lzma_code " + r);
            long total = Marshal.ReadInt64(strm, 40);
            lzma_end(strm);
            var res = new byte[total]; Buffer.BlockCopy(outBuf, 0, res, 0, (int)total); return res;
        }
        finally { hin.Free(); hout.Free(); Marshal.FreeHGlobal(opt); Marshal.FreeHGlobal(strm); }
    }
}
