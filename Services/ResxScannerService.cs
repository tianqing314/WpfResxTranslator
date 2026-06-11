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

            // 查找以 Util.LanguageResources 结尾的类库名作为 Project 名
            var projectName = FindLanguageResourcesProject(projectPath);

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
                    using var reader = new ResXResourceReader(file);
                    foreach (DictionaryEntry entry in reader)
                    {
                        if (entry.Value is string value && ChineseRegex.IsMatch(value))
                        {
                            rows.Add(new ResxRow
                            {
                                Project = projectName,
                                File = @"Resources\Resource",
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
                        foreach (Match match in matches)
                        {
                            rows.Add(new ResxRow
                            {
                                Project = projectName,
                                File = @"Resources\Resource",
                                Key = $"XAML_{rows.Count}",
                                ZhCN = match.Value
                            });
                        }
                    }
                }
                catch { }
            }

            // 去重：按 Key 去重，保留第一个
            rows = rows.GroupBy(r => r.Key)
                       .Select(g => g.First())
                       .ToList();

            return rows;
        }, ct);
    }

    /// <summary>
    /// 查找以 Util.LanguageResources 结尾的类库名
    /// </summary>
    private static string FindLanguageResourcesProject(string projectPath)
    {
        try
        {
            // 查找 .csproj 文件
            var csprojFiles = Directory.EnumerateFiles(projectPath, "*.csproj", SearchOption.AllDirectories)
                .ToList();

            foreach (var csproj in csprojFiles)
            {
                var dirName = Path.GetFileName(Path.GetDirectoryName(csproj));
                if (dirName != null && dirName.EndsWith(".LanguageResources", StringComparison.OrdinalIgnoreCase))
                {
                    return dirName;
                }
            }

            // 查找 .sln 文件中的项目名
            var slnFiles = Directory.EnumerateFiles(projectPath, "*.sln", SearchOption.TopDirectoryOnly)
                .ToList();

            foreach (var sln in slnFiles)
            {
                var content = File.ReadAllText(sln);
                var match = Regex.Match(content, @"Project\(""[^""]+""\)\s*=\s*""([^""]*LanguageResources[^""]*)""");
                if (match.Success)
                {
                    return match.Groups[1].Value;
                }
            }

            // 如果没找到，返回目录名
            return Path.GetFileName(projectPath) ?? "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }
}
