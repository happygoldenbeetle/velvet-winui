using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Velvet.Helpers;
using Velvet.Models;
using Velvet.Services;

namespace Velvet.Pages;

public sealed partial class SearchResultsPage : Page
{
    private StackPanel? _resultsStack;
    private ProgressRing? _loading;
    private string _lastQuery = "";

    public SearchResultsPage()
    {
        InitializeComponent();
        Background = (SolidColorBrush)Application.Current.Resources["VelvetBgPrimaryBrush"];
        FontFamily = (FontFamily)Application.Current.Resources["NetflixSans"];
        BuildLayout();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (e.Parameter is string query && query != _lastQuery)
        {
            _lastQuery = query;
            _ = SearchAsync(query);
        }
    }

    private void BuildLayout()
    {
        var root = new Grid
        {
            Padding = new Thickness(24, 90, 24, 24)
        };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        root.Children.Add(new TextBlock
        {
            Text = "Search Results",
            FontSize = 30,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            FontFamily = (FontFamily)Application.Current.Resources["NetflixSansBold"],
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            Margin = new Thickness(0, 0, 0, 20)
        });

        var scroll = new ScrollViewer
        {
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
        };
        Grid.SetRow(scroll, 1);

        _resultsStack = new StackPanel { Spacing = 24 };
        scroll.Content = _resultsStack;
        root.Children.Add(scroll);

        _loading = new ProgressRing
        {
            IsActive = false,
            Width = 40, Height = 40,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Foreground = (SolidColorBrush)Application.Current.Resources["VelvetAccentBrush"]
        };
        Grid.SetRow(_loading, 1);
        root.Children.Add(_loading);

        Content = root;
    }

    private async Task SearchAsync(string query)
    {
        if (_resultsStack == null || _loading == null) return;
        _resultsStack.Children.Clear();
        _loading.IsActive = true;

        try
        {
            var tmdb = MainWindow.Instance!.Tmdb;

            var moviesTask = tmdb.SearchMoviesAsync(query);
            var tvTask = tmdb.SearchTVAsync(query);

            await Task.WhenAll(moviesTask, tvTask);

            var movies = moviesTask.Result?.Results?.Where(m => !string.IsNullOrEmpty(m.PosterPath)).ToList() ?? [];
            var tvShows = tvTask.Result?.Results?.Where(t => !string.IsNullOrEmpty(t.PosterPath)).ToList() ?? [];

            _loading.IsActive = false;

            // Title
            var titleRoot = (Grid)Content;
            if (titleRoot.Children[0] is TextBlock tb)
                tb.Text = $"Results for \"{query}\"";

            if (movies.Count == 0 && tvShows.Count == 0)
            {
                _resultsStack.Children.Add(UIBuilder.BuildEmptyState("\uE721", "No results found",
                    $"We couldn't find anything matching \"{query}\""));
                return;
            }

            // Movies section
            if (movies.Count > 0)
            {
                ContentPageHelper.SetItemMediaType(movies, "movie");
                AddSection("Movies", movies);
            }

            // TV Shows section
            if (tvShows.Count > 0)
            {
                ContentPageHelper.SetItemMediaType(tvShows, "tv");

                // Split anime from regular TV
                var anime = tvShows.Where(t => t.IsAnime).ToList();
                var regular = tvShows.Where(t => !t.IsAnime).ToList();

                if (regular.Count > 0) AddSection("TV Shows", regular);
                if (anime.Count > 0) AddSection("Anime", anime);
            }
        }
        catch (Exception ex)
        {
            _loading!.IsActive = false;
            MainWindow.Instance?.ShowToast($"Search failed: {ex.Message}", "error");
        }
    }

    private void AddSection(string title, List<MediaItem> items)
    {
        if (_resultsStack == null) return;

        var section = new StackPanel { Spacing = 12 };
        section.Children.Add(new TextBlock
        {
            Text = title,
            FontSize = 36,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            FontFamily = (FontFamily)Application.Current.Resources["NetflixSansBold"],
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255))
        });


        var gridView = new GridView
        {
            IsItemClickEnabled = false,
            SelectionMode = ListViewSelectionMode.None,
            HorizontalAlignment = HorizontalAlignment.Left
        };

        foreach (var item in items)
        {
            gridView.Items.Add(UIBuilder.BuildMediaCard(item,
                onClick: i => MainWindow.Instance?.ShowDetail(i)));
        }

        section.Children.Add(gridView);
        _resultsStack.Children.Add(section);
    }
}
