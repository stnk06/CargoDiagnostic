using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using OfficeOpenXml;
using OfficeOpenXml.Style;

namespace CargoDiagnostic.Services.Implementations
{
    public class ExcelExportService
    {
        public ExcelExportService()
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        public async Task ExportToExcelAsync<T>(IEnumerable<T> data, string filePath, Dictionary<string, string> columnMappings)
        {
            await Task.Run(() =>
            {
                var fileInfo = new FileInfo(filePath);
                if (fileInfo.Exists)
                {
                    fileInfo.Delete();
                }

                using var package = new ExcelPackage(fileInfo);
                var ws = package.Workbook.Worksheets.Add("Export");

                int col = 1;
                foreach (var headerTitle in columnMappings.Values)
                {
                    var cell = ws.Cells[1, col];
                    cell.Value = headerTitle;

                    cell.Style.Font.Bold = true;
                    cell.Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                    cell.Style.Border.Bottom.Style = ExcelBorderStyle.Thin;

                    col++;
                }

                int row = 2;
                foreach (var item in data)
                {
                    col = 1;
                    foreach (var propName in columnMappings.Keys)
                    {
                        var cell = ws.Cells[row, col];

                        var prop = typeof(T).GetProperty(propName);
                        object? value = null;

                        if (prop != null)
                        {
                            value = prop.GetValue(item);
                        }

                        cell.Value = value;

                        if (value is DateTime)
                        {
                            cell.Style.Numberformat.Format = "dd.MM.yyyy";
                        }

                        col++;
                    }
                    row++;
                }

                ws.Cells[ws.Dimension.Address].AutoFitColumns();

                package.Save();
            });
        }
    }
}