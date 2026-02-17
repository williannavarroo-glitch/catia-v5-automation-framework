using System;
using System.Collections.Generic;
using System.IO;
using ClosedXML.Excel;
using CATIAAutomation.Core.Logging;
using CATIAAutomation.Core.Models;

namespace CATIAAutomation.Core.Excel
{
    /// <summary>
    /// Gera arquivo Excel com BOM e imagens usando ClosedXML.
    /// </summary>
    public class ExcelGenerator
    {
        private const int ImageWidth = 200;
        private const int ImageHeight = 150;
        private const int RowHeight = 120;

        /// <summary>
        /// Gera o arquivo Excel com a BOM e imagens.
        /// </summary>
        /// <param name="items">Lista de BOMItem.</param>
        /// <param name="outputPath">Caminho completo do arquivo de saída.</param>
        public void GenerateExcel(List<BOMItem> items, string outputPath)
        {
            if (items == null || items.Count == 0)
            {
                Logger.Warning("BOM vazia. Excel não gerado.");
                return;
            }

            try
            {
                string dir = Path.GetDirectoryName(outputPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                using (var workbook = new XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("BOM Export");

                    // Cabeçalhos
                    worksheet.Cell(1, 1).Value = "Nível";
                    worksheet.Cell(1, 2).Value = "Nome";
                    worksheet.Cell(1, 3).Value = "Imagem";
                    worksheet.Cell(1, 4).Value = "PartNumber";
                    worksheet.Cell(1, 5).Value = "Revision";
                    worksheet.Cell(1, 6).Value = "Caminho";

                    var headerRange = worksheet.Range(1, 1, 1, 6);
                    headerRange.Style.Font.Bold = true;
                    headerRange.Style.Fill.BackgroundColor = XLColor.LightBlue;
                    headerRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                    headerRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                    int row = 2;
                    foreach (var item in items)
                    {
                        worksheet.Cell(row, 1).Value = item.Level;
                        worksheet.Cell(row, 2).Value = item.GetIndentedName();
                        worksheet.Cell(row, 4).Value = item.PartNumber ?? "";
                        worksheet.Cell(row, 5).Value = item.Revision ?? "";
                        worksheet.Cell(row, 6).Value = item.FilePath ?? "";

                        if (!string.IsNullOrEmpty(item.ImagePath) && File.Exists(item.ImagePath))
                        {
                            try
                            {
                                worksheet.AddPicture(item.ImagePath)
                                    .MoveTo(worksheet.Cell(row, 3))
                                    .WithSize(ImageWidth, ImageHeight);
                            }
                            catch (Exception ex)
                            {
                                Logger.Warning(ex, "Não foi possível inserir imagem para {Name}.", item.Name);
                                worksheet.Cell(row, 3).Value = "(imagem não disponível)";
                            }
                        }
                        else
                        {
                            worksheet.Cell(row, 3).Value = "-";
                        }

                        worksheet.Row(row).Height = RowHeight;

                        var cellRange = worksheet.Range(row, 1, row, 6);
                        cellRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                        cellRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;

                        row++;
                    }

                    worksheet.Columns().AdjustToContents();
                    worksheet.Column(3).Width = 35;

                    workbook.SaveAs(outputPath);
                    Logger.Info("Excel gerado: {Path}", outputPath);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "Erro ao gerar Excel: {Path}", outputPath);
                throw;
            }
        }
    }
}
