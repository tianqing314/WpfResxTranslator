using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Resources;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using WpfResxTranslator.Models;

namespace WpfResxTranslator.Services;

public class ResxScannerService : IResxScannerService
{
    private static readonly Regex ChineseRegex = new(@"[\u4e00-\u9fff\u3000-\u303f\uff00-\uffef]+", RegexOptions.Compiled);

    public async Task<List<ResxRow>> ScanProjectAsync(string projectPath,
        IProgress<string> progress, CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var rows = new List<ResxRow>();

            var resxFiles = Directory.EnumerateFiles(projectPath, "*.resx", SearchOption.AllDirectories)
                .Where(f => !f.Contains(".en-US") && !f.Contains(".ja-JP") && !f.Contains(".ko-KR")
                    && !f.Contains(".fr-FR") && !f.Contains(".de-DE") && !f.Contains(".es-ES")
                    && !f.Contains(".pt-BR") && !f.Contains(".it-IT") && !f.Contains(".ru-RU")
                    && !f.Contains(".vi-VN") && !f.Contains(".th-TH") && !f.Contains(".id-ID")
                    && !f.Contains(".ms-MY") && !f.Contains(".fil-PH"))
                .ToList();

            progress?.Report($"找到 {resxFiles.Count} 个 .resx 文件");

            foreach (var file in resxFiles)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var relativePath = Path.GetRelativePath(projectPath, file);
                    var dirName = Path.GetDirectoryName(relativePath) ?? "";
                    var project = dirName.Split(Path.DirectorySeparatorChar).FirstOrDefault() ?? "";

                    using var reader = new ResXResourceReader(file);
                    foreach (DictionaryEntry entry in reader)
                    {
                        if (entry.Value is string value && ChineseRegex.IsMatch(value))
                        {
                            rows.Add(new ResxRow
                            {
                                Project = project,
                                File = relativePath,
                                Key = entry.Key?.ToString() ?? "",
                                ZhCN = value
                            });
                        }
                    }
                }
                catch { }
            }

            var xamlFiles = Directory.EnumerateFiles(projectPath, "*.xaml", SearchOption.AllDirectories).ToList();
            progress?.Report($"找到 {xamlFiles.Count} 个 .xaml 文件");

            foreach (var file in xamlFiles)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var content = File.ReadAllText(file);
                    var matches = ChineseRegex.Matches(content);
                    if (matches.Count > 0)
                    {
                        var relativePath = Path.GetRelativePath(projectPath, file);
                        var dirName = Path.GetDirectoryName(relativePath) ?? "";
                        var project = dirName.Split(Path.DirectorySeparatorChar).FirstOrDefault() ?? "";

                        foreach (Match match in matches)
                        {
                            rows.Add(new ResxRow
                            {
                                Project = project,
                                File = relativePath,
                                Key = $"XAML_{rows.Count}",
                                ZhCN = match.Value
                            });
                        }
                    }
                }
                catch { }
            }

            return rows;
        }, ct);
    }
}
