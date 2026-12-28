using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Web.Script.Serialization;

namespace PromptGenerator
{
    /// <summary>窗口几何信息。</summary>
    public class WindowConfig
    {
        public int x { get; set; }
        public int y { get; set; }
        public int width { get; set; }
        public int height { get; set; }

        public WindowConfig()
        {
            x = -1;
            y = -1;
            width = Defaults.WindowWidth;
            height = Defaults.WindowHeight;
        }

        /// <summary>坐标是否已设置（-1 表示未设置，首次启动应居中）。</summary>
        [ScriptIgnore]
        public bool HasPosition
        {
            get { return x != -1 && y != -1; }
        }

        public WindowConfig Clone()
        {
            WindowConfig copy = new WindowConfig();
            copy.x = x;
            copy.y = y;
            copy.width = width;
            copy.height = height;
            return copy;
        }
    }

    /// <summary>查看窗口的几何与分栏信息（config.json 的 viewWindow）。</summary>
    public class ViewConfig
    {
        public int x { get; set; }
        public int y { get; set; }
        public int width { get; set; }
        public int height { get; set; }
        /// <summary>左右分栏的左栏宽度（px）。</summary>
        public int listWidth { get; set; }
        /// <summary>右侧上下分栏的上栏高度（px）。</summary>
        public int sourceHeight { get; set; }

        public ViewConfig()
        {
            x = -1;
            y = -1;
            width = Defaults.ViewWindowWidth;
            height = Defaults.ViewWindowHeight;
            listWidth = Defaults.ViewListWidth;
            sourceHeight = Defaults.ViewSourceHeight;
        }

        /// <summary>坐标是否已设置（-1 表示未设置，首次打开应居中）。</summary>
        [ScriptIgnore]
        public bool HasPosition
        {
            get { return x != -1 && y != -1; }
        }
    }

    /// <summary>单个 API 配置（内置 DeepSeek 或用户自定义的 OpenAI 兼容接口）。</summary>
    public class ApiConfig
    {
        public string id { get; set; }
        public string name { get; set; }
        /// <summary>deepseek（内置）或 openai（OpenAI 兼容）。</summary>
        public string type { get; set; }
        public string baseUrl { get; set; }
        public string model { get; set; }
        /// <summary>「刷新模型」获取到的模型列表（2.2.0 起持久化，重开配置时直接回填下拉框）。</summary>
        public List<string> models { get; set; }
        public string thinking { get; set; }
        public string apiKeyProtected { get; set; }

        /// <summary>运行期明文 Key，不落盘。</summary>
        [ScriptIgnore]
        public string apiKeyPlain { get; set; }

        /// <summary>是否为内置 DeepSeek 类型（仅用于界面与功能判断）。</summary>
        [ScriptIgnore]
        public bool IsDeepSeek
        {
            get { return Providers.IsDeepSeek(type); }
        }

        public ApiConfig()
        {
            id = string.Empty;
            name = string.Empty;
            type = Providers.TypeOpenAI;
            baseUrl = string.Empty;
            model = string.Empty;
            models = new List<string>();
            thinking = Defaults.ThinkingDefault;
            apiKeyProtected = string.Empty;
            apiKeyPlain = string.Empty;
        }

        /// <summary>补齐缺失/非法字段。</summary>
        public void Normalize()
        {
            type = Providers.NormalizeType(type);
            if (string.IsNullOrEmpty(name) || name.Trim().Length == 0)
            {
                name = Providers.DefaultName(type);
            }
            else
            {
                name = name.Trim();
            }
            string normalizedBase = Providers.NormalizeBaseUrl(baseUrl);
            if (normalizedBase.Length == 0 || !Providers.IsValidBaseUrl(normalizedBase))
            {
                normalizedBase = Providers.DefaultBaseUrl(type);
            }
            baseUrl = normalizedBase;
            if (string.IsNullOrEmpty(model) || model.Trim().Length == 0)
            {
                model = Providers.DefaultModel(type);
            }
            else
            {
                model = model.Trim();
            }
            models = NormalizeModelList(models);
            thinking = Defaults.NormalizeThinking(thinking);
            if (apiKeyProtected == null)
            {
                apiKeyProtected = string.Empty;
            }
            if (apiKeyPlain == null)
            {
                apiKeyPlain = string.Empty;
            }
        }

        /// <summary>深拷贝（含明文 Key，供配置对话框编辑与回滚）。</summary>
        public ApiConfig Clone()
        {
            ApiConfig copy = new ApiConfig();
            copy.id = id;
            copy.name = name;
            copy.type = type;
            copy.baseUrl = baseUrl;
            copy.model = model;
            copy.models = new List<string>();
            if (models != null)
            {
                for (int i = 0; i < models.Count; i++)
                {
                    copy.models.Add(models[i]);
                }
            }
            copy.thinking = thinking;
            copy.apiKeyProtected = apiKeyProtected;
            copy.apiKeyPlain = apiKeyPlain;
            return copy;
        }

        /// <summary>清洗模型列表：去掉 null/空串并去重（保持原顺序）。</summary>
        public static List<string> NormalizeModelList(List<string> source)
        {
            List<string> result = new List<string>();
            if (source == null)
            {
                return result;
            }
            for (int i = 0; i < source.Count; i++)
            {
                string item = source[i] == null ? string.Empty : source[i].Trim();
                if (item.Length > 0 && !result.Contains(item))
                {
                    result.Add(item);
                }
            }
            return result;
        }
    }

    /// <summary>应用配置（config.json）。</summary>
    public class AppConfig
    {
        /// <summary>
        /// 配置结构版本。构造函数默认 0（不是 Defaults.SchemaVersion）是刻意的：
        /// JavaScriptSerializer 只对 JSON 中出现的键赋值，因此旧 config.json 缺该键时
        /// 保留 0，才能被识别为「需要升级」；全新安装同样从 0 起步，加载时统一升级到当前版本。
        /// </summary>
        public int schemaVersion { get; set; }

