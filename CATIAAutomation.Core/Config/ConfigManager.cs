using System;
using System.IO;
using Newtonsoft.Json;

namespace CATIAAutomation.Core.Config
{
    /// <summary>
    /// Singleton para carregar e gerenciar configurações do settings.json.
    /// </summary>
    public class ConfigManager
    {
        private static ConfigManager _instance;
        private static readonly object _lock = new object();

        private AppSettings _settings;
        private string _configPath;

        private ConfigManager()
        {
        }

        /// <summary>
        /// Instância singleton do ConfigManager.
        /// </summary>
        public static ConfigManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_lock)
                    {
                        if (_instance == null)
                        {
                            _instance = new ConfigManager();
                        }
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Configurações carregadas.
        /// </summary>
        public AppSettings Settings => _settings;

        /// <summary>
        /// Carrega o arquivo settings.json. Tenta múltiplos caminhos.
        /// </summary>
        /// <param name="configPath">Caminho opcional. Se null, tenta Config/settings.json e caminhos relativos.</param>
        /// <returns>True se carregado com sucesso.</returns>
        public bool Load(string configPath = null)
        {
            try
            {
                string pathToTry = configPath;

                if (string.IsNullOrEmpty(pathToTry))
                {
                    string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                    string[] pathsToTry = new[]
                    {
                        Path.Combine(baseDir, "Config", "settings.json"),
                        Path.Combine(baseDir, "..", "Config", "settings.json"),
                        Path.Combine(baseDir, "..", "..", "Config", "settings.json"),
                        Path.Combine(Directory.GetCurrentDirectory(), "Config", "settings.json")
                    };

                    foreach (string path in pathsToTry)
                    {
                        string fullPath = Path.GetFullPath(path);
                        if (File.Exists(fullPath))
                        {
                            pathToTry = fullPath;
                            break;
                        }
                    }
                }

                if (string.IsNullOrEmpty(pathToTry) || !File.Exists(pathToTry))
                {
                    throw new FileNotFoundException("Arquivo settings.json não encontrado.", pathToTry ?? "Config/settings.json");
                }

                _configPath = pathToTry;
                string json = File.ReadAllText(_configPath);
                _settings = JsonConvert.DeserializeObject<AppSettings>(json);

                if (_settings == null)
                {
                    throw new InvalidOperationException("Falha na deserialização do settings.json.");
                }

                ValidateSettings();
                return true;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Erro ao carregar configurações: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// Validação básica das configurações carregadas.
        /// </summary>
        private void ValidateSettings()
        {
            if (_settings.ImageSettings == null)
                _settings.ImageSettings = new ImageSettings { Width = 800, Height = 600, Format = "PNG", TempFolder = @".\Output\Temp" };

            if (_settings.ExcelSettings == null)
                _settings.ExcelSettings = new ExcelSettings { OutputFolder = @".\Output", FileNamePattern = "BOM_Export_{timestamp}.xlsx", ImageColumnWidth = 30 };

            if (_settings.CATIASettings == null)
                _settings.CATIASettings = new CATIASettings { MinimumVersion = "V5R19", TimeoutSeconds = 30 };

            if (_settings.LogSettings == null)
                _settings.LogSettings = new LogSettings { LogLevel = "Information", LogFolder = @".\Logs" };
        }

        /// <summary>
        /// Recarrega as configurações do disco.
        /// </summary>
        public void Reload()
        {
            Load(_configPath);
        }
    }
}
