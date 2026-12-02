using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Win32;

namespace SilkySouls3.Utilities
{
    public static class GameLauncher
    {
        
        public static void LaunchDarkSouls3()
        {
            try
            {
                string exePath = GetDarkSouls3ExePath();
                if (exePath == null)
                {
                    return;
                }

                var psi = new ProcessStartInfo("cmd.exe")
                {
                    Arguments = $"/c set SteamAppId=374320 && start \"\" \"{exePath}\"",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    WorkingDirectory = Path.GetDirectoryName(exePath)
                };
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"启动《黑暗之魂3》失败：{ex.Message}",
                    "启动错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        
        private static string GetDarkSouls3ExePath()
        {
            try
            {
                string appDataPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "SilkySouls3");
                string configFile = Path.Combine(appDataPath, "config.txt");

                if (File.Exists(configFile))
                {
                    string savedPath = File.ReadAllText(configFile);
                    if (File.Exists(savedPath))
                        return savedPath;
                }

                string steamPath =
                    Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath",
                        null) as string;
                if (string.IsNullOrEmpty(steamPath))
                    throw new FileNotFoundException("无法在注册表中找到 Steam 安装路径。");

                string configPath = Path.Combine(steamPath, @"steamapps\libraryfolders.vdf");
                if (!File.Exists(configPath))
                    throw new FileNotFoundException($"在以下位置找不到 Steam 库配置文件：{configPath}");

                var paths = new List<string> { steamPath };
                var regex = new Regex(@"""path""\s*""(.+?)""");

                foreach (var line in File.ReadLines(configPath))
                {
                    var match = regex.Match(line);
                    if (match.Success) paths.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
                }

                foreach (var path in paths)
                {
                    string fullPath = Path.Combine(path, @"steamapps\common\DARK SOULS III\Game\DarkSoulsIII.exe");
                    if (File.Exists(fullPath)) return fullPath;
                }

                var result = MessageBox.Show(
                    "无法自动找到《黑暗之魂3》的游戏程序。\n\n" +
                    "请手动选择 DarkSoulsIII.exe。\n\n" +
                    "注意：只有选择正确的游戏程序，部分功能才能正常使用。",
                    "未找到游戏程序",
                    MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.OK)
                {
                    var openFileDialog = new OpenFileDialog
                    {
                        Title = "选择《黑暗之魂3》游戏程序",
                        Filter = "可执行文件 (*.exe)|*.exe",
                        InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                    };

                    if (openFileDialog.ShowDialog() != true) return null;
                    string selectedPath = openFileDialog.FileName;
                    if (Path.GetFileName(selectedPath).Equals("DarkSoulsIII.exe", StringComparison.OrdinalIgnoreCase))
                    {
                        Directory.CreateDirectory(appDataPath);
                        File.WriteAllText(configFile, selectedPath);
                        return selectedPath;
                    }

                    MessageBox.Show("请选择 DarkSoulsIII.exe。", "文件无效", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return null;
                }
                return null;
                
            }
            catch (Exception ex)
            {
                MessageBox.Show($"查找《黑暗之魂3》时出错：{ex.Message}", "未找到游戏", MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                return null;
            }
        }
    }
}
