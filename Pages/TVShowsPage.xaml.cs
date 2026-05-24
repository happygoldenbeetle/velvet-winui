using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace Velvet.Pages;

public sealed partial class TVShowsPage : Page
{
    private StackPanel? _contentStack;
    private Grid? _heroContainer;
    private bool _dataLoaded;

    public TVShowsPage()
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
            var popularTask = tmdb.PopularTVAsync();
            var top10Task = tmdb.NetflixPakistanTop10TVAsync();
            var topRatedTask = tmdb.TopRatedTVAsync();
            var airingTask = tmdb.AiringTodayTVAsync();
            var onAirTask = tmdb.OnTheAirTVAsync();
            var curatedTask = tmdb.GetCuratedRowsAsync("tvshows");

            await Task.WhenAll(popularTask, top10Task, topRatedTask, airingTask, onAirTask, curatedTask);

            var popular = popularTask.Result?.Results ?? [];
            var top10 = top10Task.Result?.Results ?? [];
            var topRated = topRatedTask.Result?.Results ?? [];
            var airing = airingTask.Result?.Results ?? [];
            var onAir = onAirTask.Result?.Results ?? [];
            var curated = curatedTask.Result ?? [];

            var heroPool = popular.Where(m => !string.IsNullOrEmpty(m.BackdropPath)).Take(10).ToList();
            var hero = heroPool.Count > 0 ? heroPool[Random.Shared.Next(heroPool.Count)] : null;
            if (hero != null) { hero.MediaType = "tv"; ContentPageHelper.SetHero(_heroContainer!, hero); }

            ContentPageHelper.ClearContentRows(_contentStack!);

            ContentPageHelper.SetItemMediaType(popular, "tv");
            ContentPageHelper.AddRow(_contentStack!, "Popular TV Shows", popular);

            ContentPageHelper.SetItemMediaType(top10, "tv");
            ContentPageHelper.AddRow(_contentStack!, "Top 10 TV Series in Pakistan", ContentPageHelper.AddRanks(top10), isRanked: true);

            foreach (var row in curated)
                ContentPageHelper.AddRow(_contentStack!, row.Title, row.Items);

            ContentPageHelper.SetItemMediaType(topRated, "tv");
            ContentPageHelper.AddRow(_contentStack!, "Top Rated", topRated);

            ContentPageHelper.SetItemMediaType(airing, "tv");
            ContentPageHelper.AddRow(_contentStack!, "Airing Today", airing);

            ContentPageHelper.SetItemMediaType(onAir, "tv");
            ContentPageHelper.AddRow(_contentStack!, "On The Air", onAir);
        }
        catch (Exception ex)
        {
            MainWindow.Instance?.ShowToast($"Failed to load TV shows: {ex.Message}", "error");
        }
    }
}
