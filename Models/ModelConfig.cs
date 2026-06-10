using CommunityToolkit.Mvvm.ComponentModel;

namespace WpfResxTranslator.Models;

public partial class ModelConfig : ObservableObject
{
    [ObservableProperty] private string _apiKey = string.Empty;
    [ObservableProperty] private string _endpoint = string.Empty;
    [ObservableProperty] private bool _tested;
}