        /// <summary>API 配置清单（2.2.0 起支持多个服务商；旧版单配置在加载时自动迁移）。</summary>
        public List<ApiConfig> apiConfigs { get; set; }

        /// <summary>当前生效的配置 id。</summary>
        public string activeId { get; set; }

        /// <summary>文本区字号（磅，2.1.0 新增）：只作用于主窗口与查看窗口的「用户输入」「英文提示词」。</summary>
        public int fontSize { get; set; }

        /// <summary>提示词缓存条数（2.2.0 新增，默认 20，最大 100）。</summary>
        public int cacheLimit { get; set; }

        public WindowConfig window { get; set; }
        /// <summary>查看窗口几何与分栏（2.0 新增，旧配置缺失时自动填默认）。</summary>
        public ViewConfig viewWindow { get; set; }

        public AppConfig()
        {
            schemaVersion = 0;
            apiConfigs = new List<ApiConfig>();
            activeId = string.Empty;
            fontSize = Defaults.FontSizeBase;
            cacheLimit = Defaults.CacheLimitDefault;
            window = new WindowConfig();
            viewWindow = new ViewConfig();
        }

        /// <summary>补齐缺失/非法字段。</summary>
        public void Normalize()
        {
            if (apiConfigs == null)
            {
                apiConfigs = new List<ApiConfig>();
            }
            List<ApiConfig> cleaned = new List<ApiConfig>();
            List<string> usedIds = new List<string>();
            for (int i = 0; i < apiConfigs.Count; i++)
            {
                ApiConfig entry = apiConfigs[i];
                if (entry == null)
                {
                    continue;
                }
                entry.Normalize();
                if (string.IsNullOrEmpty(entry.id) || usedIds.Contains(entry.id))
                {
                    entry.id = NewApiId(usedIds);
                }
                usedIds.Add(entry.id);
                cleaned.Add(entry);
            }
            apiConfigs = cleaned;
            if (apiConfigs.Count == 0)
            {
                ApiConfig builtIn = new ApiConfig();
                builtIn.id = Providers.DeepSeekId;
                builtIn.type = Providers.TypeDeepSeek;
                builtIn.name = Providers.DeepSeekDefaultName;
                builtIn.baseUrl = Providers.DeepSeekBaseUrl;
                builtIn.model = Providers.DeepSeekDefaultModel;
                builtIn.models = new List<string>();
                builtIn.thinking = Defaults.ThinkingDefault;
                apiConfigs.Add(builtIn);
            }
            if (string.IsNullOrEmpty(activeId) || FindApi(activeId) == null)
            {
                activeId = apiConfigs[0].id;
            }

            fontSize = Defaults.NormalizeFontSize(fontSize);
            cacheLimit = Defaults.NormalizeCacheLimit(cacheLimit);
            if (window == null)
            {
                window = new WindowConfig();
            }
            if (window.width < Defaults.WindowMinWidth)
            {
                window.width = Defaults.WindowWidth;
            }
            if (window.height < Defaults.WindowMinHeight)
            {
                window.height = Defaults.WindowHeight;
            }
            if (viewWindow == null)
            {
                viewWindow = new ViewConfig();
            }
            if (viewWindow.width < Defaults.ViewWindowMinWidth)
            {
                viewWindow.width = Defaults.ViewWindowWidth;
            }
            if (viewWindow.height < Defaults.ViewWindowMinHeight)
            {
                viewWindow.height = Defaults.ViewWindowHeight;
            }
            if (viewWindow.listWidth <= 0)
            {
                viewWindow.listWidth = Defaults.ViewListWidth;
            }
            if (viewWindow.sourceHeight <= 0)
            {
                viewWindow.sourceHeight = Defaults.ViewSourceHeight;
            }
        }

        /// <summary>按 id 查找 API 配置，找不到返回 null。</summary>
        public ApiConfig FindApi(string id)
        {
            if (apiConfigs == null || string.IsNullOrEmpty(id))
            {
                return null;
            }
            for (int i = 0; i < apiConfigs.Count; i++)
            {
                if (apiConfigs[i] != null && apiConfigs[i].id == id)
                {
                    return apiConfigs[i];
                }
            }
            return null;
        }

        /// <summary>取当前生效的 API 配置（配置未就绪时回落到第一条）。</summary>
        public ApiConfig GetActiveApi()
        {
            ApiConfig active = FindApi(activeId);
            if (active == null && apiConfigs != null && apiConfigs.Count > 0)
            {
                active = apiConfigs[0];
            }
            return active;
        }

        /// <summary>生成一个未占用的自定义配置 id。</summary>
        public static string NewApiId(List<string> usedIds)
        {
            string candidate = "api-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            if (usedIds != null)
            {
                while (usedIds.Contains(candidate))
                {
                    candidate = "api-" + Guid.NewGuid().ToString("N").Substring(0, 8);
                }
            }
            return candidate;
        }
    }

    /// <summary>提示词缓存记录（2.2.0 新增，最新的排在最前）。</summary>
    public class CacheEntry
    {
        /// <summary>生成时间（yyyy-MM-dd HH:mm:ss，同时作为列表显示文本）。</summary>
        public string time { get; set; }
        public string source { get; set; }
        public string content { get; set; }
        public string imagePath { get; set; }
        public bool isPony { get; set; }

        public CacheEntry()
        {
            time = string.Empty;
            source = string.Empty;
            content = string.Empty;
            imagePath = string.Empty;
            isPony = false;
        }

        /// <summary>列表显示文本：只显示时间，空时间用占位文字。</summary>
        [ScriptIgnore]
        public string Display
        {
            get { return string.IsNullOrEmpty(time) ? "（无时间）" : time; }
        }
    }

