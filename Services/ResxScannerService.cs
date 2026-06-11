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

/// <summary>
/// 片段信息类，包含片段内容、位置和大小写上下文
/// </summary>
public class SegmentInfo
{
    /// <summary>片段文本</summary>
    public string Text { get; set; } = string.Empty;
    
    /// <summary>在原字符串中的起始位置</summary>
    public int StartIndex { get; set; }
    
    /// <summary>片段长度</summary>
    public int Length { get; set; }
    
    /// <summary>大小写上下文</summary>
    public CapitalizationContext Context { get; set; } = CapitalizationContext.Unknown;
}

public class ResxScannerService : IResxScannerService
{
    private static readonly Regex ChineseRegex = new(@"[\u4e00-\u9fff\u3000-\u303f\uff00-\uffef]+", RegexOptions.Compiled);
    
    // 注释排除正则
    private static readonly Regex XamlCommentRegex = new(@"<!--[\s\S]*?-->", RegexOptions.Compiled);
    private static readonly Regex SlashCommentRegex = new(@"//.*?$", RegexOptions.Multiline | RegexOptions.Compiled);
    private static readonly Regex BlockCommentRegex = new(@"/\*[\s\S]*?\*/", RegexOptions.Compiled);
    private static readonly Regex DocCommentRegex = new(@"///.*?$", RegexOptions.Multiline | RegexOptions.Compiled);
    
    // 数字替换正则（用于模板合并）
    private static readonly Regex NumberRegex = new(@"\d+", RegexOptions.Compiled);
    
    // 日期时间格式识别
    private static readonly Regex DateTimeFormatRegex = new(@"[yYmMdDhHsS\-/年月日时分秒]+", RegexOptions.Compiled);
    
    // 分段提取：匹配中文片段、占位符、数字
    private static readonly Regex SegmentRegex = new(
        @"([\u4e00-\u9fff\u3000-\u303f\uff00-\uffef]+)|(\{[^}]+\})|(\d+)|([^\u4e00-\u9fff\u3000-\u303f\uff00-\uffef{}\d]+)",
        RegexOptions.Compiled);
    
    // XAML UI 属性提取：只匹配 Text/Content/ToolTip/Header/Description/Title/Watermark 等 UI 属性中的中文
    private static readonly Regex XamlUiPropertyRegex = new(
        @"(?:Text|Content|ToolTip|Header|Description|Title|Watermark|PlaceholderText|Label|Message|Caption)\s*=\s*""([^""]*[\u4e00-\u9fff][^""]*)""",
        RegexOptions.Compiled);
    
    // XAML 绑定表达式过滤：跳过 {Binding xxx} 中的中文
    private static readonly Regex BindingExpressionRegex = new(@"\{Binding[^}]*\}", RegexOptions.Compiled);
    
    // C# UI 相关字符串上下文：MessageBox/StatusText/Growl/Dialog 等
    private static readonly Regex CsUiStringContextRegex = new(
        @"(?:MessageBox\.Show|StatusText\s*=|Growl\.\w+|\.Text\s*=|\.Content\s*=|\.Header\s*=|\.Title\s*=|\.ToolTip\s*=|\.Watermark\s*=|\.PlaceholderText\s*=|\.Label\s*=|\.Message\s*=|\.Caption\s*=|\.Description\s*=|new\s+\w*Dialog\s*\{|Filter\s*=\s*|Title\s*=\s*|Description\s*=\s*)",
        RegexOptions.Compiled);

