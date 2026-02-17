using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using CATIAAutomation.Core.Logging;
using CATIAAutomation.Core.Models;

namespace CATIAAutomation.Core.CATIA
{
    /// <summary>
    /// Extrai Bill of Materials (BOM) recursivamente de um Product do CATIA.
    /// Usa ComHelper para compatibilidade com todas as versões.
    /// </summary>
    public class BOMExtractor
    {
        /// <summary>
        /// Extrai BOM a partir do documento CATIA. Detecta CATProduct (BOM recursivo) ou CATPart (um único item).
        /// Tenta propriedade e método get_Product()/get_Part() por compatibilidade COM.
        /// </summary>
        public List<BOMItem> ExtractBOMFromDocument(object doc)
        {
            if (doc == null)
            {
                Logger.Warning("Documento é null.");
                return new List<BOMItem>();
            }

            object rootProduct = CATIAConnector.GetProductFromDocument(doc);
            if (rootProduct != null)
            {
                Logger.Info("Documento CATProduct detectado. Extraindo BOM recursiva.");
                return ExtractBOM(rootProduct, 0);
            }

            object part = CATIAConnector.GetPartFromDocument(doc);
            if (part != null)
            {
                Logger.Info("Documento CATPart detectado. Criando BOM com 1 item.");
                string name = GetProductName(part);
                string partNumber = TryGetProperty(part, "PartNumber");
                string filePath = TryGetProperty(doc, "FullName");
                var singleItem = new BOMItem
                {
                    Name = name,
                    Level = 0,
                    PartNumber = partNumber ?? "",
                    Revision = TryGetProperty(part, "Revision") ?? "",
                    FilePath = filePath ?? ""
                };
                return new List<BOMItem> { singleItem };
            }

            string fullName = TryGetProperty(doc, "FullName");
            string nameDoc = TryGetProperty(doc, "Name");
            Logger.Warning("Não foi possível acessar Product nem Part no documento. Nome: {Name}", nameDoc ?? fullName ?? "(vazio)");
            return new List<BOMItem>();
        }

        /// <summary>
        /// Extrai a BOM completa a partir do produto raiz.
        /// </summary>
        /// <param name="rootProduct">Produto raiz (Product ou Part).</param>
        /// <param name="level">Nível hierárquico inicial (0 para raiz).</param>
        /// <returns>Lista plana de BOMItem.</returns>
        public List<BOMItem> ExtractBOM(object rootProduct, int level = 0)
        {
            var result = new List<BOMItem>();

            if (rootProduct == null)
            {
                Logger.Warning("rootProduct é null. BOM vazia.");
                return result;
            }

            try
            {
                ExtractBOMRecursive(rootProduct, level, result);
                Logger.Info("BOM extraída: {Count} itens.", result.Count);
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Erro ao extrair BOM.");
            }

            return result;
        }

        private static string TryGetProperty(object obj, string propertyName)
        {
            object val = ComHelper.GetProperty(obj, propertyName);
            return val?.ToString() ?? "";
        }

        private void ExtractBOMRecursive(object product, int level, List<BOMItem> result)
        {
            if (product == null) return;

            try
            {
                var item = new BOMItem
                {
                    Level = level,
                    Name = GetProductName(product),
                    PartNumber = GetPartNumber(product),
                    Revision = GetRevision(product),
                    FilePath = GetFilePath(product)
                };

                result.Add(item);
                Logger.Debug("Item extraído: {Name} (Nível {Level})", item.Name, level);

                object products = ComHelper.GetPropertyWithReflectionFallback(product, "Products");
                if (products != null)
                {
                    int count = ComHelper.GetCount(products);
                    for (int i = 1; i <= count; i++)
                    {
                        try
                        {
                            object childProduct = ComHelper.GetItem(products, i);
                            if (childProduct != null)
                            {
                                ExtractBOMRecursive(childProduct, level + 1, result);
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Warning(ex, "Erro ao processar produto filho {Index}. Continuando.", i);
                        }
                    }

                    try
                    {
                        Marshal.ReleaseComObject(products);
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                Logger.Warning(ex, "Erro ao extrair item no nível {Level}. Continuando.", level);
            }
        }

        private string GetProductName(object product)
        {
            object name = ComHelper.InvokeMethod(product, "get_Name");
            if (name != null && !string.IsNullOrEmpty(name.ToString()))
                return name.ToString();
            name = ComHelper.GetProperty(product, "Name");
            if (name != null && !string.IsNullOrEmpty(name.ToString()))
                return name.ToString();
            name = ComHelper.GetPropertyWithReflectionFallback(product, "Name");
            if (name != null && !string.IsNullOrEmpty(name.ToString()))
                return name.ToString();
            // No CATIA, o nome da instância pode estar em ReferenceProduct (parte referenciada)
            object refProduct = ComHelper.GetPropertyWithReflectionFallback(product, "ReferenceProduct");
            if (refProduct != null)
            {
                name = ComHelper.GetPropertyWithReflectionFallback(refProduct, "Name");
                if (name != null && !string.IsNullOrEmpty(name.ToString()))
                    return name.ToString();
                name = ComHelper.InvokeMethod(refProduct, "get_Name");
                if (name != null && !string.IsNullOrEmpty(name.ToString()))
                    return name.ToString();
            }
            return "Sem nome";
        }

        private string GetPartNumber(object product)
        {
            object pn = ComHelper.GetProperty(product, "PartNumber");
            if (pn != null && !string.IsNullOrEmpty(pn.ToString()))
                return pn.ToString();
            pn = ComHelper.InvokeMethod(product, "get_PartNumber");
            if (pn != null && !string.IsNullOrEmpty(pn.ToString()))
                return pn.ToString();
            pn = ComHelper.GetPropertyWithReflectionFallback(product, "PartNumber");
            return pn?.ToString() ?? "";
        }

        private string GetRevision(object product)
        {
            object rev = ComHelper.GetProperty(product, "Revision");
            if (rev != null && !string.IsNullOrEmpty(rev.ToString()))
                return rev.ToString();
            rev = ComHelper.InvokeMethod(product, "get_Revision");
            if (rev != null && !string.IsNullOrEmpty(rev.ToString()))
                return rev.ToString();
            rev = ComHelper.GetPropertyWithReflectionFallback(product, "Revision");
            return rev?.ToString() ?? "";
        }

        private string GetFilePath(object product)
        {
            try
            {
                object refProduct = ComHelper.GetProperty(product, "ReferenceProduct") ?? product;
                if (refProduct == null) return "";

                object parent = ComHelper.GetProperty(refProduct, "Parent");
                if (parent == null) return "";

                object path = ComHelper.GetProperty(parent, "FullName");
                string pathStr = path?.ToString() ?? "";
                try { Marshal.ReleaseComObject(parent); } catch { }
                return pathStr;
            }
            catch
            {
                return "";
            }
        }
    }
}
