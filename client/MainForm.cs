using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace Arma3Rpt
{
    public class MainForm : Form
    {
        LogList listLogs;
        GlyphBox statusIcon;
        Label lblSub, lblLogs, lblNick, lblNote, lblHint, lblStatus;
        TextBox txtNick, txtNote;
        IconButton btnSend;
        Button btnRefresh;
        ProgressBar bar;
        LinkLabel lnkOpen, lnkSettings, lnkLang;
        bool busy;

        static readonly Color BgColor = Color.FromArgb(241, 244, 248);
        static readonly Color MutedColor = Color.FromArgb(120, 132, 148);
        static readonly Color InkColor = Color.FromArgb(58, 70, 86);
        static readonly Color GreenColor = Color.FromArgb(36, 130, 64);
        static readonly Color RedColor = Color.FromArgb(196, 54, 54);

        public MainForm()
        {
            Loc.Lang = Loc.Detect();

            Text = Loc.T("title");
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(660, 684);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgColor;
            DoubleBuffered = true;

            var header = new Panel { Location = new Point(0, 0), Size = new Size(660, 86), BackColor = Color.FromArgb(30, 42, 56) };
            var logo = new LogoBox { Location = new Point(24, 20), Size = new Size(46, 46), BackColor = header.BackColor };
            var lblTitle = new Label
            {
                Text = "Arma 3 RPT",
                Font = new Font("Segoe UI", 19F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(84, 12),
                BackColor = header.BackColor
            };
            lblSub = new Label
            {
                Text = Loc.T("subtitle"),
                Font = new Font("Segoe UI", 9.5f),
                ForeColor = Color.FromArgb(158, 175, 194),
                AutoSize = true,
                Location = new Point(86, 51),
                BackColor = header.BackColor
            };
            header.Controls.Add(logo);
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            var cardLogs = new RoundedPanel { Location = new Point(20, 102), Size = new Size(620, 254) };
            var glyphFolder = new GlyphBox { Kind = 0, Tint = Color.FromArgb(90, 122, 160), Location = new Point(14, 13), Size = new Size(16, 16), BackColor = Color.White };
            lblLogs = new Label
            {
                Text = Loc.T("logs_title"),
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = InkColor,
                AutoSize = true,
                Location = new Point(38, 9),
                BackColor = Color.White
            };
            btnRefresh = new Button
            {
                Text = Loc.T("refresh"),
                Location = new Point(508, 8),
                Size = new Size(98, 28),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(245, 247, 250),
                ForeColor = InkColor,
                Cursor = Cursors.Hand,
                TabIndex = 0
            };
            btnRefresh.FlatAppearance.BorderColor = Color.FromArgb(214, 220, 228);
            listLogs = new LogList { Location = new Point(8, 42), Size = new Size(604, 180), TabIndex = 1 };
            listLogs.ItemCheck += (s, e) => BeginInvoke((Action)UpdateSelectionInfo);
            lblHint = new Label
            {
                Text = Loc.T("hint_default"),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = MutedColor,
                AutoSize = false,
                Location = new Point(16, 226),
                Size = new Size(590, 18),
                BackColor = Color.White
            };
            cardLogs.Controls.Add(glyphFolder);
            cardLogs.Controls.Add(lblLogs);
            cardLogs.Controls.Add(btnRefresh);
            cardLogs.Controls.Add(listLogs);
            cardLogs.Controls.Add(lblHint);

            var cardInput = new RoundedPanel { Location = new Point(20, 366), Size = new Size(620, 136) };
            var glyphPerson = new GlyphBox { Kind = 1, Tint = Color.FromArgb(90, 122, 160), Location = new Point(14, 15), Size = new Size(16, 16), BackColor = Color.White };
            lblNick = new Label
            {
                Text = Loc.T("nick"),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = InkColor,
                AutoSize = true,
                Location = new Point(38, 11),
                BackColor = Color.White
            };
            txtNick = new TextBox
            {
                Location = new Point(206, 8),
                Size = new Size(398, 26),
                MaxLength = 40,
                Font = new Font("Segoe UI", 10F),
                TabIndex = 2
            };
            var glyphPencil = new GlyphBox { Kind = 2, Tint = Color.FromArgb(90, 122, 160), Location = new Point(14, 55), Size = new Size(16, 16), BackColor = Color.White };
            lblNote = new Label
            {
                Text = Loc.T("note"),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = InkColor,
                AutoSize = true,
                Location = new Point(38, 51),
                BackColor = Color.White
            };
            txtNote = new TextBox
            {
                Location = new Point(14, 79),
                Size = new Size(592, 46),
                Multiline = true,
                MaxLength = 400,
                ScrollBars = ScrollBars.None,
                Font = new Font("Segoe UI", 9.5f),
                TabIndex = 3
            };
            cardInput.Controls.Add(glyphPerson);
            cardInput.Controls.Add(lblNick);
            cardInput.Controls.Add(txtNick);
            cardInput.Controls.Add(glyphPencil);
            cardInput.Controls.Add(lblNote);
            cardInput.Controls.Add(txtNote);

            btnSend = new IconButton
            {
                Location = new Point(20, 512),
                Size = new Size(620, 58),
                Text = Loc.T("send"),
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                TabIndex = 4
            };
            btnSend.Click += OnSendAsync;

            bar = new ProgressBar
            {
                Location = new Point(20, 582),
                Size = new Size(620, 12),
                Style = ProgressBarStyle.Continuous
            };

            statusIcon = new GlyphBox { Kind = 3, Tint = MutedColor, Location = new Point(22, 607), Size = new Size(18, 18), BackColor = BgColor };
            lblStatus = new Label
            {
                AutoSize = false,
                Location = new Point(48, 604),
                Size = new Size(592, 42),
                ForeColor = MutedColor,
                BackColor = BgColor
            };

            var glyphOpen = new GlyphBox { Kind = 0, Tint = Color.FromArgb(30, 100, 180), Location = new Point(22, 655), Size = new Size(14, 14), BackColor = BgColor };
            lnkOpen = new LinkLabel
            {
                Text = Loc.T("open_logs"),
                AutoSize = true,
                Location = new Point(42, 651),
                LinkColor = Color.FromArgb(30, 100, 180),
                ActiveLinkColor = Color.FromArgb(20, 70, 140),
                BackColor = BgColor
            };
            lnkOpen.LinkClicked += (s, e) =>
            {
                string dir = Sender.LogsDir;
                if (Directory.Exists(dir)) Process.Start("explorer.exe", "\"" + dir + "\"");
                else MessageBox.Show(this, Loc.F("msg_folder_missing", dir), "Arma 3 RPT", MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            lnkSettings = new LinkLabel
            {
                Text = Loc.T("settings_link"),
                AutoSize = true,
                Location = new Point(220, 651),
                LinkColor = Color.FromArgb(30, 100, 180),
                ActiveLinkColor = Color.FromArgb(20, 70, 140),
                BackColor = BgColor
            };
            lnkSettings.LinkClicked += (s, e) => LaunchSettings();
            lnkLang = new LinkLabel
            {
                Text = Loc.Lang == "ru" ? "EN" : "RU",
                AutoSize = true,
                Location = new Point(430, 651),
                LinkColor = Color.FromArgb(30, 100, 180),
                ActiveLinkColor = Color.FromArgb(20, 70, 140),
                BackColor = BgColor
            };
            lnkLang.LinkClicked += (s, e) =>
            {
                Loc.Lang = Loc.Lang == "ru" ? "en" : "ru";
                SaveSettings(txtNick.Text.Trim());
                ApplyLanguage();
                RefreshLogs();
            };
            var lblVer = new Label
            {
                Text = "v" + Sender.AppVersion,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.FromArgb(150, 160, 172),
                AutoSize = false,
                Size = new Size(74, 16),
                TextAlign = ContentAlignment.MiddleRight,
                Location = new Point(566, 651),
                BackColor = BgColor
            };

            Controls.AddRange(new Control[]
            {
                header, cardLogs, cardInput, btnSend, bar, statusIcon, lblStatus,
                glyphOpen, lnkOpen, lnkSettings, lnkLang, lblVer
            });
            AcceptButton = btnSend;

            btnRefresh.Click += (s, e) => RefreshLogs();
            Load += (s, e) => { LoadSettings(); ApplyLanguage(); RefreshLogs(); };
        }

        void ApplyLanguage()
        {
            Text = Loc.T("title");
            lblSub.Text = Loc.T("subtitle");
            lblLogs.Text = Loc.T("logs_title");
            btnRefresh.Text = Loc.T("refresh");
            lblNick.Text = Loc.T("nick");
            lblNote.Text = Loc.T("note");
            btnSend.Text = busy ? Loc.T("sending") : Loc.T("send");
            lnkOpen.Text = Loc.T("open_logs");
            lnkSettings.Text = Loc.T("settings_link");
            lnkLang.Text = Loc.Lang == "ru" ? "EN" : "RU";
            UpdateSelectionInfo();
            listLogs.Invalidate();
        }

        static string SettingsPath
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Arma3_RPT", "settings.txt");
            }
        }

        void LoadSettings()
        {
            try
            {
                if (!File.Exists(SettingsPath)) return;
                foreach (string raw in File.ReadAllLines(SettingsPath))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    int eq = line.IndexOf('=');
                    if (eq < 0)
                    {
                        if (txtNick.Text.Length == 0) txtNick.Text = line;
                        continue;
                    }
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    if (k == "nick") txtNick.Text = v;
                    else if (k == "url" && v.Length > 0) Sender.BaseUrl = v.TrimEnd('/');
                    else if (k == "key" && v.Length > 0) Sender.RptKey = v;
                    else if (k == "lang" && (v == "ru" || v == "en")) Loc.Lang = v;
                }
            }
            catch { }
        }

        void LaunchSettings()
        {
            using (var sf = new SettingsForm())
            {
                if (sf.ShowDialog(this) == DialogResult.OK)
                {
                    SaveSettings(txtNick.Text.Trim());
                    SetStatus(Loc.F("status_settings_saved", Sender.BaseUrl), 3, MutedColor);
                }
            }
        }

        void SaveSettings(string nick)
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var sb = new StringBuilder();
                sb.AppendLine("nick=" + (nick ?? ""));
                sb.AppendLine("url=" + Sender.BaseUrl);
                sb.AppendLine("key=" + Sender.RptKey);
                sb.AppendLine("lang=" + Loc.Lang);
                File.WriteAllText(SettingsPath, sb.ToString(), new UTF8Encoding(false));
            }
            catch { }
        }

        void RefreshLogs()
        {
            listLogs.Items.Clear();
            var logs = Sender.FindLogs();
            foreach (var f in logs) listLogs.Items.Add(f);

            for (int i = 0; i < listLogs.Items.Count; i++)
            {
                if (((LogFile)listLogs.Items[i]).IsRpt)
                {
                    listLogs.SetItemChecked(i, true);
                    break;
                }
            }

            btnSend.Enabled = logs.Count > 0;
            if (logs.Count == 0)
                SetStatus(Loc.F("status_none", Sender.LogsDir), 5, RedColor);
            else
                SetStatus(Loc.F("status_found", logs.Count), 3, MutedColor);
            UpdateSelectionInfo();
        }

        List<LogFile> GetCheckedFiles()
        {
            var list = new List<LogFile>();
            foreach (var obj in listLogs.CheckedItems) list.Add((LogFile)obj);
            return list;
        }

        void UpdateSelectionInfo()
        {
            var sel = GetCheckedFiles();
            if (sel.Count == 0)
            {
                lblHint.Text = Loc.T("hint_default");
                return;
            }
            long total = sel.Sum(f => f.Size);
            lblHint.Text = Loc.F("hint_selected", sel.Count, LogFile.FormatSize(total));
        }

        void SetStatus(string text, int kind, Color color)
        {
            lblStatus.ForeColor = color;
            lblStatus.Text = text;
            statusIcon.Set(kind, color);
        }

        void SetBusy(bool b, string initial)
        {
            busy = b;
            btnSend.Enabled = !b && listLogs.Items.Count > 0;
            btnRefresh.Enabled = !b;
            listLogs.Enabled = !b;
            txtNick.Enabled = !b;
            txtNote.Enabled = !b;
            lnkLang.Enabled = !b;
            if (b)
            {
                bar.Style = ProgressBarStyle.Marquee;
                bar.Value = 0;
                btnSend.Text = Loc.T("sending");
                if (initial != null) SetStatus(initial, 3, InkColor);
            }
            else
            {
                btnSend.Text = Loc.T("send");
                if (bar.Style == ProgressBarStyle.Marquee)
                {
                    bar.Style = ProgressBarStyle.Continuous;
                    bar.Value = 0;
                }
            }
        }

        async void OnSendAsync(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(Sender.BaseUrl) || string.IsNullOrWhiteSpace(Sender.RptKey))
            {
                MessageBox.Show(this, Loc.T("msg_need_settings"), "Arma 3 RPT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                LaunchSettings();
                return;
            }
            var files = GetCheckedFiles();
            if (files.Count == 0)
            {
                MessageBox.Show(this, Loc.T("msg_pick"), "Arma 3 RPT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string nick = txtNick.Text.Trim();
            string note = txtNote.Text.Trim();
            SaveSettings(nick);
            SetBusy(true, Loc.F("st_zipping", files.Count));
            try
            {
                var prog = new Progress<SendProgress>(p =>
                {
                    bar.Style = p.Indeterminate ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
                    if (!p.Indeterminate) bar.Value = Math.Max(0, Math.Min(100, p.Percent));
                    SetStatus(p.Text, 3, InkColor);
                });
                SendResult res = await Sender.SendSelectionAsync(files, nick, note, prog, CancellationToken.None);
                if (res.Ok)
                {
                    bar.Style = ProgressBarStyle.Continuous;
                    bar.Value = 100;
                    SetStatus(Loc.F("st_done", res.ZipName, LogFile.FormatSize(res.Bytes), res.Parts), 4, GreenColor);
                }
                else
                {
                    SetStatus(Loc.F("st_not_sent", res.Error), 5, RedColor);
                }
            }
            catch (System.Threading.Tasks.TaskCanceledException)
            {
                SetStatus(Loc.T("err_timeout"), 5, RedColor);
            }
            catch (System.Net.Http.HttpRequestException)
            {
                SetStatus(Loc.T("err_conn"), 5, RedColor);
            }
            catch (Exception ex)
            {
                SetStatus(Loc.F("st_error", ex.Message), 5, RedColor);
            }
            finally
            {
                SetBusy(false, null);
            }
        }
    }
}