    public async Task<List<ResxRow>> ScanProjectAsync(string projectPath,
        IProgress<string> progress, CancellationToken ct = default)
    {
        return await Task.Run(() =>
        {
            var rows = new List<ResxRow>();
            var templateMap = new Dictionary<string, ResxRow>(); // 用于模板合并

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
                    
                    // 规则1：排除注释中的中文
                    content = XamlCommentRegex.Replace(content, "");
                    
                    // 优化1：只提取 UI 属性中的中文
                    var uiMatches = XamlUiPropertyRegex.Matches(content);
                    foreach (Match match in uiMatches)
                    {
                        var chineseText = match.Groups[1].Value.Trim();
                        if (string.IsNullOrEmpty(chineseText)) continue;
                        
                        // 优化3：跳过绑定表达式中的中文
                        if (BindingExpressionRegex.IsMatch(chineseText)) continue;
                        
                        // 分段提取：将字符串拆分为多个片段
                        var segments = ExtractSegments(chineseText);
                        foreach (var segment in segments)
                        {
                            // 规则2：模板合并
                            var template = NumberRegex.Replace(segment.Text, "{N}");
                            
                            // 检查是否已存在相同模板
                            if (templateMap.ContainsKey(template)) continue;
                            
                            // 规则3：识别日期时间格式
                            bool isDateTimeFormat = IsDateTimeFormat(segment.Text);
                            
                            var row = new ResxRow
                            {
                                Project = projectName,
                                File = @"Resources\Resource",
                                Key = isDateTimeFormat ? $"DATETIME_{rows.Count}" : $"XAML_{rows.Count}",
                                ZhCN = segment.Text,
                                CapitalizationContext = segment.Context
                            };
                            
                            rows.Add(row);
                            templateMap[template] = row;
                        }
                    }
                }
                catch { }
            }

            // C# 文件扫描
            var csFiles = Directory.EnumerateFiles(projectPath, "*.cs", SearchOption.AllDirectories).ToList();
            progress?.Report($"找到 {csFiles.Count} 个 .cs 文件");

            foreach (var file in csFiles)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    var content = File.ReadAllText(file);
                    
                    // 规则1：排除三种注释
                    content = DocCommentRegex.Replace(content, "");
                    content = BlockCommentRegex.Replace(content, "");
                    content = SlashCommentRegex.Replace(content, "");
                    
                    // 优化2：只提取 UI 相关上下文中的字符串
                    // 先找到所有 UI 上下文的位置
                    var uiContextMatches = CsUiStringContextRegex.Matches(content);
                    foreach (Match contextMatch in uiContextMatches)
                    {
                        // 从上下文位置开始，向后查找包含中文的字符串
                        var startIndex = contextMatch.Index;
                        var substring = content.Substring(startIndex, Math.Min(500, content.Length - startIndex));
                        
                        // 匹配字符串中的中文（支持 "" 和 @"" 格式）
                        var stringMatches = Regex.Matches(substring, @"(?:""([^""]*[\u4e00-\u9fff][^""]*)""|@""([^""]*[\u4e00-\u9fff][^""]*)"")");
                        foreach (Match strMatch in stringMatches)
                        {
                            var chineseText = (strMatch.Groups[1].Success ? strMatch.Groups[1].Value : strMatch.Groups[2].Value).Trim();
                            if (string.IsNullOrEmpty(chineseText)) continue;
                            
                            // 跳过绑定表达式
                            if (BindingExpressionRegex.IsMatch(chineseText)) continue;
                            
                            // 分段提取
                            var segments = ExtractSegments(chineseText);
                            foreach (var segment in segments)
                            {
                                // 模板合并
                                var template = NumberRegex.Replace(segment.Text, "{N}");
                                if (templateMap.ContainsKey(template)) continue;
                                
                                bool isDateTimeFormat = IsDateTimeFormat(segment.Text);
                                
                                var row = new ResxRow
                                {
                                    Project = projectName,
                                    File = @"Resources\Resource",
                                    Key = isDateTimeFormat ? $"DATETIME_{rows.Count}" : $"CS_{rows.Count}",
                                    ZhCN = segment.Text,
                                    CapitalizationContext = segment.Context
                                };
                                
                                rows.Add(row);
                                templateMap[template] = row;
                            }
                        }
                    }
                    
                    // 补充：提取格式化字符串 $"xxx{var}xxx" 中的中文模板
                    var interpolatedMatches = Regex.Matches(content, @"\$""([^""]*[\u4e00-\u9fff][^""]*)""");
                    foreach (Match match in interpolatedMatches)
                    {
                        var rawText = match.Groups[1].Value.Trim();
                        if (string.IsNullOrEmpty(rawText)) continue;
                        
                        // 分段提取插值字符串中的中文片段
                        var segments = ExtractSegments(rawText);
                        foreach (var segment in segments)
                        {
                            var template = NumberRegex.Replace(segment.Text, "{N}");
                            if (templateMap.ContainsKey(template)) continue;
                            
                            bool isDateTimeFormat = IsDateTimeFormat(segment.Text);
                            
                            var row = new ResxRow
                            {
                                Project = projectName,
                                File = @"Resources\Resource",
                                Key = isDateTimeFormat ? $"DATETIME_{rows.Count}" : $"FORMAT_{rows.Count}",
                                ZhCN = segment.Text,
                                CapitalizationContext = segment.Context
                            };
                            
                            rows.Add(row);
                            templateMap[template] = row;
                        }
                    }
                }
                catch { }
            }

            // 最终去重：按 ZhCN 去重
            rows = rows.GroupBy(r => r.ZhCN)
                       .Select(g => g.First())
                       .ToList();

            return rows;
        }, ct);
    }

    /// <summary>
    /// 分段提取字符串中的中文片段
    /// 返回需要翻译的片段信息列表（跳过占位符和纯数字）
    /// </summary>
    private static List<SegmentInfo> ExtractSegments(string text)
    {
        var segments = new List<SegmentInfo>();
        var matches = SegmentRegex.Matches(text);
        
        foreach (Match match in matches)
        {
            // Group 1: 中文片段 - 需要翻译
            if (match.Groups[1].Success)
            {
                var chinese = match.Groups[1].Value.Trim();
                if (!string.IsNullOrEmpty(chinese))
                {
                    var segmentInfo = new SegmentInfo
                    {
                        Text = chinese,
                        StartIndex = match.Groups[1].Index,
                        Length = match.Groups[1].Length,
                        Context = DetermineCapitalizationContext(text, match.Groups[1].Index)
                    };
                    segments.Add(segmentInfo);
                }
            }
            // Group 2: 占位符 {0} - 跳过
            // Group 3: 数字 - 跳过
            // Group 4: 其他字符（标点等）- 跳过
        }
        
        return segments;
    }
    
    /// <summary>
    /// 根据片段在原字符串中的位置确定大小写上下文
    /// </summary>
    private static CapitalizationContext DetermineCapitalizationContext(string fullText, int segmentStartIndex)
    {
        // 如果是字符串开头，可能是句子开头或UI标签
        if (segmentStartIndex == 0)
        {
            // 检查整个字符串是否只有这一个片段（UI标签模式）
            var segments = ExtractSegments(fullText);
            if (segments.Count == 1)
            {
                return CapitalizationContext.UILabel;
            }
            return CapitalizationContext.SentenceStart;
        }
        
        // 检查前面的字符
        var beforeSegment = fullText.Substring(0, segmentStartIndex);
        
        // 如果前面是标点符号（句号、问号、感叹号、冒号等），可能是句子开头
        if (beforeSegment.EndsWith("。") || beforeSegment.EndsWith("？") || 
            beforeSegment.EndsWith("！") || beforeSegment.EndsWith("：") ||
            beforeSegment.EndsWith(".") || beforeSegment.EndsWith("?") || 
            beforeSegment.EndsWith("!") || beforeSegment.EndsWith(":"))
        {
            return CapitalizationContext.SentenceStart;
        }
        
        // 如果前面是换行符，可能是新句子开头
        if (beforeSegment.EndsWith("\n") || beforeSegment.EndsWith("\r\n"))
        {
            return CapitalizationContext.SentenceStart;
        }
        
        // 默认是句子中间
        return CapitalizationContext.SentenceMiddle;
    }
    
    /// <summary>
    /// 判断是否为日期时间格式字符串
    /// </summary>
    private static bool IsDateTimeFormat(string text)
    {
        // 检查是否包含日期时间格式字符
        if (DateTimeFormatRegex.IsMatch(text))
        {
            // 进一步检查是否为纯格式字符串（如 yyyy年MM月dd日）
            var formatChars = text.Where(c => "yYmMdDhHsS".Contains(c)).Count();
            var totalChars = text.Length;
            
            // 如果格式字符占比超过 50%，认为是日期时间格式
            if (formatChars > 0 && (double)formatChars / totalChars > 0.5)
            {
                return true;
            }
        }
        return false;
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
