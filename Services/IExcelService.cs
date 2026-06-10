using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public interface IExcelService
{
    Task<List<ResxRow>> ImportAsync(string filePath, CancellationToken ct = default);
    Task ExportAsync(string filePath, List<ResxRow> rows,
        List<string> allColumnNames, CancellationToken ct = default);
}
