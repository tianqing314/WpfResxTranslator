using System.Windows;
using WpfResxTranslator.ViewModels;

namespace WpfResxTranslator.Views;

public partial class TranslationProgressDialog : Window
{
    private readonly TranslationProgressViewModel _vm;

    public TranslationProgressDialog(TranslationProgressViewModel viewModel)
    {
        InitializeComponent();
        _vm = viewModel;
        DataContext = _vm;
        _vm.TranslationCompleted += OnTranslationCompleted;
    }

    private void OnTranslationCompleted()
    {
        Dispatcher.Invoke(() =>
        {
            if (_vm.IsCancelled)
            {
                Title = "翻译已取消";
                HeaderTitle.Text = "翻译已取消";
                HeaderIcon.Text = "\uE71A"; // Stop
                CompletedIcon.Text = "\uE7BA"; // Warning
            }
            else
            {
                Title = "翻译完成";
                HeaderTitle.Text = "翻译完成";
                HeaderIcon.Text = "\uE73E"; // CheckMark
                CompletedIcon.Text = "\uE73E";
            }
            ProgressContent.Visibility = Visibility.Collapsed;
            CompletedContent.Visibility = Visibility.Visible;
        });
    }

    private void OnRetryClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }

    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();

    protected override void OnClosed(System.EventArgs e)
    {
        _vm.TranslationCompleted -= OnTranslationCompleted;
        base.OnClosed(e);
    }
}
