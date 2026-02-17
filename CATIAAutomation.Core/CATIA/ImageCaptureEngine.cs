using System;
using System.Collections.Generic;
using System.IO;
using CATIAAutomation.Core.Config;
using CATIAAutomation.Core.Logging;
using CATIAAutomation.Core.Models;

namespace CATIAAutomation.Core.CATIA
{
    /// <summary>
    /// Captura imagens isométricas dos itens da BOM no CATIA.
    /// Usa ComHelper para compatibilidade com todas as versões.
    /// </summary>
    public class ImageCaptureEngine
    {
        private readonly ConfigManager _configManager;

        public ImageCaptureEngine()
        {
            _configManager = ConfigManager.Instance;
        }

        /// <summary>
        /// Captura imagens isométricas para cada item da BOM.
        /// </summary>
        /// <param name="items">Lista de BOMItem.</param>
        /// <param name="catiaApp">Aplicação CATIA (object).</param>
        public void CaptureImages(List<BOMItem> items, object catiaApp)
        {
            if (items == null || items.Count == 0)
            {
                Logger.Info("Nenhum item para capturar imagens.");
                return;
            }

            if (catiaApp == null)
            {
                Logger.Error("Aplicação CATIA é null. Imagens não capturadas.");
                return;
            }

            string tempFolder = _configManager.Settings?.ImageSettings?.TempFolder ?? @".\Output\Temp";
            string fullPath = Path.GetFullPath(tempFolder);

            try
            {
                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                    Logger.Info("Pasta criada: {Path}", fullPath);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Falha ao criar pasta de imagens: {Path}", fullPath);
                return;
            }

            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            int captured = 0;
            int index = 0;

            foreach (var item in items)
            {
                try
                {
                    string partNumber = string.IsNullOrEmpty(item.PartNumber) ? item.Name?.Replace(" ", "_") ?? "Item" : item.PartNumber;
                    string safeName = SanitizeFileName(partNumber);
                    string fileName = $"{safeName}_{timestamp}_{index}.png";
                    string imagePath = Path.Combine(fullPath, fileName);

                    bool success = CaptureSingleImage(catiaApp, item, imagePath);
                    if (success)
                    {
                        item.ImagePath = imagePath;
                        captured++;
                        Logger.Debug("Imagem capturada: {Path}", imagePath);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Warning(ex, "Erro ao capturar imagem do item {Name}. Continuando.", item.Name);
                }
                index++;
            }

            Logger.Info("Captura concluída: {Captured}/{Total} imagens.", captured, items.Count);
        }

        private bool CaptureSingleImage(object catiaApp, BOMItem item, string imagePath)
        {
            try
            {
                object window = ComHelper.GetPropertyWithReflectionFallback(catiaApp, "ActiveWindow");
                if (window == null)
                {
                    Logger.Warning("ActiveWindow não disponível para item {Name}.", item.Name);
                    return false;
                }

                object viewer = ComHelper.GetPropertyWithReflectionFallback(window, "ActiveViewer");
                if (viewer == null)
                {
                    Logger.Warning("ActiveViewer não disponível para item {Name}.", item.Name);
                    return false;
                }

                try
                {
                    object view = ComHelper.GetPropertyWithReflectionFallback(viewer, "View");
                    if (view != null)
                    {
                        ComHelper.SetProperty(view, "Orientation", 9);
                        ComHelper.InvokeMethod(view, "Reframe");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Debug(ex, "Não foi possível configurar vista isométrica. Tentando captura mesmo assim.");
                }

                ComHelper.InvokeMethod(window, "CaptureToFile", new object[] { 0, imagePath });

                return File.Exists(imagePath);
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "Falha na captura para {Name}.", item.Name);
                return false;
            }
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "Item";
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in invalid)
                name = name.Replace(c, '_');
            return name.Length > 50 ? name.Substring(0, 50) : name;
        }
    }
}
