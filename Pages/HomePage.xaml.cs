using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Velvet.Services;

namespace Velvet.Pages;

public sealed partial class HomePage : Page
{
    private StackPanel? _contentStack;
    private Grid? _heroContainer;
    private bool _dataLoaded;

    public HomePage()
    {
        InitializeComponent();
        var layout = ContentPageHelper.CreateLayout(this);
        _contentStack = layout.ContentStack;
        _heroContainer = layout.HeroContainer;
    }

    protected override async void OnNavigatedTo(NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        if (_dataLoaded) return;
        _dataLoaded = true;
        ContentPageHelper.ShowLoadingRows(_contentStack!, 4);
        await LoadContentAsync();
    }

    private async Task LoadContentAsync()
    {
        try
        {
            var tmdb = MainWindow.Instance!.Tmdb;
            var trendingTask = tmdb.TrendingAsync();
            var top10MoviesTask = tmdb.NetflixPakistanTop10MoviesAsync();
            var top10TVTask = tmdb.NetflixPakistanTop10TVAsync();
            var curatedTask = tmdb.GetCuratedRowsAsync("home");
            var topRatedTask = tmdb.TopRatedMoviesAsync();

            await Task.WhenAll(trendingTask, top10MoviesTask, top10TVTask, curatedTask, topRatedTask);

            var trending = trendingTask.Result?.Results ?? [];
            var top10Movies = top10MoviesTask.Result?.Results ?? [];
            var top10TV = top10TVTask.Result?.Results ?? [];
            var curated = curatedTask.Result ?? [];
            var topRated = topRatedTask.Result?.Results ?? [];

            var heroPool = trending.Where(t => !string.IsNullOrEmpty(t.BackdropPath)).Take(10).ToList();
            var heroItem = heroPool.Count > 0 ? heroPool[Random.Shared.Next(heroPool.Count)] : null;
            if (heroItem != null) ContentPageHelper.SetHero(_heroContainer!, heroItem);

            ContentPageHelper.ClearContentRows(_contentStack!);
            ContentPageHelper.AddContinueWatchingRow(_contentStack!);

            ContentPageHelper.AddRow(_contentStack!, "Trending Now", trending);

            ContentPageHelper.SetItemMediaType(top10Movies, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Top 10 Movies in Pakistan", ContentPageHelper.AddRanks(top10Movies), isRanked: true);

            ContentPageHelper.SetItemMediaType(top10TV, "tv");
            ContentPageHelper.AddRow(_contentStack!, "Top 10 TV Series in Pakistan", ContentPageHelper.AddRanks(top10TV), isRanked: true);

            foreach (var row in curated)
                ContentPageHelper.AddRow(_contentStack!, row.Title, row.Items);

            ContentPageHelper.SetItemMediaType(topRated, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Top Rated Movies", topRated);
        }
        catch (Exception ex)
        {
            MainWindow.Instance?.ShowToast($"Failed to load home: {ex.Message}", "error");
        }
    }
}
