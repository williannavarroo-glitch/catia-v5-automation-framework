using Newtonsoft.Json;

namespace CATIAAutomation.Core.Config
{
    /// <summary>
    /// Configurações gerais da aplicação (deserialização de settings.json).
    /// </summary>
    public class AppSettings
    {
        [JsonProperty("ImageSettings")]
        public ImageSettings ImageSettings { get; set; }

        [JsonProperty("ExcelSettings")]
        public ExcelSettings ExcelSettings { get; set; }

        [JsonProperty("CATIASettings")]
        public CATIASettings CATIASettings { get; set; }

        [JsonProperty("LogSettings")]
        public LogSettings LogSettings { get; set; }
    }

    /// <summary>
    /// Configurações para captura de imagens isométricas.
    /// </summary>
    public class ImageSettings
    {
        [JsonProperty("Width")]
        public int Width { get; set; }

        [JsonProperty("Height")]
        public int Height { get; set; }

        [JsonProperty("Format")]
        public string Format { get; set; }

        [JsonProperty("TempFolder")]
        public string TempFolder { get; set; }
    }

    /// <summary>
    /// Configurações para exportação Excel.
    /// </summary>
    public class ExcelSettings
    {
        [JsonProperty("OutputFolder")]
        public string OutputFolder { get; set; }

        [JsonProperty("FileNamePattern")]
        public string FileNamePattern { get; set; }

        [JsonProperty("ImageColumnWidth")]
        public int ImageColumnWidth { get; set; }
    }

    /// <summary>
    /// Configurações de conexão com CATIA V5.
    /// </summary>
    public class CATIASettings
    {
        [JsonProperty("MinimumVersion")]
        public string MinimumVersion { get; set; }

        [JsonProperty("TimeoutSeconds")]
        public int TimeoutSeconds { get; set; }
    }

    /// <summary>
    /// Configurações de logging.
    /// </summary>
    public class LogSettings
    {
        [JsonProperty("LogLevel")]
        public string LogLevel { get; set; }

        [JsonProperty("LogFolder")]
        public string LogFolder { get; set; }
    }
}
