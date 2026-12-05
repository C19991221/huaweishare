using System;
using System.Windows.Forms;

namespace HuaweiShareSetup
{
    internal static class UninstallEntry
    {
        [STAThread]
        private static int Main(string[] args)
        {
            bool silent = false;
            string dir = null;
            foreach (string a in args)
            {
                string s = a.Trim();
                if (s.Equals("/S", StringComparison.OrdinalIgnoreCase) || s.Equals("--silent", StringComparison.OrdinalIgnoreCase)) silent = true;
                else if (s.StartsWith("/D=", StringComparison.OrdinalIgnoreCase)) dir = s.Substring(3).Trim('"');
                else if (s.StartsWith("--dir=", StringComparison.OrdinalIgnoreCase)) dir = s.Substring(6).Trim('"');
            }
            try
            {
                return Uninstaller.Run(silent, dir);
            }
            catch (Exception ex)
            {
                if (!silent) MessageBox.Show("卸载失败：\r\n" + ex.Message, Uninstaller.AppTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
