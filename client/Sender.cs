using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Arma3Rpt
{
    public class LogFile
    {
        public string Path;
        public string Name;
        public long Size;
        public DateTime Modified;

        public bool IsRpt
        {
            get { return Name.EndsWith(".rpt", StringComparison.OrdinalIgnoreCase); }
        }

        public override string ToString()
        {
            string kind = Name.EndsWith(".rpt", StringComparison.OrdinalIgnoreCase) ? "" : "  [дамп] ";
            return string.Format("{0}{1}    {2} · {3:dd.MM HH:mm}",
                kind, Name, FormatSize(Size), Modified);
        }

        public static string FormatSize(long bytes)
        {
            if (bytes >= 1024 * 1024) return (bytes / 1048576.0).ToString("0.0") + " " + Loc.T("unit_mb");
            if (bytes >= 1024) return (bytes / 1024.0).ToString("0") + " " + Loc.T("unit_kb");
            return bytes + " " + Loc.T("unit_b");
        }
    }

    public class SendProgress
    {
        public string Text;
        public int Percent;
        public bool Indeterminate;
    }

    public class SendResult
    {
        public bool Ok;
        public string Error;
        public string ZipName;
        public int Parts;
        public long Bytes;
        public long MessageId;
    }

    public static class Sender
    {
        public const string AppVersion = "1.1.1";
        public const string DefaultBaseUrl = "";
        public const string DefaultRptKey = "";
        public static string BaseUrl = DefaultBaseUrl;
        public static string RptKey = DefaultRptKey;
        public const int ChunkSize = 3 * 1024 * 1024;
        public const long MaxArchiveBytes = 50L * 1024 * 1024;

        static readonly HttpClient Http = CreateClient();

        static Sender()
        {
            string u = Environment.GetEnvironmentVariable("ARMA3_RPT_URL");
            if (!string.IsNullOrWhiteSpace(u)) BaseUrl = u.Trim().TrimEnd('/');
            string k = Environment.GetEnvironmentVariable("ARMA3_RPT_KEY");
            if (!string.IsNullOrWhiteSpace(k)) RptKey = k.Trim();
        }

        static HttpClient CreateClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var c = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
            c.DefaultRequestHeaders.UserAgent.ParseAdd("Arma3-RPT/" + AppVersion);
            return c;
        }

        public static async Task<string> PingAsync(string url, string key)
        {
            try
            {
                string u = string.Format("{0}/rpt/{1}/ping", (url ?? "").Trim().TrimEnd('/'), (key ?? "").Trim());
                using (var resp = await Http.GetAsync(u).ConfigureAwait(false))
                {
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    if (resp.IsSuccessStatusCode && Regex.IsMatch(body, "\"ok\"\\s*:\\s*true")) return null;
                    return Loc.F("ping_bad", JsonError(body));
                }
            }
            catch (TaskCanceledException)
            {
                return Loc.T("ping_timeout");
            }
            catch (Exception ex)
            {
                return Loc.F("ping_noconn", ex.Message);
            }
        }

        public static string LogsDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Arma 3");
            }
        }

        public static List<LogFile> FindLogs()
        {
            var list = new List<LogFile>();
            string dir = LogsDir;
            if (!Directory.Exists(dir)) return list;
            foreach (string path in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(path).ToLowerInvariant();
                bool isRpt = ext == ".rpt";
                bool isDump = ext == ".mdmp" || ext == ".bidmp";
                if (!isRpt && !isDump) continue;
                FileInfo fi;
                try { fi = new FileInfo(path); } catch { continue; }
                if (!fi.Exists) continue;
                list.Add(new LogFile { Path = path, Name = fi.Name, Size = fi.Length, Modified = fi.LastWriteTime });
            }
            return list
                .OrderByDescending(f => f.IsRpt)
                .ThenByDescending(f => f.Modified)
                .Take(60)
                .ToList();
        }

        static readonly Dictionary<char, string> Translit = new Dictionary<char, string>
        {
            {'а',"a"},{'б',"b"},{'в',"v"},{'г',"g"},{'д',"d"},{'е',"e"},{'ё',"e"},{'ж',"zh"},{'з',"z"},
            {'и',"i"},{'й',"y"},{'к',"k"},{'л',"l"},{'м',"m"},{'н',"n"},{'о',"o"},{'п',"p"},{'р',"r"},
            {'с',"s"},{'т',"t"},{'у',"u"},{'ф',"f"},{'х',"h"},{'ц',"c"},{'ч',"ch"},{'ш',"sh"},{'щ',"sch"},
            {'ъ',""},{'ы',"y"},{'ь',""},{'э',"e"},{'ю',"yu"},{'я',"ya"},{'і',"i"},{'ї',"yi"},{'є',"ye"},{'ґ',"g"}
        };

        static string Slug(string nick)
        {
            if (string.IsNullOrWhiteSpace(nick)) return "player";
            var sb = new StringBuilder();
            foreach (char ch in nick.Trim())
            {
                char low = char.ToLowerInvariant(ch);
                if ((low >= 'a' && low <= 'z') || (low >= '0' && low <= '9')) sb.Append(low);
                else if (low == '-' || low == '_' || low == ' ') sb.Append('_');
                else
                {
                    string t;
                    if (Translit.TryGetValue(low, out t)) sb.Append(t);
                }
            }
            string s = Regex.Replace(sb.ToString(), "_+", "_").Trim('_');
            if (s.Length == 0) return "player";
            if (s.Length > 24) s = s.Substring(0, 24).Trim('_');
            return s;
        }

        static string BuildMeta(List<LogFile> files, string nick, string note)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Arma 3 RPT v" + AppVersion);
            sb.AppendLine("created: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz"));
            sb.AppendLine("nick: " + nick);
            sb.AppendLine("note: " + note);
            sb.AppendLine("machine: " + Environment.MachineName);
            sb.AppendLine("user: " + Environment.UserName);
            sb.AppendLine("os: " + Environment.OSVersion.VersionString);
            sb.AppendLine("files:");
            foreach (var f in files)
                sb.AppendLine("  " + f.Name + "  " + f.Size + " bytes  " + f.Modified.ToString("yyyy-MM-dd HH:mm:ss"));
            return sb.ToString();
        }

        public static byte[] BuildZip(List<LogFile> files, string nick, string note, out string zipName)
        {
            zipName = string.Format("Arma3_RPT_{0}_{1:yyyyMMdd_HHmm}.zip", Slug(nick), DateTime.Now);
            byte[] meta = Encoding.UTF8.GetBytes(BuildMeta(files, nick, note));
            using (var ms = new MemoryStream())
            {
                using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true, Encoding.UTF8))
                {
                    var metaEntry = zip.CreateEntry("meta.txt", CompressionLevel.Optimal);
                    using (var s = metaEntry.Open()) s.Write(meta, 0, meta.Length);

                    var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "meta.txt" };
                    foreach (var f in files)
                    {
                        string entryName = f.Name;
                        int n = 1;
                        while (!used.Add(entryName))
                            entryName = Path.GetFileNameWithoutExtension(f.Name) + "_" + (n++) + Path.GetExtension(f.Name);
                        var entry = zip.CreateEntry(entryName, CompressionLevel.Optimal);
                        using (var dst = entry.Open())
                        using (var src = new FileStream(f.Path, FileMode.Open, FileAccess.Read,
                                   FileShare.ReadWrite | FileShare.Delete))
                        {
                            src.CopyTo(dst, 81920);
                        }
                    }
                }
                return ms.ToArray();
            }
        }

        static string JsonError(string json)
        {
            if (string.IsNullOrEmpty(json)) return "пустой ответ сервера";
            var m = Regex.Match(json, "\"error\"\\s*:\\s*\"((?:[^\"\\\\]|\\\\.)*)\"");
            if (m.Success) return m.Groups[1].Value;
            return json.Length > 200 ? json.Substring(0, 200) : json;
        }

        static long JsonLong(string json, string field)
        {
            var m = Regex.Match(json, "\"" + field + "\"\\s*:\\s*(\\d+)");
            return m.Success ? long.Parse(m.Groups[1].Value) : 0;
        }

        public static async Task<SendResult> SendSelectionAsync(
            List<LogFile> files, string nick, string note,
            IProgress<SendProgress> progress, CancellationToken ct)
        {
            if (files == null || files.Count == 0) throw new InvalidOperationException(Loc.T("no_files"));

            if (progress != null)
                progress.Report(new SendProgress { Text = Loc.F("st_zipping", files.Count), Indeterminate = true });

            string zipName = "";
            byte[] zip = await Task.Run(() =>
            {
                string z;
                byte[] b = BuildZip(files, nick, note, out z);
                zipName = z;
                return b;
            }).ConfigureAwait(false);

            if (zip.Length > MaxArchiveBytes)
                throw new InvalidOperationException(Loc.F("archive_too_big", (zip.Length / 1048576.0).ToString("0.0"), MaxArchiveBytes / 1048576));

            int total = (zip.Length + ChunkSize - 1) / ChunkSize;
            string id = Guid.NewGuid().ToString("N");
            var result = new SendResult { ZipName = zipName, Parts = total, Bytes = zip.Length };

            for (int i = 0; i < total; i++)
            {
                ct.ThrowIfCancellationRequested();
                int offset = i * ChunkSize;
                int length = Math.Min(ChunkSize, zip.Length - offset);
                string url = string.Format(
                    "{0}/rpt/{1}/upload?id={2}&part={3}&total={4}&name={5}&nick={6}&note={7}",
                    BaseUrl, RptKey, id, i, total,
                    Uri.EscapeDataString(zipName), Uri.EscapeDataString(nick ?? ""), Uri.EscapeDataString(note ?? ""));

                if (progress != null)
                    progress.Report(new SendProgress
                    {
                        Text = Loc.F("st_sending", i + 1, total),
                        Percent = (int)((long)i * 100 / total)
                    });

                using (var req = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    req.Headers.ExpectContinue = false;
                    req.Content = new ByteArrayContent(zip, offset, length);
                    req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                    using (var resp = await Http.SendAsync(req, ct).ConfigureAwait(false))
                    {
                        string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                        bool ok = Regex.IsMatch(body, "\"ok\"\\s*:\\s*true");
                        if (!resp.IsSuccessStatusCode || !ok)
                        {
                            result.Ok = false;
                            string e = JsonError(body);
                            result.Error = e.IndexOf("rate limit", StringComparison.OrdinalIgnoreCase) >= 0
                                ? Loc.T("err_ratelimit")
                                : Loc.F("server_prefix", e);
                            return result;
                        }
                        if (i == total - 1)
                        {
                            result.MessageId = JsonLong(body, "message_id");
                            result.Ok = Regex.IsMatch(body, "\"sent\"\\s*:\\s*true");
                            if (!result.Ok) result.Error = Loc.F("server_no_confirm", JsonError(body));
                        }
                    }
                }
            }
            if (progress != null)
                progress.Report(new SendProgress { Text = Loc.T("send_done"), Percent = 100 });
            return result;
        }
    }
}
