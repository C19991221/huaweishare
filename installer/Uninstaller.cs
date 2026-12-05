using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HuaweiShareSetup
{
    /// <summary>
    /// 卸载逻辑，Setup.exe 与 Uninstall.exe 共用同一份。
    /// </summary>
    internal static class Uninstaller
    {
        public const string AppTitle = "华为分享 HuaweiShare";
        public const string ExeName = "HuaweiShare.exe";
        public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\HuaweiShare";
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        public static string DefaultDir()
        {
            string candidate = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "HuaweiShare");
            try
            {
                Directory.CreateDirectory(candidate);
                return candidate;
            }
            catch
            {
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "HuaweiShare");
            }
        }

        public static string ReadVersion(string installDir)
        {
            try
            {
                string exe = Path.Combine(installDir, ExeName);
                if (!File.Exists(exe)) return null;
                string v = FileVersionInfo.GetVersionInfo(exe).FileVersion;
                return string.IsNullOrEmpty(v) ? null : v.Trim();
            }
            catch { return null; }
        }

        public static string ReadInstalledDir()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(UninstallKey))
                {
                    if (k != null)
                    {
                        string v = k.GetValue("InstallLocation") as string;
                        if (!string.IsNullOrEmpty(v) && File.Exists(Path.Combine(v, ExeName))) return v;
                    }
                }
            }
            catch { }
            string candidate = DefaultDir();
            return File.Exists(Path.Combine(candidate, ExeName)) ? candidate : null;
        }

        public static void StopRunning()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("HuaweiShare"))
                {
                    try { p.Kill(); p.WaitForExit(4000); } catch { }
                }
            }
            catch { }
            Thread.Sleep(500);
        }

        public static void RemoveShortcuts()
        {
            try
            {
                string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "华为分享");
                if (Directory.Exists(startMenu)) Directory.Delete(startMenu, true);
            }
            catch { }
            try { File.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "华为分享.lnk")); } catch { }
        }

        public static void RemoveAutostart()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k != null) k.DeleteValue("HuaweiShare", false);
                }
            }
            catch { }
        }

        public static void RemoveContextMenu(string exePath)
        {
            // 右键菜单是上一版工具装出来的，卸载时一并清掉。
            foreach (string baseKey in new string[] { "*", "Directory" })
            {
                try
                {
                    Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\" + baseKey + @"\shell\HuaweiShare", false);
                }
                catch { }
            }
        }

        public static int Run(bool silent, string dirOverride)
        {
            string dir = dirOverride ?? ReadInstalledDir();
            if (string.IsNullOrEmpty(dir)) dir = DefaultDir();

            if (!silent)
            {
                string msg = "确定要卸载 " + AppTitle + " 吗？\r\n\r\n安装位置：" + dir +
                             "\r\n\r\n设置、绑定的设备和收件目录会保留。";
                if (MessageBox.Show(msg, AppTitle, MessageBoxButtons.OKCancel, MessageBoxIcon.Question) != DialogResult.OK)
                {
                    return 2;
                }
            }

            StopRunning();
            RemoveShortcuts();
            RemoveAutostart();
            RemoveContextMenu(dir);
            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKey, false); } catch { }

            string self = Assembly.GetExecutingAssembly().Location;
            bool selfInDir;
            try
            {
                selfInDir = string.Equals(Path.GetDirectoryName(Path.GetFullPath(self)), Path.GetFullPath(dir), StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                selfInDir = false;
            }
            if (Directory.Exists(dir))
            {
                if (selfInDir)
                {
                    // 卸载程序自己就在安装目录里，得先把自身复制出去再删目录。
                    try
                    {
                        string tmp = Path.Combine(Path.GetTempPath(), "hs-unins-" + Guid.NewGuid().ToString("N") + ".exe");
                        File.Copy(self, tmp, true);
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "cmd.exe",
                            Arguments = "/c ping 127.0.0.1 -n 3 >nul & rd /s /q \"" + dir + "\" & del /f /q \"" + tmp + "\"",
                            CreateNoWindow = true,
                            UseShellExecute = false,
                            WindowStyle = ProcessWindowStyle.Hidden
                        });
                    }
                    catch { }
                }
                else
                {
                    try { Directory.Delete(dir, true); } catch { }
                }
            }

            if (!silent) MessageBox.Show("已卸载。", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }
    }
}

