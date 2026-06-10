using System;
using System.Net.Http;
using System.Windows;
using System.Windows.Media;
using WpfResxTranslator.Models;
using WpfResxTranslator.Services;
using WpfResxTranslator.ViewModels;
using WpfResxTranslator.Views;

namespace WpfResxTranslator;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // 禁用 GPU 硬件渲染，使用软件渲染
        RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;

        DispatcherUnhandledException += (s, args) =>
        {
            MessageBox.Show($"未处理异常: {args.Exception.Message}\n{args.Exception.StackTrace}", "错误");
            args.Handled = true;
        };

        try
        {
            var settingsService = new SettingsService();
            var sessionService = new SessionService();
            var excelService = new ExcelService();
            var scannerService = new ResxScannerService();
            var translationService = new DeepSeekTranslationService(new HttpClient());

            var settings = settingsService.Load();

            var step1VM = new Step1ViewModel(scannerService, excelService);
            var step2VM = new Step2ViewModel(translationService, settingsService);
            var step3VM = new Step3ViewModel(excelService, sessionService);
            var settingsVM = new SettingsViewModel(settingsService, translationService);

            var mainVM = new MainViewModel(step1VM, step2VM, step3VM, settingsVM);
            mainVM.Initialize(settings);

            var mainWindow = new MainWindow(mainVM);
            mainWindow.Show();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"启动失败: {ex.Message}\n{ex.StackTrace}", "错误",
                MessageBoxButton.OK, MessageBoxImage.Error);
            Shutdown(1);
        }
    }
}
