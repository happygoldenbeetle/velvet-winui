using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Navigation;
using Velvet.Helpers;
using Velvet.Models;
using Velvet.Services;

namespace Velvet.Pages;

public sealed partial class MyListPage : Page
{
    private GridView? _gridView;

    public MyListPage()
    {
        InitializeComponent();
        Background = (SolidColorBrush)Application.Current.Resources["VelvetBgPrimaryBrush"];
        FontFamily = (FontFamily)Application.Current.Resources["NetflixSans"];
        BuildLayout();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        Refresh();
    }

    private void BuildLayout()
    {
        var root = new Grid
        {
            Padding = new Thickness(24, 90, 24, 24)
        };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // Title
        root.Children.Add(new TextBlock
        {
            Text = "My List",
            FontSize = 30,
            FontWeight = Microsoft.UI.Text.FontWeights.ExtraBold,
            FontFamily = (FontFamily)Application.Current.Resources["NetflixSansBold"],
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            Margin = new Thickness(0, 0, 0, 20)
        });

        // Grid
        _gridView = new GridView
        {
            IsItemClickEnabled = false,
            SelectionMode = ListViewSelectionMode.None,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        Grid.SetRow(_gridView, 1);
        root.Children.Add(_gridView);

        Content = root;
    }

    public void Refresh()
    {
        if (_gridView == null) return;
        var myList = MainWindow.Instance?.GetMyList() ?? [];

        _gridView.Items.Clear();
        var root = (Grid)Content;
        for (var i = root.Children.Count - 1; i >= 0; i--)
            if (root.Children[i] is StackPanel sp && sp.Tag is string s && s == "empty")
                root.Children.RemoveAt(i);

        if (myList.Count == 0)
        {
            var empty = UIBuilder.BuildEmptyState("\uE728", "Your list is empty",
                "Add movies and shows to your list to watch them later.");
            empty.Tag = "empty";
            Grid.SetRow(empty, 1);
            root.Children.Add(empty);
            return;
        }

        foreach (var item in myList)
        {
            var card = UIBuilder.BuildMediaCard(item,
                onClick: i => MainWindow.Instance?.ShowDetail(i));
            _gridView.Items.Add(card);
        }
    }
}
