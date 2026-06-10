using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace WpfResxTranslator.Services;

public interface IResxScannerService
{
    Task<List<Models.ResxRow>> ScanProjectAsync(string projectPath,
        IProgress<string> progress, CancellationToken ct = default);
}
