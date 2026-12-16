using System;
using System.IO;
using System.Windows;

namespace JoanHunter.App
{
    // Show / hide sections and remember the choice.
    public partial class MainWindow
    {
        private static readonly string ViewSettingsPath =
            System.IO.Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.ApplicationData),
                "JoanHunter",
                "view.txt");

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!File.Exists(ViewSettingsPath))
                    return;

                // Format: monster,hunter,graph  (1 = show, 0 = hide)
                string[] values =
                    File.ReadAllText(ViewSettingsPath).Trim().Split(',');

                if (values.Length != 3)
                    return;

                ShowMonsterCheck.IsChecked = values[0] == "1";
                ShowHunterCheck.IsChecked = values[1] == "1";
                ShowGraphCheck.IsChecked = values[2] == "1";
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }
        }


        private void ViewOption_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Directory.CreateDirectory(
                    System.IO.Path.GetDirectoryName(ViewSettingsPath)!);

                File.WriteAllText(
                    ViewSettingsPath,
                    string.Join(",",
                        ShowMonsterCheck.IsChecked == true ? "1" : "0",
                        ShowHunterCheck.IsChecked == true ? "1" : "0",
                        ShowGraphCheck.IsChecked == true ? "1" : "0"));
            }
            catch (Exception ex) when (
                ex is IOException || ex is UnauthorizedAccessException)
            {
                System.Diagnostics.Debug.WriteLine(ex.Message);
            }

            UpdateCenterVersionVisibility();
        }

    }
}
