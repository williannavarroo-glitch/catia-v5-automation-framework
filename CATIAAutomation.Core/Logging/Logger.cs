using System;
using System.IO;
using Serilog;
using Serilog.Events;

namespace CATIAAutomation.Core.Logging
{
    /// <summary>
    /// Wrapper Serilog para logging da aplicação.
    /// </summary>
    public static class Logger
    {
        private static ILogger _logger;
        private static readonly object _lock = new object();

        /// <summary>
        /// Evento disparado para cada mensagem de log (UI em tempo real).
        /// </summary>
        public static event Action<string> OnLogMessage;

        /// <summary>
        /// Inicializa o logger com File e Console sinks.
        /// </summary>
        /// <param name="logFolder">Pasta de logs. Padrão: ./Logs</param>
        /// <param name="logLevel">Nível mínimo. Padrão: Information</param>
        public static void Initialize(string logFolder = @".\Logs", string logLevel = "Information")
        {
            lock (_lock)
            {
                try
                {
                    if (!Directory.Exists(logFolder))
                    {
                        Directory.CreateDirectory(logFolder);
                    }

                    LogEventLevel level = ParseLogLevel(logLevel);
                    // Serilog.Sinks.File com RollingInterval.Day anexa a data ao path (ex: catia-automation20260216.log)
                    string logPath = Path.Combine(logFolder, "catia-automation.log");

                    _logger = new LoggerConfiguration()
                        .MinimumLevel.Is(level)
                        .WriteTo.Console()
                        .WriteTo.File(logPath, rollingInterval: RollingInterval.Day)
                        .CreateLogger();

                    _logger.Information("Logger inicializado. Pasta: {LogFolder}", logFolder);
                }
                catch (Exception ex)
                {
                    _logger = new LoggerConfiguration()
                        .WriteTo.Console()
                        .CreateLogger();
                    _logger.Warning(ex, "Falha ao configurar File sink. Usando apenas Console.");
                }
            }
        }

        private static LogEventLevel ParseLogLevel(string level)
        {
            if (string.IsNullOrEmpty(level)) return LogEventLevel.Information;

            return level.ToUpperInvariant() switch
            {
                "VERBOSE" or "TRACE" => LogEventLevel.Verbose,
                "DEBUG" => LogEventLevel.Debug,
                "INFORMATION" or "INFO" => LogEventLevel.Information,
                "WARNING" or "WARN" => LogEventLevel.Warning,
                "ERROR" => LogEventLevel.Error,
                "FATAL" => LogEventLevel.Fatal,
                _ => LogEventLevel.Information
            };
        }

        /// <summary>
        /// Obtém a instância do logger. Inicializa com valores padrão se necessário.
        /// </summary>
        public static ILogger Instance
        {
            get
            {
                if (_logger == null)
                {
                    lock (_lock)
                    {
                        if (_logger == null)
                        {
                            Initialize();
                        }
                    }
                }
                return _logger;
            }
        }

        private static void RaiseOnLogMessage(string level, string text)
        {
            try
            {
                OnLogMessage?.Invoke($"[{DateTime.Now:HH:mm:ss}] {level}: {text}");
            }
            catch { }
        }

        public static void Info(string message, params object[] args)
        {
            Instance.Information(message, args);
            try { RaiseOnLogMessage("INFO", args != null && args.Length > 0 ? string.Format(message, args) : message); } catch { }
        }

        public static void Warning(string message, params object[] args)
        {
            Instance.Warning(message, args);
            try { RaiseOnLogMessage("WRN", args != null && args.Length > 0 ? string.Format(message, args) : message); } catch { }
        }

        public static void Warning(Exception ex, string message, params object[] args)
        {
            Instance.Warning(ex, message, args);
            try { RaiseOnLogMessage("WRN", (args != null && args.Length > 0 ? string.Format(message, args) : message) + " " + ex?.Message); } catch { }
        }

        public static void Error(string message, params object[] args)
        {
            Instance.Error(message, args);
            try { RaiseOnLogMessage("ERR", args != null && args.Length > 0 ? string.Format(message, args) : message); } catch { }
        }

        public static void Error(Exception ex, string message, params object[] args)
        {
            Instance.Error(ex, message, args);
            try { RaiseOnLogMessage("ERR", (args != null && args.Length > 0 ? string.Format(message, args) : message) + " " + ex?.Message); } catch { }
        }

        public static void Debug(string message, params object[] args)
        {
            Instance.Debug(message, args);
            try { RaiseOnLogMessage("DBG", args != null && args.Length > 0 ? string.Format(message, args) : message); } catch { }
        }

        public static void Debug(Exception ex, string message, params object[] args)
        {
            Instance.Debug(ex, message, args);
            try { RaiseOnLogMessage("DBG", (args != null && args.Length > 0 ? string.Format(message, args) : message) + " " + ex?.Message); } catch { }
        }
    }
}
