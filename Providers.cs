using System;

namespace PromptGenerator
{
    /// <summary>
    /// 服务商类型与接口地址拼装规则。均为纯函数，便于离线回归测试覆盖。
    /// 类型只有两种：deepseek（内置，带 thinking + 余额能力）与 openai（OpenAI 兼容，用户自定义）。
    /// </summary>
    internal static class Providers
    {
        /// <summary>内置 DeepSeek 类型。</summary>
        public const string TypeDeepSeek = "deepseek";

        /// <summary>OpenAI 兼容类型（自定义）。</summary>
        public const string TypeOpenAI = "openai";

        /// <summary>内置 DeepSeek 默认 API 地址。</summary>
        public const string DeepSeekBaseUrl = "https://api.deepseek.com";

        /// <summary>自定义配置的默认 API 地址。</summary>
        public const string OpenAIDefaultBaseUrl = "https://api.openai.com/v1";

        /// <summary>DeepSeek 默认模型名。</summary>
        public const string DeepSeekDefaultModel = "deepseek-flash";

        /// <summary>DeepSeek 默认显示名。</summary>
        public const string DeepSeekDefaultName = "DeepSeek";

        /// <summary>自定义配置的默认显示名。</summary>
        public const string CustomDefaultName = "自定义 API";

        /// <summary>内置 DeepSeek 配置的固定 id。</summary>
        public const string DeepSeekId = "deepseek";

        /// <summary>归一化类型：仅识别 deepseek，其余一律按 openai 兼容处理。</summary>
        public static string NormalizeType(string type)
        {
            if (string.Equals(type, TypeDeepSeek, StringComparison.OrdinalIgnoreCase))
            {
                return TypeDeepSeek;
            }
            return TypeOpenAI;
        }

        /// <summary>是否为内置 DeepSeek 类型。</summary>
        public static bool IsDeepSeek(string type)
        {
            return string.Equals(type, TypeDeepSeek, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>该类型是否支持余额查询（仅 DeepSeek）。</summary>
        public static bool SupportsBalance(string type)
        {
            return IsDeepSeek(type);
        }

        /// <summary>指定类型的默认 API 地址。</summary>
        public static string DefaultBaseUrl(string type)
        {
            return IsDeepSeek(type) ? DeepSeekBaseUrl : OpenAIDefaultBaseUrl;
        }

        /// <summary>指定类型的默认显示名。</summary>
        public static string DefaultName(string type)
        {
            return IsDeepSeek(type) ? DeepSeekDefaultName : CustomDefaultName;
        }

        /// <summary>指定类型的默认模型名（自定义配置留空，由用户填写）。</summary>
        public static string DefaultModel(string type)
        {
            return IsDeepSeek(type) ? DeepSeekDefaultModel : string.Empty;
        }

        /// <summary>地址归一化：去首尾空白与末尾的斜杠（保留协议与主机部分）。</summary>
        public static string NormalizeBaseUrl(string url)
        {
            if (url == null)
            {
                return string.Empty;
            }
            string result = url.Trim();
            while (result.EndsWith("/", StringComparison.Ordinal))
            {
                result = result.Substring(0, result.Length - 1);
            }
            return result;
        }

        /// <summary>地址是否合法：必须是绝对的 http:// 或 https:// 地址。</summary>
        public static bool IsValidBaseUrl(string url)
        {
            string normalized = NormalizeBaseUrl(url);
            if (normalized.Length == 0)
            {
                return false;
            }
            Uri uri;
            if (!Uri.TryCreate(normalized, UriKind.Absolute, out uri))
            {
                return false;
            }
            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;
        }

        /// <summary>对话补全地址：{baseUrl}/chat/completions；已填完整路径时原样使用。</summary>
        public static string BuildChatUrl(string baseUrl)
        {
            string b = NormalizeBaseUrl(baseUrl);
            if (b.Length == 0)
            {
                return string.Empty;
            }
            if (b.EndsWith("/chat/completions", StringComparison.OrdinalIgnoreCase))
            {
                return b;
            }
            return b + "/chat/completions";
        }

        /// <summary>模型列表地址：{baseUrl}/models；已填完整路径时原样使用。</summary>
        public static string BuildModelsUrl(string baseUrl)
        {
            string b = NormalizeBaseUrl(baseUrl);
            if (b.Length == 0)
            {
                return string.Empty;
            }
            if (b.EndsWith("/models", StringComparison.OrdinalIgnoreCase))
            {
                return b;
            }
            return b + "/models";
        }

        /// <summary>余额地址：{baseUrl}/user/balance；已填完整路径时原样使用。</summary>
        public static string BuildBalanceUrl(string baseUrl)
        {
            string b = NormalizeBaseUrl(baseUrl);
            if (b.Length == 0)
            {
                return string.Empty;
            }
            if (b.EndsWith("/user/balance", StringComparison.OrdinalIgnoreCase))
            {
                return b;
            }
            return b + "/user/balance";
        }

        /// <summary>取地址中的主机名（用于错误提示）；无法解析时返回空字符串。</summary>
        public static string GetHost(string url)
        {
            try
            {
                Uri uri;
                if (Uri.TryCreate(NormalizeBaseUrl(url), UriKind.Absolute, out uri))
                {
                    return uri.Host;
                }
            }
            catch (Exception)
            {
                // 解析失败按空主机处理
            }
            return string.Empty;
        }
    }
}
