using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public class ExcelService : IExcelService
{
    public async Task<List<ResxRow>> ImportAsync(string filePath, CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var rows = new List<ResxRow>();
            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read);
            IWorkbook workbook = filePath.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase)
                ? new XSSFWorkbook(fs)
                : WorkbookFactory.Create(fs);
            var ws = workbook.GetSheetAt(0);

            var headerRow = ws.GetRow(0);
            if (headerRow == null) return rows;

            var headers = new Dictionary<string, int>();
            for (int col = 0; col <= headerRow.LastCellNum; col++)
            {
                var cell = headerRow.GetCell(col);
                if (cell != null)
                    headers[cell.ToString() ?? ""] = col;
            }

            for (int r = 1; r <= ws.LastRowNum; r++)
            {
                var row = ws.GetRow(r);
                if (row == null) continue;

                var resxRow = new ResxRow();
                if (headers.TryGetValue("Project", out var pCol))
                    resxRow.Project = GetCellString(row.GetCell(pCol));
                if (headers.TryGetValue("File", out var fCol))
                    resxRow.File = GetCellString(row.GetCell(fCol));
                if (headers.TryGetValue("Key", out var kCol))
                    resxRow.Key = GetCellString(row.GetCell(kCol));
                if (headers.TryGetValue("zh-CN", out var zCol))
                    resxRow.ZhCN = GetCellString(row.GetCell(zCol));

                foreach (var header in headers)
                {
                    if (header.Key.StartsWith("Comment."))
                    {
                        var lang = header.Key.Substring(8);
                        resxRow.Comments[lang] = GetCellString(row.GetCell(header.Value));
                    }
                    else if (header.Key.StartsWith(".") && header.Key.Length > 1)
                    {
                        var lang = header.Key.Substring(1);
                        resxRow.Translations[lang] = GetCellString(row.GetCell(header.Value));
                    }
                }

                rows.Add(resxRow);
            }

            return rows;
        }, ct);
    }

    public async Task ExportAsync(string filePath, List<ResxRow> rows,
        List<string> allColumnNames, CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            IWorkbook workbook = new XSSFWorkbook();
            var ws = workbook.CreateSheet("Translations");

            var headerRow = ws.CreateRow(0);
            var headerStyle = workbook.CreateCellStyle();
            var headerFont = workbook.CreateFont();
            headerFont.IsBold = true;
            headerStyle.SetFont(headerFont);
            for (int i = 0; i < allColumnNames.Count; i++)
            {
                var cell = headerRow.CreateCell(i);
                cell.SetCellValue(allColumnNames[i]);
                cell.CellStyle = headerStyle;
            }

            for (int r = 0; r < rows.Count; r++)
            {
                var row = rows[r];
                var sheetRow = ws.CreateRow(r + 1);
                for (int c = 0; c < allColumnNames.Count; c++)
                {
                    var col = allColumnNames[c];
                    var val = col switch
                    {
                        "Project" => row.Project,
                        "File" => row.File,
                        "Key" => row.Key,
                        "zh-CN" => row.ZhCN,
                        _ when col.StartsWith("Comment.") => row.GetComment(col.Substring(8)),
                        _ when col.StartsWith(".") => row.GetTranslation(col.Substring(1)),
                        _ => ""
                    };
                    sheetRow.CreateCell(c).SetCellValue(val);
                }
            }

            for (int i = 0; i < allColumnNames.Count; i++)
                ws.AutoSizeColumn(i);

            using var fs = new FileStream(filePath, FileMode.Create, FileAccess.Write);
            workbook.Write(fs);
        }, ct);
    }

    private static string GetCellString(ICell? cell)
    {
        if (cell == null) return string.Empty;
        return cell.CellType switch
        {
            CellType.String => cell.StringCellValue ?? string.Empty,
            CellType.Numeric => DateUtil.IsCellDateFormatted(cell)
                ? cell.DateCellValue?.ToString() ?? string.Empty
                : cell.NumericCellValue.ToString(),
            CellType.Boolean => cell.BooleanCellValue.ToString(),
            CellType.Formula => cell.CellFormula ?? string.Empty,
            _ => cell.ToString() ?? string.Empty
        };
    }
}
