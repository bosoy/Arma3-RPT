using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace Arma3Rpt
{
    static class SelfTest
    {
        public static int Run(string[] args)
        {
            string outPath = args.Length > 1 ? args[1] : Path.Combine(Path.GetTempPath(), "arma3_rpt_selftest.txt");
            try
            {
                var all = Sender.FindLogs();
                List<LogFile> pick;
                if (args.Length > 2)
                {
                    pick = all.Where(f => args.Skip(2).Any(sub =>
                        f.Name.IndexOf(sub, StringComparison.OrdinalIgnoreCase) >= 0)).ToList();
                }
                else
                {
                    var first = all.FirstOrDefault(f => f.IsRpt);
                    pick = first == null ? new List<LogFile>() : new List<LogFile> { first };
                }
                if (pick.Count == 0)
                {
                    File.WriteAllText(outPath, "NO_MATCH", Encoding.UTF8);
                    return 2;
                }
                SendResult res = Sender.SendSelectionAsync(pick, "selftest", "arma3 rpt selftest", null, CancellationToken.None)
                    .GetAwaiter().GetResult();
                string line = string.Format("ok={0} err={1} zip={2} parts={3} bytes={4} msgid={5} files={6}",
                    res.Ok, res.Error, res.ZipName, res.Parts, res.Bytes, res.MessageId,
                    string.Join("|", pick.Select(f => f.Name)));
                File.WriteAllText(outPath, line, Encoding.UTF8);
                return res.Ok ? 0 : 1;
            }
            catch (Exception ex)
            {
                File.WriteAllText(outPath, "EX " + ex, Encoding.UTF8);
                return 1;
            }
        }
    }
}
