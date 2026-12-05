using System;
using System.IO;
using Microsoft.Win32;

namespace HuaweiShare.Services;

public static class TrayIconPaths
{
	private const string PersonalizeKey = "Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize";

	public static bool IsDarkTheme
	{
		get
		{
			try
			{
				using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize");
				if (registryKey?.GetValue("AppsUseLightTheme") is int num)
				{
					return num == 0;
				}
			}
			catch
			{
			}
			return false;
		}
	}

	public static string? ForCurrentTheme()
	{
		string path = Path.Combine(AppContext.BaseDirectory, "Assets");
		string path2 = (IsDarkTheme ? "Menu-Dark.ico" : "Menu-Light.ico");
		string text = Path.Combine(path, path2);
		if (File.Exists(text))
		{
			return text;
		}
		string text2 = Path.Combine(path, IsDarkTheme ? "Menu-Light.ico" : "Menu-Dark.ico");
		if (File.Exists(text2))
		{
			return text2;
		}
		string text3 = Path.Combine(path, "HuaweiShare.ico");
		if (!File.Exists(text3))
		{
			return null;
		}
		return text3;
	}
}
