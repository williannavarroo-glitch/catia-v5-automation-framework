using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using CATIAAutomation.Core.Config;
using CATIAAutomation.Core.Logging;

namespace CATIAAutomation.Core.CATIA
{
    /// <summary>
    /// Conector para CATIA V5/V6 via COM Automation.
    /// Usa ComHelper (IDispatch) para evitar falhas do dynamic com E_FAIL.
    /// Suporta múltiplas versões e ProgIDs.
    /// </summary>
    public class CATIAConnector
    {
        private object _catiaApp;
        private bool _isConnected;
        private string _connectedProgId;

        /// <summary>
        /// Conecta à instância ativa do CATIA.
        /// </summary>
        /// <returns>Objeto Application do CATIA ou null em caso de falha.</returns>
        public object Connect()
        {
            try
            {
                Logger.Info("Conectando ao CATIA...");

                var progIds = CatiaProgIdEnumerator.GetProgIdsToTry();
                _catiaApp = null;
                _connectedProgId = null;

                foreach (string progId in progIds)
                {
                    try
                    {
                        _catiaApp = Marshal.GetActiveObject(progId);
                        if (_catiaApp != null)
                        {
                            _connectedProgId = progId;
                            Logger.Info("Conectado via ProgID: {ProgId}", progId);
                            break;
                        }
                    }
                    catch (COMException)
                    {
                        continue;
                    }
                }

                if (_catiaApp == null)
                {
                    Logger.Error("CATIA não encontrado. Certifique-se de que o CATIA está aberto e em execução.");
                    return null;
                }

                _isConnected = true;

                try
                {
                    object sysConfig = ComHelper.GetProperty(_catiaApp, "SystemConfiguration");
                    if (sysConfig != null)
                    {
                        object version = ComHelper.GetProperty(sysConfig, "Version");
                        if (version != null)
                        {
                            Logger.Info("Versão CATIA: {Version}", version);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.Debug(ex, "Não foi possível obter versão. Continuando.");
                }

                return _catiaApp;
            }
            catch (COMException ex)
            {
                Logger.Error(ex, "CATIA não está em execução. Abra o CATIA com um documento.");
                _isConnected = false;
                return null;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Erro ao conectar ao CATIA.");
                _isConnected = false;
                return null;
            }
        }

        /// <summary>
        /// Desconecta e libera recursos COM.
        /// </summary>
        public void Disconnect()
        {
            try
            {
                if (_catiaApp != null)
                {
                    Marshal.ReleaseComObject(_catiaApp);
                    _catiaApp = null;
                    Logger.Info("Desconectado do CATIA.");
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "Erro ao liberar objeto COM.");
            }
            finally
            {
                _isConnected = false;
                _connectedProgId = null;
            }
        }

        /// <summary>
        /// Indica se há conexão ativa.
        /// </summary>
        public bool IsConnected()
        {
            return _isConnected && _catiaApp != null;
        }

        /// <summary>
        /// Obtém o documento ativo no CATIA.
        /// </summary>
        public object GetActiveDocument()
        {
            if (!IsConnected())
            {
                Logger.Warning("Tentativa de obter documento sem conexão.");
                return null;
            }

            try
            {
                object doc = ComHelper.GetProperty(_catiaApp, "ActiveDocument");
                if (doc == null) doc = ComHelper.InvokeMethod(_catiaApp, "get_ActiveDocument");
                if (doc == null) doc = TryGetViaReflection(_catiaApp, "ActiveDocument");

                if (doc == null)
                {
                    object documents = ComHelper.GetProperty(_catiaApp, "Documents");
                    if (documents == null) documents = ComHelper.InvokeMethod(_catiaApp, "get_Documents");
                    if (documents == null) documents = TryGetViaReflection(_catiaApp, "Documents");
                    if (documents != null)
                    {
                        int count = ComHelper.GetCount(documents);
                        Logger.Info("ActiveDocument null. Documentos abertos: {Count}.", count);
                        if (count > 0)
                        {
                            doc = ComHelper.GetItem(documents, 1);
                            if (doc != null)
                            {
                                Logger.Info("Usando primeiro documento da lista.");
                                string name = ComHelper.GetProperty(doc, "Name")?.ToString() ?? ComHelper.GetPropertyWithReflectionFallback(doc, "Name")?.ToString() ?? "";
                                Logger.Info("Documento obtido: {Name}", string.IsNullOrEmpty(name) ? "(sem nome)" : name);
                                return doc;
                            }
                        }
                    }
                    throw new InvalidOperationException("Nenhum arquivo .CATProduct ou .CATPart aberto no CATIA.");
                }

                string docName = ComHelper.GetProperty(doc, "Name")?.ToString() ?? ComHelper.GetPropertyWithReflectionFallback(doc, "Name")?.ToString() ?? "";
                Logger.Info("Documento obtido: {Name}", string.IsNullOrEmpty(docName) ? "(sem nome)" : docName);
                return doc;
            }
            catch (InvalidOperationException)
            {
                throw;
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Erro ao obter documento ativo.");
                return null;
            }
        }

        /// <summary>
        /// Retorna o objeto Application (para uso com ComHelper).
        /// </summary>
        public object GetApplication()
        {
            return _catiaApp;
        }

        /// <summary>
        /// Verifica se o documento é um CATProduct (possui Product). Tenta propriedade e método get_Product().
        /// </summary>
        public static bool IsProductDocument(object doc)
        {
            if (doc == null) return false;
            if (ComHelper.GetProperty(doc, "Product") != null) return true;
            if (ComHelper.InvokeMethod(doc, "get_Product") != null) return true;
            return false;
        }

        /// <summary>
        /// Verifica se o documento é um CATPart (possui Part). Tenta propriedade e método get_Part().
        /// </summary>
        public static bool IsPartDocument(object doc)
        {
            if (doc == null) return false;
            if (ComHelper.GetProperty(doc, "Part") != null) return true;
            if (ComHelper.InvokeMethod(doc, "get_Part") != null) return true;
            return false;
        }

        /// <summary>
        /// Obtém o Product do documento. Tenta propriedade, get_Product() e GetProduct(); fallback Reflection.
        /// </summary>
        public static object GetProductFromDocument(object doc)
        {
            if (doc == null) return null;
            object p = ComHelper.GetProperty(doc, "Product");
            if (p != null) return p;
            p = ComHelper.InvokeMethod(doc, "get_Product");
            if (p != null) return p;
            p = ComHelper.InvokeMethod(doc, "GetProduct");
            if (p != null) return p;
            return TryGetViaReflection(doc, "Product");
        }

        /// <summary>
        /// Obtém o Part do documento. Tenta propriedade, get_Part() e GetPart(); fallback Reflection.
        /// </summary>
        public static object GetPartFromDocument(object doc)
        {
            if (doc == null) return null;
            object p = ComHelper.GetProperty(doc, "Part");
            if (p != null) return p;
            p = ComHelper.InvokeMethod(doc, "get_Part");
            if (p != null) return p;
            p = ComHelper.InvokeMethod(doc, "GetPart");
            if (p != null) return p;
            return TryGetViaReflection(doc, "Part");
        }

        private static object TryGetViaReflection(object comObj, string propertyName)
        {
            if (comObj == null || string.IsNullOrEmpty(propertyName)) return null;
            try
            {
                return comObj.GetType().InvokeMember(propertyName,
                    BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance,
                    null, comObj, null);
            }
            catch
            {
                return null;
            }
        }
    }
}
