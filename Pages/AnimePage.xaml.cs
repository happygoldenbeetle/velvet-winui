using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Velvet.Models;

namespace Velvet.Pages;

public sealed partial class AnimePage : Page
{
    private StackPanel? _contentStack;
    private Grid? _heroContainer;
    private bool _dataLoaded;

    public AnimePage()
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
            var popularTVTask = tmdb.PopularAnimeTVAsync();
            var topRatedTVTask = tmdb.TopRatedAnimeTVAsync();
            var popularMoviesTask = tmdb.PopularAnimeMoviesAsync();
            var topRatedMoviesTask = tmdb.TopRatedAnimeMoviesAsync();
            var animeRightNowTask = tmdb.AnimeRightNowAsync(10);
            var curatedTask = tmdb.GetCuratedRowsAsync("anime");

            await Task.WhenAll(popularTVTask, topRatedTVTask, popularMoviesTask, topRatedMoviesTask, curatedTask);

            var popularTV = popularTVTask.Result?.Results ?? [];
            var topRatedTV = topRatedTVTask.Result?.Results ?? [];
            var popularMovies = popularMoviesTask.Result?.Results ?? [];
            var topRatedMovies = topRatedMoviesTask.Result?.Results ?? [];
            var curated = curatedTask.Result ?? [];

            List<MediaItem> animeRightNow;
            try { animeRightNow = await animeRightNowTask; }
            catch { animeRightNow = []; }

            var heroPool = popularTV
                .Concat(topRatedTV)
                .Where(m => !string.IsNullOrEmpty(m.BackdropPath))
                .Take(20)
                .ToList();
            var hero = heroPool.Count > 0 ? heroPool[Random.Shared.Next(heroPool.Count)] : null;
            if (hero != null) { hero.MediaType = "tv"; ContentPageHelper.SetHero(_heroContainer!, hero); }

            ContentPageHelper.ClearContentRows(_contentStack!);

            if (animeRightNow.Count > 0)
                ContentPageHelper.AddRow(_contentStack!, "Anime Right Now", animeRightNow);

            ContentPageHelper.SetItemMediaType(popularTV, "tv");
            ContentPageHelper.AddRow(_contentStack!, "Popular Anime Series", popularTV);

            ContentPageHelper.SetItemMediaType(topRatedTV, "tv");
            ContentPageHelper.AddRow(_contentStack!, "Top Rated Anime Series", topRatedTV);

            foreach (var row in curated)
                ContentPageHelper.AddRow(_contentStack!, row.Title, row.Items);

            ContentPageHelper.SetItemMediaType(popularMovies, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Popular Anime Movies", popularMovies);

            ContentPageHelper.SetItemMediaType(topRatedMovies, "movie");
            ContentPageHelper.AddRow(_contentStack!, "Top Rated Anime Movies", topRatedMovies);
        }
        catch (Exception ex)
        {
            MainWindow.Instance?.ShowToast($"Failed to load anime: {ex.Message}", "error");
        }
    }
}
