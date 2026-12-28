using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace PromptGenerator
{
    /// <summary>
    /// 配置对话框：API 配置清单（内置 DeepSeek + 可添加自定义 OpenAI 兼容配置）、
    /// 字体大小、缓存条数、数据目录（只读可复制）、系统提示词。
    /// </summary>
    public class ConfigForm : Form
    {
        private ListBox _lstApis;
        private Button _btnApiAdd;
        private Button _btnApiDelete;
        private Button _btnApiActive;

        private TextBox _txtName;
        private Label _lblType;
        private TextBox _txtBaseUrl;
        private ComboBox _cboModel;
        private Button _btnModels;
        private TextBox _txtApiKey;
        private CheckBox _chkShowKey;
        private ComboBox _cboThinking;
        private Button _btnTest;

        private ComboBox _cboFontSize;
        private NumericUpDown _numCacheLimit;
        private TextBox _txtDataDir;
        private TextBox _txtPrompt;
        private Label _lblHint;

        private Button _btnNotepad;
        private Button _btnRestore;
        private Button _btnSave;
        private Button _btnCancel;

        private List<ApiConfig> _working;
        private string _activeId;
        private int _editingIndex;
        private bool _loadingEditor;
        private bool _apiBusy;
        private bool _awaitNotepadReload;
        private string _promptTextSnapshot;

        /// <summary>思考模式下拉项。</summary>
        private class ThinkingOption
        {
            public string Value;
            public string Text;

            public ThinkingOption(string value, string text)
            {
                Value = value;
                Text = text;
            }

            public override string ToString()
            {
                return Text;
            }
        }

        /// <summary>字号下拉项。</summary>
        private class FontSizeOption
        {
            public int Value;
            public string Text;

            public FontSizeOption(int value, string text)
            {
                Value = value;
                Text = text;
            }

            public override string ToString()
            {
                return Text;
            }
        }

        public ConfigForm()
        {
            _promptTextSnapshot = string.Empty;
            _working = new List<ApiConfig>();
            _activeId = string.Empty;
            _editingIndex = -1;
            _loadingEditor = false;
            _apiBusy = false;
            BuildUi();
            AppIcon.Apply(this);
            LoadValues();
            Activated += OnFormActivated;
        }

        private void BuildUi()
        {
            Text = "配置";
            ClientSize = new Size(780, 714);
            MinimumSize = new Size(700, 662);
            StartPosition = FormStartPosition.CenterParent;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular, GraphicsUnit.Point);

            // ===== API 配置清单 =====
            GroupBox apiGroup = new GroupBox();
            apiGroup.Text = "API 配置";
            apiGroup.Location = new Point(12, 8);
            apiGroup.Size = new Size(756, 236);
            apiGroup.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _lstApis = new ListBox();
            _lstApis.Location = new Point(12, 22);
            _lstApis.Size = new Size(190, 168);
            _lstApis.IntegralHeight = false;
            _lstApis.SelectedIndexChanged += OnApiSelectionChanged;

            _btnApiAdd = MakeButton("新增", 12, 198, 54);
            _btnApiAdd.Click += OnAddApiClick;

            _btnApiDelete = MakeButton("删除", 68, 198, 54);
            _btnApiDelete.Click += OnDeleteApiClick;

            _btnApiActive = MakeButton("设为当前", 124, 198, 64);
            _btnApiActive.Click += OnSetActiveClick;

            Label lblName = MakeLabel("服务商", 214, 27);
            _txtName = new TextBox();
            _txtName.Location = new Point(276, 24);
            _txtName.Size = new Size(240, 24);

            Label lblType = MakeLabel("类型", 214, 61);
            _lblType = new Label();
            _lblType.AutoSize = true;
            _lblType.Location = new Point(276, 60);

            Label lblBaseUrl = MakeLabel("API 地址", 214, 95);
            _txtBaseUrl = new TextBox();
            _txtBaseUrl.Location = new Point(276, 92);
            _txtBaseUrl.Size = new Size(464, 24);

            Label lblModel = MakeLabel("模型", 214, 129);
            _cboModel = new ComboBox();
            _cboModel.DropDownStyle = ComboBoxStyle.DropDown;
            _cboModel.Location = new Point(276, 126);
            _cboModel.Size = new Size(200, 24);

            _btnModels = MakeButton("刷新模型", 482, 124, 76);
            _btnModels.Click += OnModelsClick;

            _btnTest = MakeButton("测试连接", 564, 124, 84);
            _btnTest.Click += OnTestClick;

            Label lblApiKey = MakeLabel("API Key", 214, 163);
            _txtApiKey = new TextBox();
            _txtApiKey.Location = new Point(276, 160);
            _txtApiKey.Size = new Size(360, 24);
            _txtApiKey.UseSystemPasswordChar = true;

            _chkShowKey = new CheckBox();
            _chkShowKey.Text = "显示";
            _chkShowKey.Location = new Point(642, 161);
            _chkShowKey.Size = new Size(70, 22);
            _chkShowKey.CheckedChanged += OnShowKeyChanged;

            Label lblThinking = MakeLabel("思考模式", 214, 197);
            _cboThinking = new ComboBox();
            _cboThinking.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboThinking.Location = new Point(276, 194);
            _cboThinking.Size = new Size(200, 24);
            _cboThinking.Items.Add(new ThinkingOption(Defaults.ThinkingDisabled, "关闭（响应最快，费用最低）"));
            _cboThinking.Items.Add(new ThinkingOption(Defaults.ThinkingLow, "低（low）"));
            _cboThinking.Items.Add(new ThinkingOption(Defaults.ThinkingHigh, "高（high）"));
            _cboThinking.Items.Add(new ThinkingOption(Defaults.ThinkingMax, "最高（max）"));

            apiGroup.Controls.Add(_lstApis);
            apiGroup.Controls.Add(_btnApiAdd);
            apiGroup.Controls.Add(_btnApiDelete);
            apiGroup.Controls.Add(_btnApiActive);
            apiGroup.Controls.Add(lblName);
            apiGroup.Controls.Add(_txtName);
            apiGroup.Controls.Add(lblType);
            apiGroup.Controls.Add(_lblType);
            apiGroup.Controls.Add(lblBaseUrl);
            apiGroup.Controls.Add(_txtBaseUrl);
            apiGroup.Controls.Add(lblModel);
            apiGroup.Controls.Add(_cboModel);
            apiGroup.Controls.Add(_btnModels);
            apiGroup.Controls.Add(_btnTest);
            apiGroup.Controls.Add(lblApiKey);
            apiGroup.Controls.Add(_txtApiKey);
            apiGroup.Controls.Add(_chkShowKey);
            apiGroup.Controls.Add(lblThinking);
            apiGroup.Controls.Add(_cboThinking);
            Controls.Add(apiGroup);

            // ===== 字体大小与缓存条数 =====
            Label lblFontSize = MakeLabel("字体大小", 12, 255);
            _cboFontSize = new ComboBox();
            _cboFontSize.DropDownStyle = ComboBoxStyle.DropDownList;
            _cboFontSize.Location = new Point(96, 252);
            _cboFontSize.Size = new Size(200, 24);
            for (int i = 0; i < Defaults.FontSizeOptionCount; i++)
            {
                int size = Defaults.FontSizeBase + i;
                _cboFontSize.Items.Add(new FontSizeOption(size, Defaults.FontSizeDisplayName(size)));
            }

            Label lblCacheLimit = MakeLabel("缓存条数", 340, 255);
            _numCacheLimit = new NumericUpDown();
            _numCacheLimit.Location = new Point(424, 252);
            _numCacheLimit.Size = new Size(80, 24);
            _numCacheLimit.Minimum = Defaults.CacheLimitMin;
            _numCacheLimit.Maximum = Defaults.CacheLimitMax;
            _numCacheLimit.Value = Defaults.CacheLimitDefault;

            // ===== 数据目录（只读，可选中复制） =====
            Label lblDataDir = MakeLabel("数据目录", 12, 287);
            _txtDataDir = new TextBox();
            _txtDataDir.ReadOnly = true;
            _txtDataDir.BackColor = SystemColors.Window;
            _txtDataDir.Location = new Point(96, 284);
            _txtDataDir.Size = new Size(672, 24);
            _txtDataDir.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _txtDataDir.Text = Storage.AppDir;

            // ===== 系统提示词 =====
            Label lblPrompt = MakeLabel("系统提示词", 12, 322);
            lblPrompt.AutoSize = true;

            _lblHint = new Label();
            _lblHint.Text = "思考模式关闭时不发送相关参数；开启时 DeepSeek 发送 thinking，自定义 API 发送 reasoning_effort。\r\n"
                + "字体大小只作用于主窗口与查看窗口的「用户输入」「英文提示词」；缓存条数范围 1~100，默认 20。\r\n"
                + "数据目录框只读可复制；便携模式为 EXE 同级 data 目录，回落为 %APPDATA% 下同名目录。";
            _lblHint.ForeColor = SystemColors.GrayText;
            _lblHint.AutoSize = true;
            _lblHint.Location = new Point(96, 322);
            _lblHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            _txtPrompt = new TextBox();
            _txtPrompt.Multiline = true;
            _txtPrompt.ScrollBars = ScrollBars.Vertical;
            _txtPrompt.WordWrap = true;
            _txtPrompt.AcceptsReturn = true;
            _txtPrompt.Location = new Point(12, 392);
            _txtPrompt.Size = new Size(756, 270);
            _txtPrompt.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            _btnNotepad = MakeButton("用记事本打开", 12, 674, 120);
            _btnNotepad.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnNotepad.Click += OnNotepadClick;

            _btnRestore = MakeButton("恢复默认", 140, 674, 90);
            _btnRestore.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _btnRestore.Click += OnRestoreClick;

            _btnSave = MakeButton("保存", 592, 674, 84);
            _btnSave.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnSave.Click += OnSaveClick;

            _btnCancel = MakeButton("取消", 684, 674, 84);
            _btnCancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            _btnCancel.DialogResult = DialogResult.Cancel;
            _btnCancel.Click += OnCancelClick;

            Controls.Add(lblFontSize);
            Controls.Add(_cboFontSize);
            Controls.Add(lblCacheLimit);
            Controls.Add(_numCacheLimit);
            Controls.Add(lblDataDir);
            Controls.Add(_txtDataDir);
            Controls.Add(lblPrompt);
            Controls.Add(_lblHint);
            Controls.Add(_txtPrompt);
            Controls.Add(_btnNotepad);
            Controls.Add(_btnRestore);
            Controls.Add(_btnSave);
            Controls.Add(_btnCancel);

            AcceptButton = _btnSave;
            CancelButton = _btnCancel;
        }

        private static Label MakeLabel(string text, int x, int y)
        {
            Label label = new Label();
            label.Text = text;
            label.AutoSize = true;
            label.Location = new Point(x, y + 3);
            return label;
        }

        private static Button MakeButton(string text, int x, int y, int width)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = new Point(x, y);
            button.Size = new Size(width, 28);
            return button;
        }

        private void LoadValues()
        {
            AppConfig cfg = Storage.Config;

            _working = new List<ApiConfig>();
            for (int i = 0; i < cfg.apiConfigs.Count; i++)
            {
                _working.Add(cfg.apiConfigs[i].Clone());
            }
            _activeId = cfg.activeId;

            int fontSize = Defaults.NormalizeFontSize(cfg.fontSize);
            for (int i = 0; i < _cboFontSize.Items.Count; i++)
            {
                FontSizeOption option = _cboFontSize.Items[i] as FontSizeOption;
                if (option != null && option.Value == fontSize)
                {
                    _cboFontSize.SelectedIndex = i;
                    break;
                }
            }
            if (_cboFontSize.SelectedIndex < 0)
            {
                _cboFontSize.SelectedIndex = 0;
            }

            _numCacheLimit.Value = Defaults.NormalizeCacheLimit(cfg.cacheLimit);

            try
            {
                _txtPrompt.Text = Storage.ReadPrompt();
            }
            catch (Exception ex)
            {
                _txtPrompt.Text = Defaults.DefaultSystemPrompt;
                MessageBox.Show(this, ex.Message + "\r\n已载入内置默认提示词。", "配置",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            _promptTextSnapshot = _txtPrompt.Text;

            RefreshApiList(0);
        }

        #region API 配置清单

        private string DisplayNameFor(int index)
        {
            ApiConfig entry = _working[index];
            string name = string.IsNullOrEmpty(entry.name) ? Providers.DefaultName(entry.type) : entry.name;
            if (entry.id == _activeId)
            {
                return name + "（当前）";
            }
            return name;
        }

        private void RefreshApiList(int selectIndex)
        {
            _loadingEditor = true;
            try
            {
                _lstApis.BeginUpdate();
                _lstApis.Items.Clear();
                for (int i = 0; i < _working.Count; i++)
                {
                    _lstApis.Items.Add(DisplayNameFor(i));
                }
                _lstApis.EndUpdate();

                if (selectIndex < 0 || selectIndex >= _working.Count)
                {
                    selectIndex = _working.Count > 0 ? 0 : -1;
                }
                _lstApis.SelectedIndex = selectIndex;
                _editingIndex = selectIndex;
            }
            finally
            {
                _loadingEditor = false;
            }
            LoadEditor();
        }

        /// <summary>把右侧编辑区当前内容写回正在编辑的配置项（不强校验）。</summary>
        private void CommitEditor()
        {
            if (_editingIndex < 0 || _editingIndex >= _working.Count)
            {
                return;
            }
            ApiConfig entry = _working[_editingIndex];
            entry.name = _txtName.Text.Trim();
            string baseUrl = Providers.NormalizeBaseUrl(_txtBaseUrl.Text);
            entry.baseUrl = baseUrl.Length == 0 ? Providers.DefaultBaseUrl(entry.type) : baseUrl;
            entry.model = _cboModel.Text.Trim();
            entry.apiKeyPlain = _txtApiKey.Text.Trim();
            entry.thinking = SelectedThinking();

            // 列表显示名只在提交时刷新：在 TextChanged 中直接改 ListBox 项会触发重选，
            // 进而重载编辑区导致输入框失焦
            if (_editingIndex < _lstApis.Items.Count)
            {
                bool previous = _loadingEditor;
                _loadingEditor = true;
                try
                {
                    _lstApis.Items[_editingIndex] = DisplayNameFor(_editingIndex);
                }
                finally
                {
                    _loadingEditor = previous;
                }
            }
        }

        private void LoadEditor()
        {
            _loadingEditor = true;
            try
            {
                if (_editingIndex < 0 || _editingIndex >= _working.Count)
                {
                    _txtName.Text = string.Empty;
                    _lblType.Text = string.Empty;
                    _txtBaseUrl.Text = string.Empty;
                    _cboModel.Items.Clear();
                    _cboModel.Text = string.Empty;
                    _txtApiKey.Text = string.Empty;
                    _txtName.Enabled = false;
                    _txtBaseUrl.Enabled = false;
                    _cboModel.Enabled = false;
                    _txtApiKey.Enabled = false;
                    _cboThinking.Enabled = false;
                    _chkShowKey.Enabled = false;
                    _btnModels.Enabled = false;
                    _btnTest.Enabled = false;
                    _btnApiDelete.Enabled = false;
                    _btnApiActive.Enabled = false;
                    return;
                }

                ApiConfig entry = _working[_editingIndex];
                _txtName.Text = entry.name;
                _lblType.Text = Providers.IsDeepSeek(entry.type)
                    ? "内置 DeepSeek（带余额查询与 thinking 参数）"
                    : "OpenAI 兼容（自定义）";
                _txtBaseUrl.Text = entry.baseUrl;
                _cboModel.Items.Clear();
                List<string> savedModels = ApiConfig.NormalizeModelList(entry.models);
                if (!string.IsNullOrEmpty(entry.model) && !savedModels.Contains(entry.model))
                {
                    savedModels.Add(entry.model);
                }
                if (!Providers.IsDeepSeek(entry.type))
                {
                    savedModels.Sort(StringComparer.OrdinalIgnoreCase);
                }
                for (int i = 0; i < savedModels.Count; i++)
                {
                    _cboModel.Items.Add(savedModels[i]);
                }
                _cboModel.Text = entry.model;
                _txtApiKey.Text = entry.apiKeyPlain == null ? string.Empty : entry.apiKeyPlain;
                _chkShowKey.Checked = false;
                _txtApiKey.UseSystemPasswordChar = true;

                SelectThinking(entry.thinking);

                bool builtIn = entry.id == Providers.DeepSeekId;
                bool editable = !_apiBusy;
                _txtName.Enabled = editable;
                _txtBaseUrl.Enabled = editable;
                _cboModel.Enabled = editable;
                _txtApiKey.Enabled = editable;
                _cboThinking.Enabled = editable;
                _chkShowKey.Enabled = editable;
                _btnModels.Enabled = editable;
                _btnTest.Enabled = editable;
                _btnApiAdd.Enabled = editable;
                _btnApiDelete.Enabled = editable && !builtIn;
                _btnApiActive.Enabled = editable && entry.id != _activeId;
            }
            finally
            {
                _loadingEditor = false;
            }
        }

        private void SelectThinking(string thinking)
        {
            string normalized = Defaults.NormalizeThinking(thinking);
            for (int i = 0; i < _cboThinking.Items.Count; i++)
            {
                ThinkingOption option = _cboThinking.Items[i] as ThinkingOption;
                if (option != null && option.Value == normalized)
                {
                    _cboThinking.SelectedIndex = i;
                    return;
                }
            }
            _cboThinking.SelectedIndex = 0;
        }

        private string SelectedThinking()
        {
            ThinkingOption option = _cboThinking.SelectedItem as ThinkingOption;
            if (option == null)
            {
                return Defaults.ThinkingDefault;
            }
            return option.Value;
        }

        private int SelectedFontSize()
        {
            FontSizeOption option = _cboFontSize.SelectedItem as FontSizeOption;
            if (option == null)
            {
                return Defaults.FontSizeBase;
            }
            return option.Value;
        }

        private void OnApiSelectionChanged(object sender, EventArgs e)
        {
            if (_loadingEditor)
            {
                return;
            }
            int newIndex = _lstApis.SelectedIndex;
            if (newIndex == _editingIndex)
            {
                return;
            }
            CommitEditor();
            _editingIndex = newIndex;
            LoadEditor();
        }

        private void OnAddApiClick(object sender, EventArgs e)
        {
            CommitEditor();
            List<string> usedIds = new List<string>();
            for (int i = 0; i < _working.Count; i++)
            {
                usedIds.Add(_working[i].id);
            }
            ApiConfig entry = new ApiConfig();
            entry.id = AppConfig.NewApiId(usedIds);
            entry.type = Providers.TypeOpenAI;
            entry.name = Providers.CustomDefaultName;
            entry.baseUrl = Providers.OpenAIDefaultBaseUrl;
            entry.model = string.Empty;
            entry.thinking = Defaults.ThinkingDefault;
            entry.apiKeyPlain = string.Empty;
            entry.apiKeyProtected = string.Empty;
            _working.Add(entry);
            RefreshApiList(_working.Count - 1);
            _txtName.Focus();
            _txtName.SelectAll();
        }

        private void OnDeleteApiClick(object sender, EventArgs e)
        {
            if (_editingIndex < 0 || _editingIndex >= _working.Count)
            {
                return;
            }
            ApiConfig entry = _working[_editingIndex];
            if (entry.id == Providers.DeepSeekId)
            {
                MessageBox.Show(this, "内置 DeepSeek 配置不可删除。", "配置",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string name = string.IsNullOrEmpty(entry.name) ? Providers.DefaultName(entry.type) : entry.name;
            DialogResult choice = MessageBox.Show(this, "确定删除配置「" + name + "」？（其 API Key 一并删除）", "配置",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (choice != DialogResult.Yes)
            {
                return;
            }
            _working.RemoveAt(_editingIndex);
            if (_activeId == entry.id && _working.Count > 0)
            {
                _activeId = _working[0].id;
            }
            int next = _editingIndex;
            if (next >= _working.Count)
            {
                next = _working.Count - 1;
            }
            _editingIndex = -1;
            RefreshApiList(next);
        }

        private void OnSetActiveClick(object sender, EventArgs e)
        {
            if (_editingIndex < 0 || _editingIndex >= _working.Count)
            {
                return;
            }
            CommitEditor();
            _activeId = _working[_editingIndex].id;
            RefreshApiList(_editingIndex);
        }

        private void SetApiBusy(bool busy, string modelsText, string testText)
        {
            _apiBusy = busy;
            _lstApis.Enabled = !busy;
            _btnApiAdd.Enabled = !busy;
            _btnModels.Enabled = !busy && _editingIndex >= 0;
            _btnTest.Enabled = !busy && _editingIndex >= 0;
            _btnModels.Text = busy ? modelsText : "刷新模型";
            _btnTest.Text = busy ? testText : "测试连接";
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
            if (!busy)
            {
                LoadEditor();
            }
        }

        private void OnModelsClick(object sender, EventArgs e)
        {
            if (_apiBusy)
            {
                return;
            }
            CommitEditor();
            if (_editingIndex < 0 || _editingIndex >= _working.Count)
            {
                return;
            }
            ApiConfig entry = _working[_editingIndex];
            string baseUrl = entry.baseUrl;
            if (!Providers.IsValidBaseUrl(baseUrl))
            {
                MessageBox.Show(this, "API 地址无效，请填写以 http:// 或 https:// 开头的地址。", "刷新模型",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string key = entry.apiKeyPlain == null ? string.Empty : entry.apiKeyPlain.Trim();
            int capturedId = _editingIndex;
            _apiBusy = true;
            SetApiBusy(true, "刷新中…", "测试连接");

            Task.Factory.StartNew(delegate
            {
                List<string> models = null;
                string error = string.Empty;
                try
                {
                    ApiClient.FetchModels(key, baseUrl, out models, out error);
                }
                catch (Exception ex)
                {
                    error = "刷新模型失败：" + ex.Message;
                }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        SetApiBusy(false, string.Empty, string.Empty);
                        if (models == null)
                        {
                            MessageBox.Show(this, Storage.Sanitize(error), "刷新模型失败",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                        if (_editingIndex == capturedId && _editingIndex >= 0 && _editingIndex < _working.Count)
                        {
                            LoadModelsIntoCombo(models);
                        }
                        MessageBox.Show(this, "已获取 " + models.Count + " 个模型。", "刷新模型",
                            MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }));
                }
                catch (Exception)
                {
                    // 对话框已关闭
                }
            });
        }

        /// <summary>
        /// 把刷新到的模型填入下拉框：自定义服务商按字母顺序排序（忽略大小写），
        /// 内置 DeepSeek 保持服务端顺序；保留用户当前已填的模型名（不在列表中也保留）。
        /// </summary>
        private void LoadModelsIntoCombo(List<string> models)
        {
            string current = _cboModel.Text;
            bool deepSeek = _editingIndex >= 0 && _editingIndex < _working.Count
                && Providers.IsDeepSeek(_working[_editingIndex].type);
            List<string> ordered = new List<string>(models);
            if (!deepSeek)
            {
                ordered.Sort(StringComparer.OrdinalIgnoreCase);
            }

            _cboModel.Items.Clear();
            for (int i = 0; i < ordered.Count; i++)
            {
                _cboModel.Items.Add(ordered[i]);
            }
            if (!string.IsNullOrEmpty(current))
            {
                _cboModel.Text = current;
            }
            else if (ordered.Count > 0)
            {
                _cboModel.SelectedIndex = 0;
            }
            if (_editingIndex >= 0 && _editingIndex < _working.Count)
            {
                ApiConfig entry = _working[_editingIndex];
                entry.models = ordered;
                entry.model = _cboModel.Text.Trim();
                // 刷新到的模型列表立即写入配置，关闭后再打开无需重新刷新
                Storage.UpdateApiModels(entry.id, ordered);
            }
        }

        private void OnTestClick(object sender, EventArgs e)
        {
            if (_apiBusy)
            {
                return;
            }
            CommitEditor();
            if (_editingIndex < 0 || _editingIndex >= _working.Count)
            {
                return;
            }
            ApiConfig entry = _working[_editingIndex];
            string key = entry.apiKeyPlain == null ? string.Empty : entry.apiKeyPlain.Trim();
            if (key.Length == 0)
            {
                MessageBox.Show(this, "请先填写 API Key。", "测试连接",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!Providers.IsValidBaseUrl(entry.baseUrl))
            {
                MessageBox.Show(this, "API 地址无效，请填写以 http:// 或 https:// 开头的地址。", "测试连接",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            string type = entry.type;
            string baseUrl = entry.baseUrl;
            string model = entry.model;
            bool deepSeek = Providers.IsDeepSeek(type);
            if (!deepSeek && string.IsNullOrEmpty(model))
            {
                MessageBox.Show(this, "请先填写模型名称。", "测试连接",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _apiBusy = true;
            SetApiBusy(true, "刷新模型", "测试中…");

            Task.Factory.StartNew(delegate
            {
                bool success = false;
                string text = string.Empty;
                string error = string.Empty;
                try
                {
                    if (deepSeek)
                    {
                        BalanceResult balance = ApiClient.QueryBalance(key, baseUrl);
                        success = balance.Success;
                        text = balance.Success ? "连接成功，当前余额：" + balance.Text : balance.Error;
                    }
                    else
                    {
                        GenerateResult test = ApiClient.TestConnection(key, type, baseUrl, model);
                        success = test.Success;
                        text = test.Success ? "连接成功。" : test.Error;
                    }
                }
                catch (Exception ex)
                {
                    error = "测试失败：" + ex.Message;
                }
                try
                {
                    BeginInvoke(new Action(delegate
                    {
                        SetApiBusy(false, string.Empty, string.Empty);
                        if (success)
                        {
                            MessageBox.Show(this, text, "测试连接",
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
                        }
                        else
                        {
                            string message = error.Length > 0 ? error : text;
                            MessageBox.Show(this, Storage.Sanitize(message), "测试连接失败",
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
                        }
                    }));
                }
                catch (Exception)
                {
                    // 对话框已关闭
                }
            });
        }

        #endregion

        private void OnShowKeyChanged(object sender, EventArgs e)
        {
            _txtApiKey.UseSystemPasswordChar = !_chkShowKey.Checked;
        }

        private void OnNotepadClick(object sender, EventArgs e)
        {
            try
            {
                // 先把当前内容落盘，再用记事本编辑
                Storage.WritePrompt(_txtPrompt.Text);
                _promptTextSnapshot = _txtPrompt.Text;

                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = "notepad.exe";
                info.Arguments = "\"" + Storage.PromptPath + "\"";
                info.UseShellExecute = false;
                Process process = Process.Start(info);
                if (process == null)
                {
                    MessageBox.Show(this, "无法启动记事本。", "配置",
                        MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // 记事本可能把请求交给已有实例后立即退出，因此除等待进程外，
                // 还在本窗口重新激活时再回读一次磁盘内容
                _awaitNotepadReload = true;

                Cursor = Cursors.WaitCursor;
                process.WaitForExit();
                process.Dispose();
                Cursor = Cursors.Default;

                ReloadPromptFromDisk();
            }
            catch (Exception ex)
            {
                Cursor = Cursors.Default;
                MessageBox.Show(this, "调用记事本失败：" + ex.Message, "配置",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// 窗口重新激活时，若刚用过记事本且磁盘内容已变，则回读 prompt.txt。
        /// 用内容比较而非时间戳，避免“记事本把请求交给已有实例后立即退出”导致回读旧内容，
        /// 也避免时间戳粒度/时钟问题造成的漏读。
        /// </summary>
        private void OnFormActivated(object sender, EventArgs e)
        {
            if (!_awaitNotepadReload)
            {
                return;
            }

            string onDisk;
            try
            {
                if (!File.Exists(Storage.PromptPath))
                {
                    return;
                }
                onDisk = Storage.ReadPrompt();
            }
            catch (Exception)
            {
                return;
            }

            // 记事本没有改动：结束等待，避免以后误覆盖用户在文本框里的编辑
            if (onDisk == _promptTextSnapshot)
            {
                _awaitNotepadReload = false;
                return;
            }

            _awaitNotepadReload = false;

            // 用户在文本框另有编辑时不静默覆盖
            if (_txtPrompt.Text != _promptTextSnapshot)
            {
                DialogResult choice = MessageBox.Show(this,
                    "prompt.txt 已在外部被修改，是否用文件内容覆盖当前编辑？", "配置",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (choice != DialogResult.Yes)
                {
                    _promptTextSnapshot = onDisk;
                    return;
                }
            }

            _txtPrompt.Text = onDisk;
            _promptTextSnapshot = onDisk;
        }

        private void ReloadPromptFromDisk()
        {
            try
            {
                string text = Storage.ReadPrompt();
                _txtPrompt.Text = text;
                _promptTextSnapshot = text;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "重新读取系统提示词失败：" + ex.Message, "配置",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OnRestoreClick(object sender, EventArgs e)
        {
            DialogResult choice = MessageBox.Show(this,
                "把系统提示词重置为内置默认内容？（需点「保存」后才写入文件）", "配置",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (choice == DialogResult.Yes)
            {
                _txtPrompt.Text = Defaults.DefaultSystemPrompt;
            }
        }

        private void OnSaveClick(object sender, EventArgs e)
        {
            if (_apiBusy)
            {
                return;
            }
            CommitEditor();

            // 校验全部配置项，定位到第一个不合法的条目
            for (int i = 0; i < _working.Count; i++)
            {
                ApiConfig entry = _working[i];
                if (entry.name == null || entry.name.Trim().Length == 0)
                {
                    entry.name = Providers.DefaultName(entry.type);
                }
                if (!Providers.IsValidBaseUrl(entry.baseUrl))
                {
                    SelectApiIndex(i);
                    MessageBox.Show(this,
                        "配置「" + entry.name + "」的 API 地址无效，请填写以 http:// 或 https:// 开头的地址。", "配置",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (string.IsNullOrEmpty(entry.model) || entry.model.Trim().Length == 0)
                {
                    SelectApiIndex(i);
                    MessageBox.Show(this,
                        "配置「" + entry.name + "」尚未填写模型名称。", "配置",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            List<ApiConfig> finalList = new List<ApiConfig>();
            try
            {
                for (int i = 0; i < _working.Count; i++)
                {
                    ApiConfig entry = _working[i].Clone();
                    string plain = entry.apiKeyPlain == null ? string.Empty : entry.apiKeyPlain.Trim();
                    entry.apiKeyPlain = plain;
                    entry.apiKeyProtected = plain.Length == 0 ? string.Empty : Storage.Protect(plain);
                    finalList.Add(entry);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "加密 API Key 失败：" + ex.Message, "配置",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            string activeId = _activeId;
            if (string.IsNullOrEmpty(activeId) && finalList.Count > 0)
            {
                activeId = finalList[0].id;
            }
            int fontSize = SelectedFontSize();
            int cacheLimit = (int)_numCacheLimit.Value;

            try
            {
                Storage.WritePrompt(_txtPrompt.Text);
                // ReplaceConfigList 内部写盘失败会回滚内存配置
                Storage.ReplaceConfigList(finalList, activeId, fontSize, cacheLimit);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "保存配置失败：" + ex.Message, "配置",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        /// <summary>切换到指定配置项（校验失败定位用）。</summary>
        private void SelectApiIndex(int index)
        {
            if (index < 0 || index >= _working.Count)
            {
                return;
            }
            CommitEditor();
            _editingIndex = -1;
            RefreshApiList(index);
        }

        private void OnCancelClick(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}
