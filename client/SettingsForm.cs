using System;
using System.Drawing;
using System.Windows.Forms;

namespace Arma3Rpt
{
    public class SettingsForm : Form
    {
        TextBox txtUrl, txtKey;
        GlyphBox glyphStatus;
        Label lblStatus;
        Button btnCheck, btnCancel;
        IconButton btnSave;

        static readonly Color BgColor = Color.FromArgb(241, 244, 248);
        static readonly Color InkColor = Color.FromArgb(58, 70, 86);
        static readonly Color MutedColor = Color.FromArgb(120, 132, 148);
        static readonly Color GreenColor = Color.FromArgb(36, 130, 64);
        static readonly Color RedColor = Color.FromArgb(196, 54, 54);

        public SettingsForm()
        {
            Text = Loc.T("st_title");
            Font = new Font("Segoe UI", 9.5f);
            ClientSize = new Size(560, 398);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = BgColor;
            DoubleBuffered = true;

            var header = new Panel { Location = new Point(0, 0), Size = new Size(560, 64), BackColor = Color.FromArgb(30, 42, 56) };
            var lblTitle = new Label
            {
                Text = Loc.T("st_head"),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                AutoSize = true,
                Location = new Point(20, 9),
                BackColor = header.BackColor
            };
            var lblSub = new Label
            {
                Text = Loc.T("st_sub"),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = Color.FromArgb(158, 175, 194),
                AutoSize = true,
                Location = new Point(22, 38),
                BackColor = header.BackColor
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblSub);

            var card = new RoundedPanel { Location = new Point(16, 80), Size = new Size(528, 196) };
            var lblUrl = new Label
            {
                Text = Loc.T("st_url"),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = InkColor,
                AutoSize = true,
                Location = new Point(18, 12),
                BackColor = Color.White
            };
            txtUrl = new TextBox { Location = new Point(18, 36), Size = new Size(492, 26), Font = new Font("Segoe UI", 10F), MaxLength = 200, TabIndex = 0 };
            var hintUrl = new Label
            {
                Text = Loc.T("st_url_hint"),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = MutedColor,
                AutoSize = true,
                Location = new Point(18, 66),
                BackColor = Color.White
            };
            var lblKey = new Label
            {
                Text = Loc.T("st_key"),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = InkColor,
                AutoSize = true,
                Location = new Point(18, 98),
                BackColor = Color.White
            };
            txtKey = new TextBox { Location = new Point(18, 122), Size = new Size(492, 26), Font = new Font("Consolas", 10F), MaxLength = 100, TabIndex = 1 };
            var hintKey = new Label
            {
                Text = Loc.T("st_key_hint"),
                Font = new Font("Segoe UI", 8.5f),
                ForeColor = MutedColor,
                AutoSize = true,
                Location = new Point(18, 152),
                BackColor = Color.White
            };
            card.Controls.AddRange(new Control[] { lblUrl, txtUrl, hintUrl, lblKey, txtKey, hintKey });

            glyphStatus = new GlyphBox { Kind = 3, Tint = MutedColor, Location = new Point(18, 298), Size = new Size(18, 18), BackColor = BgColor };
            lblStatus = new Label
            {
                AutoSize = false,
                Location = new Point(44, 293),
                Size = new Size(500, 40),
                ForeColor = MutedColor,
                BackColor = BgColor,
                Text = Loc.T("st_help")
            };

            btnCheck = new Button
            {
                Text = Loc.T("st_check"),
                Location = new Point(16, 342),
                Size = new Size(160, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = InkColor,
                Cursor = Cursors.Hand,
                TabIndex = 2
            };
            btnCheck.FlatAppearance.BorderColor = Color.FromArgb(206, 213, 222);

            btnSave = new IconButton
            {
                ShowPlane = false,
                Text = Loc.T("st_save"),
                Location = new Point(250, 342),
                Size = new Size(160, 40),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TabIndex = 3
            };

            btnCancel = new Button
            {
                Text = Loc.T("st_cancel"),
                Location = new Point(422, 342),
                Size = new Size(122, 40),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.White,
                ForeColor = InkColor,
                Cursor = Cursors.Hand,
                TabIndex = 4,
                DialogResult = DialogResult.Cancel
            };
            btnCancel.FlatAppearance.BorderColor = Color.FromArgb(206, 213, 222);

            Controls.AddRange(new Control[] { header, card, glyphStatus, lblStatus, btnCheck, btnSave, btnCancel });
            AcceptButton = btnSave;
            CancelButton = btnCancel;

            txtUrl.Text = Sender.BaseUrl;
            txtKey.Text = Sender.RptKey;

            btnCheck.Click += OnCheckAsync;
            btnSave.Click += OnSave;
            Load += (s, e) => { txtUrl.Focus(); txtUrl.SelectionStart = txtUrl.TextLength; };
        }

        void SetStatus(string text, int kind, Color color)
        {
            lblStatus.ForeColor = color;
            lblStatus.Text = text;
            glyphStatus.Set(kind, color);
        }

        static string NormUrl(string s)
        {
            string u = (s ?? "").Trim();
            if (u.Length == 0) return "";
            if (u.IndexOf("://", StringComparison.Ordinal) < 0) u = "http://" + u;
            return u.TrimEnd('/');
        }

        async void OnCheckAsync(object sender, EventArgs e)
        {
            string url = NormUrl(txtUrl.Text);
            string key = (txtKey.Text ?? "").Trim();
            if (url.Length == 0 || key.Length == 0)
            {
                SetStatus(Loc.T("st_fill"), 5, RedColor);
                return;
            }
            btnCheck.Enabled = false;
            SetStatus(Loc.T("st_checking"), 3, InkColor);
            try
            {
                string err = await Sender.PingAsync(url, key);
                if (err == null) SetStatus(Loc.T("st_ok"), 4, GreenColor);
                else SetStatus(Loc.F("st_fail", err), 5, RedColor);
            }
            finally
            {
                btnCheck.Enabled = true;
            }
        }

        void OnSave(object sender, EventArgs e)
        {
            string url = NormUrl(txtUrl.Text);
            string key = (txtKey.Text ?? "").Trim();
            if (url.Length == 0 || key.Length == 0)
            {
                MessageBox.Show(this, Loc.T("st_fill"), "Arma 3 RPT", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            Sender.BaseUrl = url;
            Sender.RptKey = key;
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
