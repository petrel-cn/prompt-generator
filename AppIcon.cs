using System;
using System.Drawing;
using System.Windows.Forms;

namespace PromptGenerator
{
    /// <summary>
    /// 窗口图标：WinForms 窗体未显式设置 Icon 时，窗口左上角与任务栏会使用系统默认图标，
    /// 即使 EXE 已通过 /win32icon 嵌入图标也不会自动带入窗口。这里从 EXE 的关联图标中取一次。
    /// </summary>
    internal static class AppIcon
    {
        /// <summary>为窗体设置与 EXE 一致的窗口图标；失败时保持默认图标，不影响启动。</summary>
        public static void Apply(Form form)
        {
            if (form == null)
            {
                return;
            }
            try
            {
                Icon icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (icon != null)
                {
                    form.Icon = icon;
                }
            }
            catch (Exception)
            {
                // 取图标失败不阻塞窗体创建
            }
        }
    }
}
