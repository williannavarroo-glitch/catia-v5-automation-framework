using System;
using System.IO;
using System.Reflection;
using CATIAAutomation.Core.CATIA;
using CATIAAutomation.Core.Config;
using CATIAAutomation.Core.Logging;
using CATIAAutomation.Core.Workflow;

namespace CATIAAutomation.CLI
{
    /// <summary>
    /// Interface de linha de comando para CATIA BOM Automation.
    /// </summary>
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool runOnce = args != null && (Array.IndexOf(args, "--run-once") >= 0 || Array.IndexOf(args, "-run") >= 0);
            bool diagnose = args != null && (Array.IndexOf(args, "--diagnose") >= 0 || Array.IndexOf(args, "-d") >= 0);

            if (diagnose)
            {
                RunDiagnostic();
                return;
            }

            if (runOnce)
            {
                try { InitializeLogger(); } catch (Exception ex) { Console.WriteLine($"Aviso: {ex.Message}"); }
                ExecuteBOMExport();
                return;
            }

            ShowLogo();

            try
            {
                InitializeLogger();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Aviso: Falha ao inicializar logger: {ex.Message}");
            }

            bool running = true;
            while (running)
            {
                ShowMenu();
                string input = Console.ReadLine()?.Trim() ?? "";

                switch (input)
                {
                    case "1":
                        ExecuteBOMExport();
                        break;
                    case "2":
                        ShowSettings();
                        break;
                    case "3":
                        running = false;
                        Console.WriteLine("Encerrando. Até logo!");
                        break;
                    default:
                        Console.WriteLine("Opção inválida. Digite 1, 2 ou 3.");
                        break;
                }

                if (running)
                {
                    Console.WriteLine("\nPressione Enter para continuar...");
                    Console.ReadLine();
                }
            }
        }

        private static void ShowLogo()
        {
            Console.WriteLine(@"
  _____ _______ _____ ___ _____    ___  ___ _____ ___ ___ _____ 
 /  __ \_   _|_   _/ _ \_   _|   |_  ||_  |  ___|_ _/ _ \_   _|
| /  \/ | |   | |/ /_\ \| |       | |  | | | |_   | | | | || |  
| |     | |   | ||  _  || |       | |  | | |  _|  | | | | || |  
| \__/\ | |   | || | | || |       | |__| |_| |   | | |_| || |_ 
 \____/ \_/   \_/\_| |_/\_/       \____\___/\_|  |___\___/ \___/ 
                                                                
         CATIA V5 BOM Export - Framework de Automação
");
        }

        private static void InitializeLogger()
        {
            try
            {
                if (ConfigManager.Instance.Load())
                {
                    var logSettings = ConfigManager.Instance.Settings?.LogSettings;
                    Logger.Initialize(logSettings?.LogFolder ?? @".\Logs", logSettings?.LogLevel ?? "Information");
                }
                else
                {
                    Logger.Initialize(@".\Logs", "Information");
                }
            }
            catch
            {
                Logger.Initialize(@".\Logs", "Information");
            }
        }

        private static void ShowMenu()
        {
            try { Console.Clear(); } catch (IOException) { /* sem console válido (ex: pipe) */ }
            ShowLogo();
            Console.WriteLine("  [1] Exportar BOM");
            Console.WriteLine("  [2] Configurações");
            Console.WriteLine("  [3] Sair");
            Console.Write("\n  Escolha uma opção: ");
        }

        private static void ExecuteBOMExport()
        {
            Console.WriteLine("\n  Executando exportação BOM...");
            Console.WriteLine("  Certifique-se de que o CATIA está aberto com um documento de produto.\n");

            try
            {
                var workflow = new BOMExportWorkflow();
                bool success = workflow.Execute();

                if (success)
                {
                    Console.WriteLine("  [OK] Exportação concluída com sucesso!");
                }
                else
                {
                    Console.WriteLine("  [ERRO] Exportação falhou. Verifique os logs.");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  [ERRO] {ex.Message}");
                Logger.Error(ex, "Erro na execução do BOM Export.");
            }
        }

        /// <summary>
        /// Modo diagnóstico: conecta ao CATIA e imprime o que consegue ver (documentos, Product/Part, subprodutos).
        /// Use com CATIA aberto e um .CATProduct carregado.
        /// </summary>
        private static void RunDiagnostic()
        {
            Console.WriteLine("=== Diagnóstico CATIA COM ===\n");
            var connector = new CATIAConnector();
            try
            {
                object app = connector.Connect();
                if (app == null)
                {
                    Console.WriteLine("Falha: não foi possível conectar ao CATIA. Está o CATIA aberto?");
                    return;
                }
                Console.WriteLine("  [OK] Conectado ao CATIA.\n");

                object documents = ComHelper.GetProperty(app, "Documents");
                if (documents == null) documents = ComHelper.InvokeMethod(app, "get_Documents");
                if (documents == null)
                {
                    try
                    {
                        documents = app.GetType().InvokeMember("Documents", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, app, null);
                        if (documents != null) Console.WriteLine("  Documents obtido via Reflection (GetProperty).");
                    }
                    catch (Exception ex) { Console.WriteLine("  Reflection Documents: " + ex.Message); }
                }
                if (documents != null)
                {
                    int docCount = ComHelper.GetCount(documents);
                    Console.WriteLine("  Documents.Count = " + docCount);
                }
                else
                    Console.WriteLine("  Documents = null (Property, get_Documents e Reflection falharam).");

                object doc = ComHelper.GetProperty(app, "ActiveDocument");
                if (doc == null) doc = ComHelper.InvokeMethod(app, "get_ActiveDocument");
                if (doc == null)
                {
                    try
                    {
                        doc = app.GetType().InvokeMember("ActiveDocument", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, app, null);
                        if (doc != null) Console.WriteLine("  ActiveDocument obtido via Reflection.");
                    }
                    catch (Exception ex) { Console.WriteLine("  Reflection ActiveDocument: " + ex.Message); }
                }
                if (doc == null && documents != null && ComHelper.GetCount(documents) > 0)
                {
                    doc = ComHelper.GetItem(documents, 1);
                    Console.WriteLine("  ActiveDocument era null; usando primeiro documento da lista.");
                }

                if (doc == null)
                {
                    Console.WriteLine("  Nenhum documento aberto.");
                    return;
                }

                string docName = ComHelper.GetProperty(doc, "Name")?.ToString() ?? "(null)";
                string fullName = ComHelper.GetProperty(doc, "FullName")?.ToString() ?? "(null)";
                if (docName == "(null)" && doc != null)
                {
                    try { docName = doc.GetType().InvokeMember("Name", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, doc, null)?.ToString() ?? "(null)"; } catch { }
                    try { fullName = doc.GetType().InvokeMember("FullName", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, doc, null)?.ToString() ?? "(null)"; } catch { }
                }
                Console.WriteLine("  Documento: Name = " + docName);
                Console.WriteLine("  Documento: FullName = " + fullName);

                // Tentar Product
                object product = ComHelper.GetProperty(doc, "Product");
                string productSource = product != null ? "Property 'Product'" : null;
                if (product == null) { product = ComHelper.InvokeMethod(doc, "get_Product"); productSource = product != null ? "get_Product()" : productSource; }
                if (product == null) { product = ComHelper.InvokeMethod(doc, "GetProduct"); productSource = product != null ? "GetProduct()" : productSource; }
                if (product == null && doc != null)
                {
                    try { product = doc.GetType().InvokeMember("Product", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, doc, null); productSource = product != null ? "Reflection Product" : productSource; } catch { }
                }
                if (product != null)
                {
                    Console.WriteLine("  [OK] Product obtido via: " + productSource);
                    object products = ComHelper.GetProperty(product, "Products");
                    if (products == null) try { products = product.GetType().InvokeMember("Products", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, product, null); } catch { }
                    if (products != null)
                    {
                        int count = ComHelper.GetCount(products);
                        Console.WriteLine("  Product.Products.Count = " + count);
                        if (count > 0)
                        {
                            object child = ComHelper.GetItem(products, 1);
                            if (child == null) try { child = products.GetType().InvokeMember("Item", BindingFlags.InvokeMethod | BindingFlags.Public | BindingFlags.Instance, null, products, new object[] { 1 }); } catch { }
                            string childName = child != null ? (ComHelper.GetProperty(child, "Name")?.ToString() ?? ComHelper.InvokeMethod(child, "get_Name")?.ToString()) : "(null)";
                            Console.WriteLine("  Primeiro filho: Name = " + (childName ?? "(null)"));
                        }
                    }
                    else
                        Console.WriteLine("  Product.Products = null (Property e Reflection falharam).");
                }
                else
                    Console.WriteLine("  Product: não obtido (Property, get_Product, GetProduct falharam).");

                // Tentar Part
                object part = ComHelper.GetProperty(doc, "Part");
                string partSource = part != null ? "Property 'Part'" : null;
                if (part == null) { part = ComHelper.InvokeMethod(doc, "get_Part"); partSource = part != null ? "get_Part()" : partSource; }
                if (part == null) { part = ComHelper.InvokeMethod(doc, "GetPart"); partSource = part != null ? "GetPart()" : partSource; }
                if (part == null && doc != null)
                {
                    try { part = doc.GetType().InvokeMember("Part", BindingFlags.GetProperty | BindingFlags.Public | BindingFlags.Instance, null, doc, null); partSource = part != null ? "Reflection Part" : partSource; } catch { }
                }
                if (part != null)
                    Console.WriteLine("  [OK] Part obtido via: " + partSource);
                else
                    Console.WriteLine("  Part: não obtido (Property, get_Part, GetPart falharam).");

                Console.WriteLine("\n=== Fim do diagnóstico ===");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Erro: " + ex.Message);
                Console.WriteLine(ex.StackTrace);
            }
            finally
            {
                connector.Disconnect();
            }
        }

        private static void ShowSettings()
        {
            Console.WriteLine("\n  === Configurações ===\n");

            try
            {
                if (!ConfigManager.Instance.Load())
                {
                    Console.WriteLine("  Configurações não carregadas. Verifique Config/settings.json.");
                    return;
                }

                var s = ConfigManager.Instance.Settings;
                if (s == null)
                {
                    Console.WriteLine("  Nenhuma configuração disponível.");
                    return;
                }

                Console.WriteLine("  [Imagens]");
                Console.WriteLine($"    Largura: {s.ImageSettings?.Width ?? 800}");
                Console.WriteLine($"    Altura: {s.ImageSettings?.Height ?? 600}");
                Console.WriteLine($"    Formato: {s.ImageSettings?.Format ?? "PNG"}");
                Console.WriteLine($"    Pasta Temp: {s.ImageSettings?.TempFolder ?? @".\Output\Temp"}");

                Console.WriteLine("\n  [Excel]");
                Console.WriteLine($"    Pasta Saída: {s.ExcelSettings?.OutputFolder ?? @".\Output"}");
                Console.WriteLine($"    Padrão Nome: {s.ExcelSettings?.FileNamePattern ?? "BOM_Export_{timestamp}.xlsx"}");
                Console.WriteLine($"    Largura Col. Imagem: {s.ExcelSettings?.ImageColumnWidth ?? 30}");

                Console.WriteLine("\n  [CATIA]");
                Console.WriteLine($"    Versão Mínima: {s.CATIASettings?.MinimumVersion ?? "V5R19"}");
                Console.WriteLine($"    Timeout (s): {s.CATIASettings?.TimeoutSeconds ?? 30}");

                Console.WriteLine("\n  [Log]");
                Console.WriteLine($"    Nível: {s.LogSettings?.LogLevel ?? "Information"}");
                Console.WriteLine($"    Pasta: {s.LogSettings?.LogFolder ?? @".\Logs"}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"  Erro ao carregar configurações: {ex.Message}");
            }
        }
    }
}
