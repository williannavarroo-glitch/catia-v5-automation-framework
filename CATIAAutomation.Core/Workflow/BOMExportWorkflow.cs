using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using CATIAAutomation.Core.CATIA;
using CATIAAutomation.Core.Config;
using CATIAAutomation.Core.Excel;
using CATIAAutomation.Core.Logging;
using CATIAAutomation.Core.Models;

namespace CATIAAutomation.Core.Workflow
{
    /// <summary>
    /// Orquestrador do fluxo de exportação BOM.
    /// </summary>
    public class BOMExportWorkflow
    {
        private readonly ConfigManager _configManager;
        private readonly CATIAConnector _connector;
        private readonly BOMExtractor _bomExtractor;
        private readonly ImageCaptureEngine _imageEngine;
        private readonly ExcelGenerator _excelGenerator;

        /// <summary>Progresso (0-100).</summary>
        public event Action<int> OnProgressChanged;

        /// <summary>Status atual para UI.</summary>
        public event Action<string> OnStatusChanged;

        public BOMExportWorkflow()
        {
            _configManager = ConfigManager.Instance;
            _connector = new CATIAConnector();
            _bomExtractor = new BOMExtractor();
            _imageEngine = new ImageCaptureEngine();
            _excelGenerator = new ExcelGenerator();
        }

        /// <summary>
        /// Executa o fluxo completo: conectar CATIA, extrair BOM, capturar imagens, gerar Excel.
        /// </summary>
        /// <returns>True se executado com sucesso.</returns>
        public bool Execute()
        {
            object catiaApp = null;
            object activeDoc = null;
            bool success = false;

            try
            {
                OnStatusChanged?.Invoke("Carregando configurações...");
                OnProgressChanged?.Invoke(5);
                Logger.Info("=== Iniciando BOM Export Workflow ===");

                try
                {
                    _configManager.Load();
                    Logger.Info("Configurações carregadas.");
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Falha ao carregar configurações.");
                    return false;
                }

                try
                {
                    var logSettings = _configManager.Settings.LogSettings;
                    Logger.Initialize(logSettings?.LogFolder ?? @".\Logs", logSettings?.LogLevel ?? "Information");
                }
                catch (Exception ex)
                {
                    Logger.Warning(ex, "Logger já inicializado ou falha. Continuando.");
                }

                OnStatusChanged?.Invoke("Conectando ao CATIA...");
                OnProgressChanged?.Invoke(10);
                try
                {
                    catiaApp = _connector.Connect();
                    if (catiaApp == null)
                    {
                        Logger.Error("Não foi possível conectar ao CATIA.");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Erro ao conectar ao CATIA.");
                    return false;
                }

                OnStatusChanged?.Invoke("Obtendo documento ativo...");
                OnProgressChanged?.Invoke(20);
                try
                {
                    activeDoc = _connector.GetActiveDocument();
                    if (activeDoc == null)
                    {
                        Logger.Error("Nenhum documento ativo no CATIA. Abra um produto/peça.");
                        return false;
                    }
                }
                catch (InvalidOperationException ex)
                {
                    Logger.Error(ex.Message);
                    return false;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Erro ao obter documento ativo.");
                    return false;
                }

                OnStatusChanged?.Invoke("Extraindo BOM...");
                OnProgressChanged?.Invoke(30);
                List<BOMItem> bomItems = null;
                try
                {
                    bomItems = _bomExtractor.ExtractBOMFromDocument(activeDoc);
                    if (bomItems == null || bomItems.Count == 0)
                    {
                        Logger.Warning("BOM vazia. Verifique se o documento contém produtos.");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Erro ao extrair BOM.");
                    return false;
                }

                if (bomItems == null || bomItems.Count == 0)
                {
                    Logger.Warning("Nenhum item na BOM. Excel não será gerado.");
                    success = true;
                    return true;
                }

                OnStatusChanged?.Invoke("Capturando imagens...");
                OnProgressChanged?.Invoke(50);
                try
                {
                    _imageEngine.CaptureImages(bomItems, catiaApp);
                }
                catch (Exception ex)
                {
                    Logger.Warning(ex, "Erro ao capturar imagens. Continuando sem imagens.");
                }

                OnStatusChanged?.Invoke("Gerando Excel...");
                OnProgressChanged?.Invoke(70);
                try
                {
                    string outputFolder = _configManager.Settings.ExcelSettings?.OutputFolder ?? @".\Output";
                    string pattern = _configManager.Settings.ExcelSettings?.FileNamePattern ?? "BOM_Export_{timestamp}.xlsx";
                    string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
                    string fileName = pattern.Replace("{timestamp}", timestamp);
                    string outputPath = Path.Combine(outputFolder, fileName);

                    if (!Directory.Exists(outputFolder))
                        Directory.CreateDirectory(outputFolder);

                    _excelGenerator.GenerateExcel(bomItems, outputPath);
                    Logger.Info("Workflow concluído com sucesso. Arquivo: {Path}", outputPath);
                    success = true;
                }
                catch (Exception ex)
                {
                    Logger.Error(ex, "Erro ao gerar Excel.");
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Erro inesperado no workflow.");
                return false;
            }
            finally
            {
                try
                {
                    if (activeDoc != null)
                        Marshal.ReleaseComObject(activeDoc);
                }
                catch { }

                _connector.Disconnect();
                OnProgressChanged?.Invoke(100);
                OnStatusChanged?.Invoke(success ? "Concluído." : "Erro. Verifique o log.");
                Logger.Info(success ? "=== BOM Export Workflow concluído ===" : "=== BOM Export Workflow finalizado com erro ===");
            }
        }
    }
}
