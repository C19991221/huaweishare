using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HuaweiShareSetup
{
    internal static class Program
    {
        private const string AppTitle = "华为分享 HuaweiShare";
        private const string AppVersion = "0.1.0";
        private const string ExeName = "HuaweiShare.exe";
        private const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\HuaweiShare";
        private const string PayloadResource = "payload.zip";

        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = false;
            bool uninstall = false;
            string dir = null;
            foreach (string a in args)
            {
                string s = a.Trim();
                if (s.Equals("/S", StringComparison.OrdinalIgnoreCase) || s.Equals("--silent", StringComparison.OrdinalIgnoreCase)) silent = true;
                else if (s.Equals("/U", StringComparison.OrdinalIgnoreCase) || s.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
                else if (s.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)) dir = s.Substring(3).Trim('"');
                else if (s.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase)) dir = s.Substring(6).Trim('"');
            }

            try
            {
                if (uninstall) return RunUninstall(silent);
                return RunInstall(silent, dir);
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show("操作失败：\r\n" + ex.Message, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }

        private static string DefaultDir()
        {
            return Uninstaller.DefaultDir();
        }

        private static string ReadInstalledDir()
        {
            return Uninstaller.ReadInstalledDir();
        }

        private static int RunInstall(bool silent, string dir)
        {
            string installedDir = ReadInstalledDir();
            string installedVersion = installedDir == null ? null : Uninstaller.ReadVersion(installedDir);
            bool upgrading = installedVersion != null;
            if (dir == null) dir = upgrading ? installedDir : DefaultDir();
            dir = Path.GetFullPath(dir);

            bool launch = true;
            if (!silent)
            {
                using (InstallForm form = new InstallForm(dir, upgrading, installedVersion))
                {
                    if (form.ShowDialog() != DialogResult.OK) return 2;
                    dir = Path.GetFullPath(form.InstallDir);
                    launch = form.LaunchAfter;
                }
            }

            Uninstaller.StopRunning();
            Directory.CreateDirectory(dir);
            ExtractPayload(dir);
            WriteUninstallEntry(dir);
            CreateShortcuts(dir);

            if (launch)
            {
                try
                {
                    string exe = Path.Combine(dir, ExeName);
                    Process.Start(new ProcessStartInfo { FileName = exe, WorkingDirectory = dir, UseShellExecute = true });
                }
                catch { }
            }
            else if (!silent)
            {
                MessageBox.Show("已安装到：\r\n" + dir, AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            return 0;
        }

        private static int RunUninstall(bool silent)
        {
            return Uninstaller.Run(silent, null);
        }


        /// <summary>
        /// 把内嵌的 payload.zip 解到安装目录。
        ///
        /// 注意：这里**不能**用 <c>ZipFile.ExtractToDirectory(zip, dir)</c> 的两参重载。
        /// .NET Framework 上的两参重载只要发现目标文件已存在就直接抛
        /// <see cref="IOException"/>，于是「覆盖安装 / 升级」这条路径必然失败
        /// （.NET Core 才有的三参 overwrite 重载在这里不存在）。
        /// 所以先解到临时目录，再逐个文件覆盖拷贝。
        /// </summary>
        private static void ExtractPayload(string dir)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream stream = asm.GetManifestResourceStream(PayloadResource))
            {
                if (stream == null) throw new InvalidOperationException("安装包内容缺失（payload）。");
                string tmp = Path.Combine(Path.GetTempPath(), "hs-payload-" + Guid.NewGuid().ToString("N") + ".zip");
                using (FileStream fs = File.Create(tmp)) stream.CopyTo(fs);

                string stage = Path.Combine(Path.GetTempPath(), "hs-stage-" + Guid.NewGuid().ToString("N"));
                try
                {
                    ZipFile.ExtractToDirectory(tmp, stage);
                    CopyTree(stage, dir);
                }
                finally
                {
                    try { File.Delete(tmp); } catch { }
                    try { if (Directory.Exists(stage)) Directory.Delete(stage, true); } catch { }
                }
            }
        }

        /// <summary>把 <paramref name="from"/> 下的全部文件覆盖拷贝到 <paramref name="to"/>，目录按需创建。</summary>
        private static void CopyTree(string from, string to)
        {
            Directory.CreateDirectory(to);
            foreach (string file in Directory.GetFiles(from))
            {
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            }
            foreach (string sub in Directory.GetDirectories(from))
            {
                CopyTree(sub, Path.Combine(to, Path.GetFileName(sub)));
            }
        }

        private static void WriteUninstallEntry(string dir)
        {
            string exe = Path.Combine(dir, ExeName);
            string uninstaller = Path.Combine(dir, "Uninstall.exe");
            Uninstaller.StopRunning();
            WriteUninstallerExe(uninstaller);
            using (RegistryKey k = Registry.CurrentUser.CreateSubKey(UninstallKey))
            {
                if (k == null) return;
                k.SetValue("DisplayName", "华为分享 HuaweiShare", RegistryValueKind.String);
                k.SetValue("DisplayVersion", AppVersion, RegistryValueKind.String);
                k.SetValue("DisplayIcon", exe, RegistryValueKind.String);
                k.SetValue("InstallLocation", dir, RegistryValueKind.String);
                k.SetValue("Publisher", "HuaweiShare", RegistryValueKind.String);
                k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                k.SetValue("UninstallString", "\"" + uninstaller + "\"", RegistryValueKind.String);
                k.SetValue("QuietUninstallString", "\"" + uninstaller + "\" /S", RegistryValueKind.String);
                try
                {
                    long size = 0;
                    foreach (FileInfo f in new DirectoryInfo(dir).GetFiles("*", SearchOption.AllDirectories)) size += f.Length;
                    k.SetValue("EstimatedSize", (int)(size / 1024), RegistryValueKind.DWord);
                }
                catch { }
            }
        }

        /// <summary>
        /// 卸载程序用同一份 Uninstaller 逻辑单独编成一个小 exe，装到安装目录里，
        /// 这样即使安装包被删掉、装到任意目录，也还能从「应用和功能」正常卸载。
        /// </summary>
        private static void WriteUninstallerExe(string target)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string name in asm.GetManifestResourceNames())
                {
                    if (!name.EndsWith("Uninstall.exe", StringComparison.OrdinalIgnoreCase)) continue;
                    using (Stream s = asm.GetManifestResourceStream(name))
                    using (FileStream fs = File.Create(target))
                    {
                        s.CopyTo(fs);
                    }
                    return;
                }
            }
            catch { }
        }

        private static void CreateShortcuts(string dir)
        {
            string exe = Path.Combine(dir, ExeName);
            string startMenu = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "华为分享");
            try { Directory.CreateDirectory(startMenu); } catch { }
            MakeShortcut(Path.Combine(startMenu, "华为分享.lnk"), exe, dir);
            MakeShortcut(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "华为分享.lnk"), exe, dir);
        }


        private static void MakeShortcut(string lnk, string target, string workDir)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;
            object shell = null;
            try
            {
                shell = Activator.CreateInstance(shellType);
                object link = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                Type linkType = link.GetType();
                linkType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { target });
                linkType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { workDir });
                linkType.InvokeMember("Description", BindingFlags.SetProperty, null, link, new object[] { "华为手机 ⇄ 这台电脑" });
                linkType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, link, new object[] { target + ",0" });
                linkType.InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
            }
            catch { }
            finally
            {
                if (shell != null && Marshal.IsComObject(shell)) Marshal.ReleaseComObject(shell);
            }
        }
    }

    internal sealed class InstallForm : Form
    {
        private const string AppTitle = "华为分享 HuaweiShare";
        private readonly TextBox _dirBox;
        private readonly CheckBox _launch;
        private bool _upgrading;

        public string InstallDir { get { return _dirBox.Text.Trim(); } }
        public bool LaunchAfter { get { return _launch.Checked; } }

        public InstallForm(string dir, bool upgrading, string installedVersion)
        {
            _upgrading = upgrading;
            Text = upgrading ? (AppTitle + " 更新") : (AppTitle + " 安装");
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(520, 268);
            BackColor = Color.FromArgb(246, 246, 248);
            Font = new Font("Microsoft YaHei UI", 9f);

            Label title = new Label();
            title.Text = upgrading ? "已安装版本 " + installedVersion + "，可直接更新" : "欢迎安装 " + AppTitle;
            title.Font = new Font("Microsoft YaHei UI", 13f, FontStyle.Bold);
            title.AutoSize = true;
            title.Location = new Point(22, 20);
            Controls.Add(title);

            Label sub = new Label();
            sub.Text = "华为手机 ⇄ 这台电脑 · 同一局域网直传、不经过云端\r\n装到任意目录都能用；设置与收件目录存在 %LOCALAPPDATA%\\HuaweiShare";
            sub.AutoSize = true;
            sub.ForeColor = Color.FromArgb(90, 90, 96);
            sub.Location = new Point(24, 56);
            Controls.Add(sub);

            Label dirLabel = new Label();
            dirLabel.Text = "安装位置";
            dirLabel.AutoSize = true;
            dirLabel.Location = new Point(24, 108);
            Controls.Add(dirLabel);

            _dirBox = new TextBox();
            _dirBox.Text = dir;
            _dirBox.Location = new Point(24, 128);
            _dirBox.Width = 392;
            Controls.Add(_dirBox);

            Button browse = new Button();
            browse.Text = "浏览…";
            browse.Location = new Point(422, 126);
            browse.Width = 74;
            browse.Height = 26;
            browse.Click += delegate
            {
                using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                {
                    dlg.Description = "选择安装位置";
                    if (Directory.Exists(_dirBox.Text)) dlg.SelectedPath = _dirBox.Text;
                    if (dlg.ShowDialog(this) == DialogResult.OK) _dirBox.Text = dlg.SelectedPath;
                }
            };
            Controls.Add(browse);

            _launch = new CheckBox();
            _launch.Text = "安装完成后启动";
            _launch.Checked = true;
            _launch.AutoSize = true;
            _launch.Location = new Point(24, 170);
            Controls.Add(_launch);

            Label hint = new Label();
            hint.Text = "更新会保留原有设置、绑定的设备和收件目录。";
            hint.AutoSize = true;
            hint.ForeColor = Color.FromArgb(130, 130, 138);
            hint.Location = new Point(24, 198);
            Controls.Add(hint);

            Button ok = new Button();
            ok.Text = upgrading ? "更新" : "安装";
            ok.Location = new Point(316, 222);
            ok.Width = 86;
            ok.Height = 30;
            ok.DialogResult = DialogResult.OK;
            ok.Click += delegate
            {
                if (string.IsNullOrEmpty(_dirBox.Text.Trim()))
                {
                    MessageBox.Show(this, "请填写安装位置。", AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    DialogResult = DialogResult.None;
                }
            };
            Controls.Add(ok);
            AcceptButton = ok;

            Button cancel = new Button();
            cancel.Text = "取消";
            cancel.Location = new Point(410, 222);
            cancel.Width = 86;
            cancel.Height = 30;
            cancel.DialogResult = DialogResult.Cancel;
            Controls.Add(cancel);
            CancelButton = cancel;
        }
    }
}