    /// <summary>已保存的提示词记录。</summary>
    public class SavedEntry
    {
        public string title { get; set; }
        public string content { get; set; }
        /// <summary>用户输入原文（旧版本记录可能没有该字段）。</summary>
        public string source { get; set; }
        public string time { get; set; }
        /// <summary>生成时所用图片的原始路径；无图为空串（2.0 新增）。</summary>
        public string imagePath { get; set; }
        /// <summary>缩略图文件名（仅文件名，位于 thumbs\ 下）；无图为空串（2.0 新增）。</summary>
        public string thumbFile { get; set; }
        /// <summary>生成时用户输入是否包含 Pony Mode 标签（2.0 新增）。</summary>
        public bool isPony { get; set; }

        public SavedEntry()
        {
            title = string.Empty;
            content = string.Empty;
            source = string.Empty;
            time = string.Empty;
            imagePath = string.Empty;
            thumbFile = string.Empty;
            isPony = false;
        }

        /// <summary>
        /// 用户可编辑的标题文本：只含用户自己输入的部分，不含列表显示时派生的
        /// <Pony> 前缀与保存时间。「修改标题」以此预填，也以此写回。
        /// </summary>
        [ScriptIgnore]
        public string EditableTitle
        {
            get { return title == null ? string.Empty : title; }
        }

        /// <summary>
        /// 列表显示文本。Pony 前缀按 isPony 派生，不写入 title / content 字段。
        /// </summary>
        [ScriptIgnore]
        public string Display
        {
            get
            {
                string t = string.IsNullOrEmpty(title) ? "无标题" : title;
                string prefix = isPony ? Defaults.PonyDisplayPrefix : string.Empty;
                if (string.IsNullOrEmpty(time))
                {
                    return prefix + t;
                }
                return prefix + t + "（" + time + "）";
            }
        }
    }

    /// <summary>
    /// 配置与数据读写：config.json / prompt.txt / saved.json，以及 API Key 的 DPAPI 加解密。
    /// </summary>
    internal static class Storage
    {
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);
        private static readonly object SyncRoot = new object();
        private static AppConfig _config;
        private static bool _decryptFailed;
        private static bool _configLoadFailed;
        private static string _decryptMessage;
        private static string _dataDir;
        private static bool _isPortableDataDir;
        private static bool _justMigrated;
        private static string _migratedFromDir;

        /// <summary>
        /// 应用数据目录：优先使用 EXE 同级的 data\（便携模式），
        /// 该目录不可写时回落到 %APPDATA%\prompt-generator（与旧版行为一致）。
        /// </summary>
        public static string AppDir
        {
            get
            {
                if (_dataDir == null)
                {
                    string exeDir = GetExeBaseDir();
                    string roaming = GetRoamingDataDir();
                    bool migrated;
                    string migratedFrom;
                    string resolved = ResolveDataDir(exeDir, roaming, out migrated, out migratedFrom);
                    _dataDir = resolved;
                    _isPortableDataDir = string.Equals(resolved,
                        GetPortableDataDir(exeDir), StringComparison.OrdinalIgnoreCase);
                    _justMigrated = migrated;
                    _migratedFromDir = migrated ? migratedFrom : string.Empty;
                }
                return _dataDir;
            }
        }

        /// <summary>当前是否使用 EXE 同级的便携数据目录。</summary>
        public static bool IsPortableDataDir
        {
            get { string unused = AppDir; return _isPortableDataDir; }
        }

        /// <summary>本次启动是否刚从 %APPDATA% 迁移过数据。</summary>
        public static bool JustMigrated
        {
            get { string unused = AppDir; return _justMigrated; }
        }

        /// <summary>迁移前的旧数据目录（未迁移时为空串）。</summary>
        public static string MigratedFromDir
        {
            get { string unused = AppDir; return _migratedFromDir; }
        }

        /// <summary>程序所在目录（以 \ 结尾）。</summary>
        public static string GetExeBaseDir()
        {
            try
            {
                return AppDomain.CurrentDomain.BaseDirectory;
            }
            catch (Exception)
            {
                return ".";
            }
        }

        /// <summary>便携数据目录：EXE 同级的 data\。</summary>
        public static string GetPortableDataDir(string exeBaseDir)
        {
            return Path.Combine(exeBaseDir == null ? string.Empty : exeBaseDir, Defaults.DataDirName);
        }

