using System;
using System.Windows;
using System.Windows.Threading;
using CATIAAutomation.Core.Config;
using CATIAAutomation.Core.Logging;
using CATIAAutomation.Core.Workflow;

namespace CATIAAutomation.UI
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            try
            {
                CATIAAutomation.Core.Config.ConfigManager.Instance.Load();
                var logSettings = ConfigManager.Instance.Settings?.LogSettings;
                Logger.Initialize(logSettings?.LogFolder ?? @".\Logs", logSettings?.LogLevel ?? "Information");
            }
            catch { }
        }

        private void BtnConfig_Click(object sender, RoutedEventArgs e)
        {
            var s = ConfigManager.Instance.Settings;
            if (s == null) { LogTextBox.AppendText("[INFO] Carregue as configurações primeiro.\n"); return; }
            LogTextBox.AppendText($"[Config] Log: {s.LogSettings?.LogFolder}; Excel: {s.ExcelSettings?.OutputFolder}\n");
            LogTextBox.ScrollToEnd();
        }

        private async void BtnExportBOM_Click(object sender, RoutedEventArgs e)
        {
            BtnExportBOM.IsEnabled = false;
            ProgressBar.Value = 0;
            LabelStatus.Text = "Status: Iniciando...";
            LogTextBox.Clear();

            var workflow = new BOMExportWorkflow();
            Action<string> logHandler = (log) =>
            {
                Dispatcher.Invoke(() =>
                {
                    LogTextBox.AppendText(log + "\n");
                    LogTextBox.ScrollToEnd();
                }, DispatcherPriority.Send);
            };

            workflow.OnProgressChanged += (progress) =>
            {
                Dispatcher.Invoke(() => ProgressBar.Value = progress, DispatcherPriority.Send);
            };

            workflow.OnStatusChanged += (status) =>
            {
                Dispatcher.Invoke(() => LabelStatus.Text = "Status: " + status, DispatcherPriority.Send);
            };

            Logger.OnLogMessage += logHandler;

            bool success = false;
            try
            {
                success = await System.Threading.Tasks.Task.Run(() => workflow.Execute()).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Dispatcher.Invoke(() =>
                {
                    LogTextBox.AppendText($"[ERR] {ex.Message}\n");
                    LogTextBox.ScrollToEnd();
                });
            }
            finally
            {
                Logger.OnLogMessage -= logHandler;
                Dispatcher.Invoke(() =>
                {
                    BtnExportBOM.IsEnabled = true;
                    ProgressBar.Value = 100;
                    LabelStatus.Text = success ? "Status: Concluído." : "Status: Erro. Verifique o log.";
                });
            }
        }
    }
}
