using System;
using System.Drawing;
using System.Windows.Forms;

namespace PromptGenerator
{
    /// <summary>
    /// 「关于」对话框：显示版本、版权、许可证、数据目录与免责声明。
    /// 正文为只读文本框，可选择与复制（方便复制数据目录），但不可修改。
    /// </summary>
    public class AboutDialog : Form
    {
        private TextBox _txtInfo;

        public AboutDialog()
        {
            Text = "关于";
            ClientSize = new Size(560, 372);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            AppIcon.Apply(this);

            _txtInfo = new TextBox();
            _txtInfo.Multiline = true;
            _txtInfo.ReadOnly = true;
            _txtInfo.WordWrap = true;
            _txtInfo.ScrollBars = ScrollBars.Vertical;
            _txtInfo.BackColor = SystemColors.Window;
            _txtInfo.Location = new Point(12, 12);
            _txtInfo.Size = new Size(536, 304);
            _txtInfo.Text = BuildInfoText();

            Button ok = new Button();
            ok.Text = "确定";
            ok.Size = new Size(84, 28);
            ok.Location = new Point(464, 330);
            ok.DialogResult = DialogResult.OK;
            ok.Click += OnOkClick;

            Controls.Add(_txtInfo);
            Controls.Add(ok);

            AcceptButton = ok;
            CancelButton = ok;

            Shown += OnFormShown;
        }

        private static string BuildInfoText()
        {
            string dataLocation = Storage.IsPortableDataDir
                ? "（便携，EXE 同级 data 目录）"
                : "（用户目录）";
            return
                "绘图提示词生成器 v" + Defaults.AppVersion + "\r\n" +
                Defaults.CopyrightLine + "\r\n" +
                "MIT License（详见随附的 LICENSE 文件：" + Defaults.LicenseUrl + "）\r\n\r\n" +
                "数据目录：" + Storage.AppDir + "\r\n" +
                dataLocation + "\r\n\r\n" +
                "本软件旨在实现 AI绘图提示词 的忠实生成，具体内容由用户自行生成，开发者不对其进行担保";
        }

        private void OnFormShown(object sender, EventArgs e)
        {
            // 光标停在开头，方便用户直接拖选文本
            _txtInfo.SelectionStart = 0;
            _txtInfo.SelectionLength = 0;
            _txtInfo.Focus();
        }

        private void OnOkClick(object sender, EventArgs e)
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }
}