        /// <summary>旧版数据目录：%APPDATA%\prompt-generator。</summary>
        public static string GetRoamingDataDir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), Defaults.AppFolderName);
        }

        /// <summary>
        /// 目录是否真实可写：尝试创建目录并写入探针文件，再确认文件确实落在该目录中。
        /// 确认落盘这一步用于排除 UAC 虚拟化（写入被重定向到 VirtualStore 的假成功）。
        /// 任何异常（无权限、只读盘、网络共享、受控文件夹等）均返回 false。
        /// </summary>
        public static bool IsDirectoryWritable(string dir)
        {
            if (string.IsNullOrEmpty(dir))
            {
                return false;
            }
            string probe = null;
            try
            {
                Directory.CreateDirectory(dir);
                probe = Path.Combine(dir, ".write-test-" + Guid.NewGuid().ToString("N"));
                using (FileStream stream = new FileStream(probe, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.WriteByte(1);
                }
                bool visible = File.Exists(probe);
                return visible;
            }
            catch (Exception)
            {
                return false;
            }
            finally
            {
                if (probe != null)
                {
                    try
                    {
                        if (File.Exists(probe))
                        {
                            File.Delete(probe);
                        }
                    }
                    catch (Exception)
                    {
                        // 探针删除失败不影响判定
                    }
                }
            }
        }

        /// <summary>是否应执行旧数据迁移：选了便携目录、便携目录尚无配置、旧目录有配置。</summary>
        public static bool ShouldMigrate(bool portableChosen, bool portableConfigExists, bool roamingConfigExists)
        {
            return portableChosen && !portableConfigExists && roamingConfigExists;
        }

        /// <summary>
        /// 内置 DeepSeek 条目的名称是否需要矫正为默认名：
        /// 为空，或旧版迁移遗留的与模型同名（如 deepseek-flash）、或等于默认模型名时均视为旧值。
        /// </summary>
        public static bool IsStaleBuiltInName(string name, string model)
        {
            string n = name == null ? string.Empty : name.Trim();
            string m = model == null ? string.Empty : model.Trim();
            if (n.Length == 0)
            {
                return true;
            }
            if (m.Length > 0 && string.Equals(n, m, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            return string.Equals(n, Providers.DeepSeekDefaultModel, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 解析本次使用的数据目录。便携目录可写时使用便携目录；
        /// 若旧目录有数据则先复制到便携目录；迁移失败时回落到旧目录，避免看起来像丢了配置。
        /// </summary>
        public static string ResolveDataDir(string exeBaseDir, string roamingDir, out bool migrated, out string migratedFrom)
        {
            migrated = false;
            migratedFrom = string.Empty;
            string portable = GetPortableDataDir(exeBaseDir);
            if (!IsDirectoryWritable(portable))
            {
                return roamingDir;
            }
            bool portableConfig = File.Exists(Path.Combine(portable, "config.json"));
            bool roamingConfig = File.Exists(Path.Combine(roamingDir, "config.json"));
            if (ShouldMigrate(true, portableConfig, roamingConfig))
            {
                if (TryMigrateData(roamingDir, portable))
                {
                    migrated = true;
                    migratedFrom = roamingDir;
                    return portable;
                }
                return roamingDir;
            }
            return portable;
        }

        /// <summary>
        /// 把旧目录的数据复制到新目录（不删除旧数据）。config.json 最后复制，
        /// 作为「迁移完成」的标记；中途失败时下次启动会自然重试。
        /// </summary>
        public static bool TryMigrateData(string sourceDir, string targetDir)
        {
            try
            {
                if (string.IsNullOrEmpty(sourceDir) || string.IsNullOrEmpty(targetDir))
                {
                    return false;
                }
                if (!Directory.Exists(sourceDir))
                {
                    return false;
                }
                Directory.CreateDirectory(targetDir);

                string[] files = new string[] { "prompt.txt", "saved.json", "cache.json" };
                for (int i = 0; i < files.Length; i++)
                {
                    string src = Path.Combine(sourceDir, files[i]);
                    if (File.Exists(src))
                    {
                        File.Copy(src, Path.Combine(targetDir, files[i]), true);
                    }
                }

                string srcThumbs = Path.Combine(sourceDir, "thumbs");
                if (Directory.Exists(srcThumbs))
                {
                    string dstThumbs = Path.Combine(targetDir, "thumbs");
                    Directory.CreateDirectory(dstThumbs);
                    string[] thumbs = Directory.GetFiles(srcThumbs);
                    for (int i = 0; i < thumbs.Length; i++)
                    {
                        File.Copy(thumbs[i], Path.Combine(dstThumbs, Path.GetFileName(thumbs[i])), true);
                    }
                }

                // config.json 最后复制：复制成功即代表本轮迁移完成
                string srcConfig = Path.Combine(sourceDir, "config.json");
                if (File.Exists(srcConfig))
                {
                    File.Copy(srcConfig, Path.Combine(targetDir, "config.json"), true);
                }
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        public static string ConfigPath
        {
            get { return Path.Combine(AppDir, "config.json"); }
        }

        public static string PromptPath
        {
            get { return Path.Combine(AppDir, "prompt.txt"); }
        }

        public static string SavedPath
        {
            get { return Path.Combine(AppDir, "saved.json"); }
        }

        /// <summary>提示词缓存文件路径。</summary>
        public static string CachePath
        {
            get { return Path.Combine(AppDir, "cache.json"); }
        }

        /// <summary>缩略图目录（保存带图记录时才创建）。</summary>
        public static string ThumbsDir
        {
            get { return Path.Combine(AppDir, "thumbs"); }
        }

        /// <summary>
        /// 判断是否需要写入内置默认提示词：文件不存在（全新安装）或配置来自 2.0 之前的版本（升级重置）。
        /// 2.2.0 起 schemaVersion 已升至 3，但重置策略仍只针对 2.0 之前，
        /// 因此以 PromptResetSchemaVersion 为界，避免 2.2.0 升级时误重置用户的 prompt.txt。
        /// </summary>
        public static bool ShouldResetPrompt(bool promptFileExists, int schemaVersion)
        {
            if (!promptFileExists)
            {
                return true;
            }
            return schemaVersion < Defaults.PromptResetSchemaVersion;
        }

        /// <summary>解密 API Key 是否失败（换用户/换机器）。</summary>
        public static bool DecryptFailed
        {
            get { return _decryptFailed; }
        }

        /// <summary>config.json 是否解析失败（已恢复默认配置）。</summary>
        public static bool ConfigLoadFailed
        {
            get { return _configLoadFailed; }
        }

        /// <summary>解密失败的原因说明。</summary>
        public static string DecryptMessage
        {
            get { return _decryptMessage; }
        }

        /// <summary>当前配置（首次访问时自动加载）。</summary>
        public static AppConfig Config
        {
            get
            {
                lock (SyncRoot)
                {
                    if (_config == null)
                    {
                        Load();
                    }
                    return _config;
                }
            }
        }

        /// <summary>确保数据目录与各文件存在，并载入配置。</summary>
        public static void Load()
        {
            lock (SyncRoot)
            {
                Directory.CreateDirectory(AppDir);

                AppConfig cfg = new AppConfig();
                bool configLoadFailed = false;
                if (File.Exists(ConfigPath))
                {
                    try
                    {
                        string json = ReadAllText(ConfigPath);
                        AppConfig loaded = JsonUtil.Deserialize<AppConfig>(json);
                        if (loaded != null)
                        {
                            cfg = loaded;
                        }
                        MigrateLegacySingleConfig(cfg, json);
                    }
                    catch (Exception ex)
                    {
                        // 配置损坏：使用默认值，但保留原文件以便排查，并在启动时提示用户
                        TryBackupCorrupt(ConfigPath);
                        configLoadFailed = true;
                        _decryptMessage = "配置文件 config.json 解析失败，已临时使用默认配置（原文件已备份为 config.json.bad）：" + ex.Message;
                    }
                }
                cfg.Normalize();

                // 矫正内置 DeepSeek 的服务商名（旧版迁移可能把模型名带进名称字段）
                bool repairedName = false;
                for (int i = 0; i < cfg.apiConfigs.Count; i++)
                {
                    ApiConfig entry = cfg.apiConfigs[i];
                    if (entry != null && entry.id == Providers.DeepSeekId && Providers.IsDeepSeek(entry.type)
                        && IsStaleBuiltInName(entry.name, entry.model))
                    {
                        entry.name = Providers.DeepSeekDefaultName;
                        repairedName = true;
                    }
                }

                _configLoadFailed = configLoadFailed;
                _decryptFailed = false;
                for (int i = 0; i < cfg.apiConfigs.Count; i++)
                {
                    ApiConfig entry = cfg.apiConfigs[i];
                    entry.apiKeyPlain = string.Empty;
                    if (string.IsNullOrEmpty(entry.apiKeyProtected))
                    {
                        continue;
                    }
                    string plain;
                    string error;
                    if (TryUnprotect(entry.apiKeyProtected, out plain, out error))
                    {
                        entry.apiKeyPlain = plain;
                    }
                    else
                    {
                        // 任一条目解密失败均提示重新输入，并保留首条失败原因
                        if (!_decryptFailed)
                        {
                            _decryptFailed = true;
                            _decryptMessage = "「" + entry.name + "」" + error;
                        }
                    }
                }

                _config = cfg;

                bool needSaveConfig = !File.Exists(ConfigPath) || repairedName;

                // 2.0 升级策略：内置默认提示词换为综合版英文，升级时直接重置 prompt.txt，
                // 不保留旧的自定义内容（见技术方案 7.3）；仅对 2.0 之前版本的配置生效
                if (ShouldResetPrompt(File.Exists(PromptPath), cfg.schemaVersion))
                {
                    WritePrompt(Defaults.DefaultSystemPrompt);
                }

                if (cfg.schemaVersion < Defaults.SchemaVersion)
                {
                    cfg.schemaVersion = Defaults.SchemaVersion;
                    needSaveConfig = true;
                }

                if (!File.Exists(SavedPath))
                {
                    SaveSaved(new List<SavedEntry>());
                }
                if (!File.Exists(CachePath))
                {
                    SaveCache(new List<CacheEntry>());
                }
                if (needSaveConfig)
                {
                    SaveConfig();
                }
            }
        }

        /// <summary>
        /// 2.2.0 之前是单一配置（顶层 keyName / apiKeyProtected / model / thinking），
        /// 加载时将其迁移为一条内置 DeepSeek 配置。新格式（含 apiConfigs 键）不受影响。
        /// </summary>
        private static void MigrateLegacySingleConfig(AppConfig cfg, string json)
        {
            if (cfg == null || string.IsNullOrEmpty(json))
            {
                return;
            }
            if (cfg.apiConfigs != null && cfg.apiConfigs.Count > 0)
            {
                return;
            }
            Dictionary<string, object> raw;
            if (!JsonUtil.TryDeserializeObject(json, out raw))
            {
                return;
            }
            if (raw.ContainsKey("apiConfigs"))
            {
                return;
            }
            if (!raw.ContainsKey("apiKeyProtected") && !raw.ContainsKey("keyName")
                && !raw.ContainsKey("model") && !raw.ContainsKey("thinking"))
            {
                return;
            }

            ApiConfig entry = new ApiConfig();
            entry.id = Providers.DeepSeekId;
            entry.type = Providers.TypeDeepSeek;
            string name = JsonUtil.GetString(raw, "keyName").Trim();
            entry.name = name.Length == 0 ? Providers.DeepSeekDefaultName : name;
            entry.baseUrl = Providers.DeepSeekBaseUrl;
            string model = JsonUtil.GetString(raw, "model").Trim();
            entry.model = model.Length == 0 ? Providers.DeepSeekDefaultModel : model;
            entry.thinking = Defaults.NormalizeThinking(JsonUtil.GetString(raw, "thinking"));
            entry.apiKeyProtected = JsonUtil.GetString(raw, "apiKeyProtected");

            cfg.apiConfigs = new List<ApiConfig>();
            cfg.apiConfigs.Add(entry);
            cfg.activeId = entry.id;
        }

        /// <summary>把当前配置写回 config.json。</summary>
        public static void SaveConfig()
        {
            lock (SyncRoot)
            {
                if (_config == null)
                {
                    return;
                }
                Directory.CreateDirectory(AppDir);
                string json = JsonUtil.Serialize(_config);
                WriteFileAtomic(ConfigPath, json);
            }
        }

        /// <summary>取当前生效的 API 配置。</summary>
        public static ApiConfig GetActiveConfig()
        {
            return Config.GetActiveApi();
        }

        /// <summary>
        /// 把刷新到的模型列表写回指定配置并立即落盘（配置对话框中刷新成功后调用）。
        /// 配置尚不存在（新增但未保存）或写盘失败时返回 false；写盘失败会回滚内存。
        /// </summary>
        public static bool UpdateApiModels(string id, List<string> models)
        {
            lock (SyncRoot)
            {
                if (string.IsNullOrEmpty(id))
                {
                    return false;
                }
                AppConfig cfg = Config;
                ApiConfig entry = cfg.FindApi(id);
                if (entry == null)
                {
                    return false;
                }
                List<string> oldModels = entry.models;
                entry.models = ApiConfig.NormalizeModelList(models);
                try
                {
                    SaveConfig();
                    return true;
                }
                catch (Exception)
                {
                    entry.models = oldModels;
                    return false;
                }
            }
        }

        /// <summary>
        /// 用配置对话框提交的新清单整体替换配置并写盘；写盘失败时回滚内存中的字段，
        /// 避免未落盘的值被后续任何一次 SaveConfig（如关闭查看窗口写几何）静默写进文件。
        /// </summary>
        public static void ReplaceConfigList(List<ApiConfig> configs, string activeId, int fontSize, int cacheLimit)
        {
            lock (SyncRoot)
            {
                AppConfig cfg = Config;
                List<ApiConfig> oldList = cfg.apiConfigs;
                string oldActive = cfg.activeId;
                int oldFont = cfg.fontSize;
                int oldCache = cfg.cacheLimit;

                cfg.apiConfigs = configs == null ? new List<ApiConfig>() : configs;
                cfg.activeId = activeId == null ? string.Empty : activeId;
                cfg.fontSize = fontSize;
                cfg.cacheLimit = cacheLimit;
                cfg.Normalize();
                try
                {
                    SaveConfig();
                }
                catch (Exception)
                {
                    cfg.apiConfigs = oldList;
                    cfg.activeId = oldActive;
                    cfg.fontSize = oldFont;
                    cfg.cacheLimit = oldCache;
                    throw;
                }
            }
        }

        /// <summary>读取系统提示词（每次生成前调用，改完即生效）。</summary>
        public static string ReadPrompt()
        {
            try
            {
                if (!File.Exists(PromptPath))
                {
                    return Defaults.DefaultSystemPrompt;
                }
                string text = ReadAllText(PromptPath);
                return NormalizeNewlines(text);
            }
            catch (Exception ex)
            {
                throw new IOException("读取系统提示词失败：" + ex.Message, ex);
            }
        }

        /// <summary>写入系统提示词（临时文件 + 原子替换）。</summary>
        public static void WritePrompt(string text)
        {
            Directory.CreateDirectory(AppDir);
            WriteFileAtomic(PromptPath, NormalizeNewlines(text));
        }

        /// <summary>
        /// 统一换行为 CRLF：WinForms 文本框只有 CRLF 才能正确显示换行；
        /// 归一化是确定性的，不影响请求前缀的字节稳定性。
        /// </summary>
        public static string NormalizeNewlines(string text)
        {
            if (text == null)
            {
                return string.Empty;
            }
            string unified = text.Replace("\r\n", "\n").Replace("\r", "\n");
            return unified.Replace("\n", "\r\n");
        }

        /// <summary>读取已保存的提示词列表（读取失败时返回空列表，详见重载）。</summary>
        public static List<SavedEntry> LoadSaved()
        {
            bool failed;
            return LoadSaved(out failed);
        }

        /// <summary>
        /// 读取已保存的提示词列表。loadFailed 为 true 表示 saved.json 解析失败
        /// （此时返回空列表，调用方不得把空列表写回，否则会丢光用户记录）。
        /// </summary>
        public static List<SavedEntry> LoadSaved(out bool loadFailed)
        {
            loadFailed = false;
            List<SavedEntry> list = new List<SavedEntry>();
            try
            {
                if (!File.Exists(SavedPath))
                {
                    return list;
                }
                string json = ReadAllText(SavedPath);
                if (string.IsNullOrEmpty(json) || json.Trim().Length == 0)
                {
                    return list;
                }
                List<SavedEntry> loaded = JsonUtil.Deserialize<List<SavedEntry>>(json);
                if (loaded != null)
                {
                    for (int i = 0; i < loaded.Count; i++)
                    {
                        SavedEntry e = loaded[i];
                        if (e == null)
                        {
                            continue;
                        }
                        if (e.title == null)
                        {
                            e.title = string.Empty;
                        }
                        if (e.content == null)
                        {
                            e.content = string.Empty;
                        }
                        if (e.source == null)
                        {
                            // 旧版本保存的记录没有用户输入字段
                            e.source = string.Empty;
                        }
                        if (e.time == null)
                        {
                            e.time = string.Empty;
                        }
                        if (e.imagePath == null)
                        {
                            // 旧版本记录没有图片字段
                            e.imagePath = string.Empty;
                        }
                        if (e.thumbFile == null)
                        {
                            e.thumbFile = string.Empty;
                        }
                        list.Add(e);
                    }
                }
            }
            catch (Exception)
            {
                // 解析失败：返回空列表但置位失败标志，原文件保留并另行备份
                TryBackupCorrupt(SavedPath);
                loadFailed = true;
            }
            return list;
        }

        /// <summary>整体写回已保存的提示词列表（临时文件 + 原子替换）。</summary>
        public static void SaveSaved(List<SavedEntry> entries)
        {
            Directory.CreateDirectory(AppDir);
            if (entries == null)
            {
                entries = new List<SavedEntry>();
            }
            string json = JsonUtil.Serialize(entries);
            WriteFileAtomic(SavedPath, json);
        }

        /// <summary>读取提示词缓存（读取失败时返回空列表，详见重载）。</summary>
        public static List<CacheEntry> LoadCache()
        {
            bool failed;
            return LoadCache(out failed);
        }

        /// <summary>
        /// 读取提示词缓存列表。loadFailed 为 true 表示 cache.json 解析失败
        /// （此时返回空列表，调用方不得把空列表写回，否则会清空缓存）。
        /// </summary>
        public static List<CacheEntry> LoadCache(out bool loadFailed)
        {
            loadFailed = false;
            List<CacheEntry> list = new List<CacheEntry>();
            try
            {
                if (!File.Exists(CachePath))
                {
                    return list;
                }
                string json = ReadAllText(CachePath);
                if (string.IsNullOrEmpty(json) || json.Trim().Length == 0)
                {
                    return list;
                }
                List<CacheEntry> loaded = JsonUtil.Deserialize<List<CacheEntry>>(json);
                if (loaded != null)
                {
                    for (int i = 0; i < loaded.Count; i++)
                    {
                        CacheEntry e = loaded[i];
                        if (e == null)
                        {
                            continue;
                        }
                        if (e.time == null) { e.time = string.Empty; }
                        if (e.source == null) { e.source = string.Empty; }
                        if (e.content == null) { e.content = string.Empty; }
                        if (e.imagePath == null) { e.imagePath = string.Empty; }
                        list.Add(e);
                    }
                }
            }
            catch (Exception)
            {
                TryBackupCorrupt(CachePath);
                loadFailed = true;
            }
            return list;
        }

        /// <summary>整体写回提示词缓存列表（临时文件 + 原子替换）。</summary>
        public static void SaveCache(List<CacheEntry> entries)
        {
            Directory.CreateDirectory(AppDir);
            if (entries == null)
            {
                entries = new List<CacheEntry>();
            }
            string json = JsonUtil.Serialize(entries);
            WriteFileAtomic(CachePath, json);
        }

        /// <summary>
        /// 插入缓存条日的纯函数：新条目放最前（最新在最上），
        /// 超过上限后丢弃末尾（最旧）的条目。返回新列表，原列表不变。
        /// </summary>
        public static List<CacheEntry> InsertCacheEntry(List<CacheEntry> entries, CacheEntry entry, int limit)
        {
            int max = Defaults.NormalizeCacheLimit(limit);
            List<CacheEntry> result = new List<CacheEntry>();
            if (entry != null)
            {
                result.Add(entry);
            }
            if (entries != null)
            {
                for (int i = 0; i < entries.Count && result.Count < max; i++)
                {
                    if (entries[i] != null)
                    {
                        result.Add(entries[i]);
                    }
                }
            }
            return result;
        }

        /// <summary>裁剪缓存到指定条数（保留最前的新条目），返回新列表。</summary>
        public static List<CacheEntry> TrimCache(List<CacheEntry> entries, int limit)
        {
            int max = Defaults.NormalizeCacheLimit(limit);
            List<CacheEntry> result = new List<CacheEntry>();
            if (entries == null)
            {
                return result;
            }
            for (int i = 0; i < entries.Count && result.Count < max; i++)
            {
                if (entries[i] != null)
                {
                    result.Add(entries[i]);
                }
            }
            return result;
        }

        /// <summary>把一条生成结果写入缓存最前（生成成功后调用；失败不打扰生成流程）。</summary>
        public static void AddCacheEntry(CacheEntry entry, int limit)
        {
            lock (SyncRoot)
            {
                bool loadFailed;
                List<CacheEntry> current = LoadCache(out loadFailed);
                if (loadFailed)
                {
                    // 损坏文件已备份为 .bad，缓存本身可丢弃
                    current = new List<CacheEntry>();
                }
                List<CacheEntry> next = InsertCacheEntry(current, entry, limit);
                SaveCache(next);
            }
        }

        /// <summary>返回移除指定下标集合后的缓存新列表（原列表不变）。</summary>
        public static List<CacheEntry> RemoveCacheIndices(List<CacheEntry> entries, IList<int> indices)
        {
            List<CacheEntry> remaining = new List<CacheEntry>();
            if (entries == null)
            {
                return remaining;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (indices != null && indices.Contains(i))
                {
                    continue;
                }
                remaining.Add(entries[i]);
            }
            return remaining;
        }

        /// <summary>批量删除缓存事务：写盘成功才交出提交后的列表，写盘失败时原列表不变。</summary>
        public static bool TryRemoveCacheIndices(List<CacheEntry> entries, IList<int> indices,
            Action<List<CacheEntry>> save, out List<CacheEntry> committed, out string error)
        {
            committed = null;
            error = string.Empty;
            if (save == null)
            {
                error = "内部错误：未提供写盘委托。";
                return false;
            }
            List<CacheEntry> remaining = RemoveCacheIndices(entries, indices);
            try
            {
                save(remaining);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            committed = remaining;
            return true;
        }

        /// <summary>
        /// 删除列表第 index 条的可测事务：先用 <see cref="RemoveEntryAt"/> 算出新列表，
        /// 再交给 save 写盘；只有写盘成功才通过 committed 交出提交后的列表。
        /// 写盘失败（或 save 为 null）时返回 false，entries 与 committed 均不受影响。
        /// 调用方必须用 committed 替换自己的列表引用，不得先改原列表再写盘。
        /// 写盘动作以委托注入，因此「写盘失败不得提交」这条顺序性质可离线断言。
        /// </summary>
        public static bool TryRemoveEntryAt(List<SavedEntry> entries, int index,
            Action<List<SavedEntry>> save, out List<SavedEntry> committed, out string error)
        {
            committed = null;
            error = string.Empty;
            if (save == null)
            {
                error = "内部错误：未提供写盘委托。";
                return false;
            }

            List<SavedEntry> remaining = RemoveEntryAt(entries, index);
            try
            {
                save(remaining);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            committed = remaining;
            return true;
        }

        /// <summary>返回移除指定下标集合后的新列表（原列表不变）。</summary>
        public static List<SavedEntry> RemoveEntries(List<SavedEntry> entries, IList<int> indices)
        {
            List<SavedEntry> remaining = new List<SavedEntry>();
            if (entries == null)
            {
                return remaining;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (indices != null && indices.Contains(i))
                {
                    continue;
                }
                remaining.Add(entries[i]);
            }
            return remaining;
        }

        /// <summary>批量删除已保存记录事务：写盘成功才交出提交后的列表，写盘失败时原列表不变。</summary>
        public static bool TryRemoveEntries(List<SavedEntry> entries, IList<int> indices,
            Action<List<SavedEntry>> save, out List<SavedEntry> committed, out string error)
        {
            committed = null;
            error = string.Empty;
            if (save == null)
            {
                error = "内部错误：未提供写盘委托。";
                return false;
            }
            List<SavedEntry> remaining = RemoveEntries(entries, indices);
            try
            {
                save(remaining);
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            committed = remaining;
            return true;
        }

        /// <summary>
        /// 返回「移除 index 处记录」后的新列表，原列表不变（index 越界时返回等长副本）。
        /// 删除流程必须先拿到这份新列表、写盘成功后再把它换成内存列表：
        /// 若先改内存再写盘，写盘失败时列表行号与内存下标就会错位（详见 CHANGELOG 2.1.0 修复）。
        /// 抽成纯函数以便离线回归测试覆盖。
        /// </summary>
        public static List<SavedEntry> RemoveEntryAt(List<SavedEntry> entries, int index)
        {
            List<SavedEntry> remaining = new List<SavedEntry>();
            if (entries == null)
            {
                return remaining;
            }
            for (int i = 0; i < entries.Count; i++)
            {
                if (i != index)
                {
                    remaining.Add(entries[i]);
                }
            }
            return remaining;
        }

        /// <summary>
        /// 原子写文件：先写 .tmp，再替换目标文件，避免中断产生半截内容覆盖原文件。
        /// 保证：本方法抛异常时目标文件内容必为旧值（故调用方可把「抛异常」当作「未写入」）。
        /// 为此，目标被替换成功之后只允许做 best-effort 的收尾（清理 .bak），不得再抛异常。
        /// </summary>
        private static void WriteFileAtomic(string path, string content)
        {
            string temp = path + ".tmp";
            File.WriteAllText(temp, content, Utf8NoBom);

            if (!File.Exists(path))
            {
                File.Move(temp, path);
                return;
            }

            try
            {
                File.Replace(temp, path, null);
                return;
            }
            catch (Exception)
            {
                // File.Replace 在个别文件系统上不可用，退化为“先保底改名，再放入新文件”
            }

            string backup = path + ".bak";
            if (File.Exists(backup))
            {
                File.Delete(backup);
            }
            File.Move(path, backup);
            try
            {
                File.Move(temp, path);
            }
            catch (Exception)
            {
                // 放新文件失败：回滚保存旧文件，保证目标文件始终存在
                File.Move(backup, path);
                throw;
            }
            try
            {
                File.Delete(backup);
            }
            catch (Exception)
            {
                // 此时目标文件已是新内容，所以清 .bak 失败只能忽略：
                // 若让它冒泡，调用方会误以为「未写入」，内存与磁盘将分叉
                // （残留的 .bak 无害，下次写入时会先清掉）
            }
        }

        /// <summary>使用 DPAPI（CurrentUser）加密，输出 Base64。</summary>
        public static string Protect(string plain)
        {
            if (string.IsNullOrEmpty(plain))
            {
                return string.Empty;
            }
            byte[] data = Encoding.UTF8.GetBytes(plain);
            byte[] cipher = ProtectedData.Protect(data, null, DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(cipher);
        }

        /// <summary>解密 Base64 中的 DPAPI 密文。</summary>
        public static bool TryUnprotect(string protectedBase64, out string plain, out string error)
        {
            plain = string.Empty;
            error = string.Empty;
            if (string.IsNullOrEmpty(protectedBase64))
            {
                return false;
            }
            try
            {
                byte[] cipher = Convert.FromBase64String(protectedBase64);
                byte[] data = ProtectedData.Unprotect(cipher, null, DataProtectionScope.CurrentUser);
                plain = Encoding.UTF8.GetString(data);
                return true;
            }
            catch (Exception ex)
            {
                error = "API Key 解密失败（可能更换了 Windows 用户或机器），请在配置中重新输入：" + ex.Message;
                return false;
            }
        }

        /// <summary>错误信息脱敏：把可能出现的 Key 片段（所有已配置条目）替换掉。</summary>
        public static string Sanitize(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return string.Empty;
            }
            List<string> keys = new List<string>();
            try
            {
                AppConfig cfg = Config;
                if (cfg != null && cfg.apiConfigs != null)
                {
                    for (int i = 0; i < cfg.apiConfigs.Count; i++)
                    {
                        ApiConfig entry = cfg.apiConfigs[i];
                        if (entry != null && !string.IsNullOrEmpty(entry.apiKeyPlain))
                        {
                            keys.Add(entry.apiKeyPlain);
                        }
                    }
                }
            }
            catch (Exception)
            {
                // 配置未就绪时不脱敏
            }
            for (int i = 0; i < keys.Count; i++)
            {
                string plain = keys[i];
                if (plain.Length < 6)
                {
                    continue;
                }
                message = message.Replace(plain, "***");
                // 同时屏蔽常见的前缀/后缀片段
                if (plain.Length > 12)
                {
                    message = message.Replace(plain.Substring(0, 6), "***");
                    message = message.Replace(plain.Substring(plain.Length - 4), "***");
                }
            }
            return message;
        }

        private static string ReadAllText(string path)
        {
            // 自动识别 BOM；无 BOM 时按 UTF-8 读取
            return File.ReadAllText(path, Encoding.UTF8);
        }

        private static void TryBackupCorrupt(string path)
        {
            try
            {
                string bak = path + ".bad";
                if (File.Exists(bak))
                {
                    File.Delete(bak);
                }
                File.Copy(path, bak);
            }
            catch (Exception)
            {
                // 备份失败不影响主流程
            }
        }
    }
}
