using Microsoft.UI.Xaml.Controls;
using Velvet.Services;
using Velvet.Models;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml;
using System.Linq;

namespace Velvet.Pages;

public sealed partial class SettingsPage : Page
{
    private AppSettings _settings = new();

    public SettingsPage()
    {
        InitializeComponent();
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        _settings = await LocalStorageService.LoadSettingsAsync() ?? new AppSettings();
        
        // Select the correct combo item
        var item = MenuStyleCombo.Items.OfType<ComboBoxItem>().FirstOrDefault(i => i.Tag.ToString() == _settings.MenuStyle);
        if (item != null)
        {
            MenuStyleCombo.SelectedItem = item;
        }
        else
        {
            MenuStyleCombo.SelectedIndex = 0; // Default to Classic
        }
    }

    private async void MenuStyleCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (MenuStyleCombo.SelectedItem is ComboBoxItem item)
        {
            var style = item.Tag?.ToString() ?? "classic";
            if (_settings.MenuStyle != style)
            {
                _settings.MenuStyle = style;
                await LocalStorageService.SaveSettingsAsync(_settings);
                
                // We'd ideally notify MainWindow to re-render styles, but since it's just WinUI, 
                // the user might need to restart or we can add an event.
                MainWindow.Instance?.UpdateMenuStyle(style);
            }
        }
    }
}
