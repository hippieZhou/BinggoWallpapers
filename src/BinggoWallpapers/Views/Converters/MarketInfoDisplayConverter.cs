using BinggoWallpapers.Models.Dtos;
using BinggoWallpapers.Services.Contracts;
using Microsoft.UI.Xaml.Data;

namespace BinggoWallpapers.Views.Converters;

public partial class MarketInfoDisplayConverter : IValueConverter
{
    private ILanguageSelectorService? _languageSelector;

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is MarketInfoDto marketInfo)
        {
            _languageSelector ??= App.GetService<ILanguageSelectorService>();
            return _languageSelector.GetMarketDisplayName(marketInfo);
        }

        return value?.ToString();
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}
