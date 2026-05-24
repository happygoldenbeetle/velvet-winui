using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Velvet.Pages;

public sealed partial class MoviesPage : Page
{
    private StackPanel? _contentStack;
    private Grid? _heroContainer;
    private bool _dataLoaded;

    public MoviesPage()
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
            var popularTask = tmdb.PopularMoviesAsync();
            var top10Task = tmdb.NetflixPakistanTop10MoviesAsync();
            var topRatedTask = tmdb.TopRatedMoviesAsync();
            var nowPlayingTask = tmdb.NowPlayingMoviesAsync();
            var upcomingTask = tmdb.UpcomingMoviesAsync();
            var curatedTask = tmdb.GetCuratedRowsAsync("movies");

            await Task.WhenAll(popularTask, top10Task, topRatedTask, nowPlayingTask, upcomingTask, curatedTask);

            var popular = popularTask.Result?.Results ?? [];
            var top10 = top10Task.Result?.Results ?? [];
            var topRated = topRatedTask.Result?.Results ?? [];
            var nowPlaying = nowPlayingTask.Result?.Results ?? [];
            var upcoming = upcomingTask.Result?.Results ?? [];
            var curated = curatedTask.Result ?? [];

            var heroPool = popular.Where(m => !string.IsNullOrEmpty(m.BackdropPath)).Take(10).ToList();
            var hero = heroPool.Count > 0 ? heroPool[Random.Shared.Next(heroPool.Count)] : null;
            if (hero != null) { hero.MediaType = "movie"; ContentPageHelper.SetHero(_heroContainer!, hero); }

            ContentPageHelper.ClearContentRows(_contentStack!);

            ContentPageHelper.SetItemMediaType(popular, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Popular Movies", popular);

            ContentPageHelper.SetItemMediaType(top10, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Top 10 Movies in Pakistan", ContentPageHelper.AddRanks(top10), isRanked: true);

            foreach (var row in curated)
                ContentPageHelper.AddRow(_contentStack!, row.Title, row.Items);

            ContentPageHelper.SetItemMediaType(topRated, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Top Rated", topRated);

            ContentPageHelper.SetItemMediaType(nowPlaying, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Now Playing", nowPlaying);

            ContentPageHelper.SetItemMediaType(upcoming, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Upcoming", upcoming);
        }
        catch (Exception ex)
        {
            MainWindow.Instance?.ShowToast($"Failed to load movies: {ex.Message}", "error");
        }
    }
}
