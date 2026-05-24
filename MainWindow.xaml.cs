using Microsoft.UI;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.Web.WebView2.Core;
using Velvet.Controls;
using Velvet.Models;
using Velvet.Pages;
using Velvet.Services;

namespace Velvet;

public sealed partial class MainWindow : Window
{
    public static MainWindow? Instance { get; private set; }
    public TmdbService Tmdb { get; } = new();

    private List<MediaItem> _myList = [];
    private List<ContinueWatchingEntry> _continueWatching = [];
    private AppSettings _settings = new();
    private MediaItem? _detailItem;
    private DispatcherTimer? _searchDebounce;
    private DispatcherTimer? _loadingTimer;
    private string _activeNavTag = "home";
    private bool _isSearchOpen;
    private bool _suppressSearchTextChanged;
    private int _detailRequestId;
    private bool _suppressSeasonChanged;

    public MainWindow()
    {
        Instance = this;
        InitializeComponent();

        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Standard;
        AppWindow.SetIcon("Assets/AppIcon.ico");

        // Set initial window size
        var displayArea = DisplayArea.Primary;
        AppWindow.Resize(new Windows.Graphics.SizeInt32(1400, 900));

        Closed += (_, _) => SaveAllDataSync();

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        // Load persisted data
        _myList = await LocalStorageService.LoadMyListAsync() ?? [];
        _continueWatching = await LocalStorageService.LoadContinueWatchingAsync() ?? [];
        _settings = await LocalStorageService.LoadSettingsAsync() ?? new AppSettings();

        NavigateTo("home");

        // Hide loading after a delay
        _loadingTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1500) };
        _loadingTimer.Tick += (_, _) =>
        {
            _loadingTimer?.Stop();
            LoadingOverlay.Visibility = Visibility.Collapsed;
        };
        _loadingTimer.Start();
        
        UpdateMenuStyle(_settings.MenuStyle);
    }

    public void UpdateMenuStyle(string style)
    {
        _settings.MenuStyle = style == "pill" ? "pill" : "classic";
        var isPill = _settings.MenuStyle == "pill";

        foreach (var button in NavButtons())
        {
            if (button.Content is StackPanel panel)
            {
                foreach (var icon in panel.Children.OfType<FontIcon>())
                    icon.Visibility = isPill ? Visibility.Collapsed : Visibility.Visible;
            }
        }

        NavButtonsPanel.Spacing = isPill ? 12 : 6;
        NavButtonsPanel.HorizontalAlignment = isPill ? HorizontalAlignment.Center : HorizontalAlignment.Left;
        Grid.SetColumnSpan(NavButtonsPanel, isPill ? 2 : 1);
        SearchBox.Width = isPill ? 220 : 260;

        ClassicMenuStyleButton.Background = _settings.MenuStyle == "classic"
            ? new SolidColorBrush(Windows.UI.Color.FromArgb(245, 255, 255, 255))
            : new SolidColorBrush(Windows.UI.Color.FromArgb(0, 255, 255, 255));
        ClassicMenuStyleButton.Foreground = _settings.MenuStyle == "classic"
            ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 17, 17, 17))
            : (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"];

        PillMenuStyleButton.Background = _settings.MenuStyle == "pill"
            ? new SolidColorBrush(Windows.UI.Color.FromArgb(245, 255, 255, 255))
            : new SolidColorBrush(Windows.UI.Color.FromArgb(0, 255, 255, 255));
        PillMenuStyleButton.Foreground = _settings.MenuStyle == "pill"
            ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 17, 17, 17))
            : (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"];

        RefreshNavButtonStyles();
    }

    private IEnumerable<Button> NavButtons()
    {
        yield return HomeNavButton;
        yield return MoviesNavButton;
        yield return TVNavButton;
        yield return AnimeNavButton;
        yield return MyListNavButton;
    }

    private void RefreshNavButtonStyles()
    {
        var isPill = _settings.MenuStyle == "pill";
        foreach (var button in NavButtons())
        {
            var selected = button.Tag?.ToString() == _activeNavTag;
            button.FontSize = isPill ? 12 : 13;
            button.FontWeight = selected ? Microsoft.UI.Text.FontWeights.Bold : Microsoft.UI.Text.FontWeights.Medium;
            button.CornerRadius = new CornerRadius(isPill ? 18 : 4);
            button.Padding = new Thickness(14, 0, 14, 0);
            button.Background = selected
                ? (isPill
                    ? new SolidColorBrush(Windows.UI.Color.FromArgb(245, 255, 255, 255))
                    : new SolidColorBrush(Windows.UI.Color.FromArgb(20, 255, 255, 255)))
                : new SolidColorBrush(Windows.UI.Color.FromArgb(0, 255, 255, 255));
            button.Foreground = selected && isPill
                ? new SolidColorBrush(Windows.UI.Color.FromArgb(255, 17, 17, 17))
                : new SolidColorBrush(Windows.UI.Color.FromArgb(selected ? (byte)255 : (byte)185, 255, 255, 255));
        }
    }

    // === NAVIGATION ===
    private void NavButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string tag)
            NavigateTo(tag);
    }

    private void NavigateTo(string tag)
    {
        Type? pageType = tag switch
        {
            "home" => typeof(HomePage),
            "movies" => typeof(MoviesPage),
            "tvshows" => typeof(TVShowsPage),
            "anime" => typeof(AnimePage),
            "mylist" => typeof(MyListPage),
            _ => null
        };

        if (pageType == null) return;

        _activeNavTag = tag;
        RefreshNavButtonStyles();
        if (NavFrame.CurrentSourcePageType != pageType)
            NavFrame.Navigate(pageType, null, new EntranceNavigationTransitionInfo());
    }

    private async void MenuStyleButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button button) return;
        var style = button.Tag?.ToString() ?? "classic";
        UpdateMenuStyle(style);
        await LocalStorageService.SaveSettingsAsync(_settings);
    }

    // === SEARCH ===
    private void SearchToggleButton_Click(object sender, RoutedEventArgs e)
    {
        if (_isSearchOpen)
            CollapseSearch(string.IsNullOrWhiteSpace(SearchBox.Text));
        else
            ExpandSearch();
    }

    private void ExpandSearch()
    {
        _isSearchOpen = true;
        SearchBox.Width = _settings.MenuStyle == "pill" ? 220 : 260;
        SearchBox.Visibility = Visibility.Visible;
        SearchBox.IsTabStop = true;
        SearchBox.Focus(FocusState.Programmatic);
    }

    private void CollapseSearch(bool clearQuery)
    {
        _isSearchOpen = false;
        SearchBox.Visibility = Visibility.Collapsed;
        SearchBox.IsTabStop = false;
        RootGrid.Focus(FocusState.Programmatic);
        if (clearQuery)
        {
            _suppressSearchTextChanged = true;
            SearchBox.Text = "";
            _suppressSearchTextChanged = false;
            _searchDebounce?.Stop();
        }
    }

    private void SearchBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
    {
        if (_suppressSearchTextChanged) return;
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
        _searchDebounce?.Stop();
        _searchDebounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _searchDebounce.Tick += async (_, _) =>
        {
            _searchDebounce?.Stop();
            var query = sender.Text.Trim();
            if (query.Length >= 2)
            {
                NavFrame.Navigate(typeof(SearchResultsPage), query, new EntranceNavigationTransitionInfo());
            }
        };
        _searchDebounce.Start();
    }

    private void SearchBox_QuerySubmitted(AutoSuggestBox sender, AutoSuggestBoxQuerySubmittedEventArgs args)
    {
        var query = args.QueryText?.Trim();
        if (!string.IsNullOrEmpty(query) && query.Length >= 2)
        {
            NavFrame.Navigate(typeof(SearchResultsPage), query, new EntranceNavigationTransitionInfo());
        }
    }

    // === DETAIL MODAL ===
    public async void ShowDetail(MediaItem item)
    {
        var requestId = ++_detailRequestId;
        _detailItem = item;
        DetailOverlay.Visibility = Visibility.Visible;
        DetailOverlay.Focus(FocusState.Programmatic);

        // Set loading state
        DetailSkeletonOverlay.Visibility = Visibility.Visible;
        DetailContent.Visibility = Visibility.Collapsed;
        DetailBackdrop.Source = null;
        DetailLogo.Source = null;
        DetailTitle.Text = "";
        DetailOverview.Text = "";
        DetailRating.Text = "";
        DetailYear.Text = "";
        DetailRuntime.Text = "";
        DetailInfo.Children.Clear();
        SeasonPickerPanel.Visibility = Visibility.Collapsed;
        SimilarPanel.Visibility = Visibility.Collapsed;
        DetailLogo.Visibility = Visibility.Collapsed;

        try
        {
            var type = item.MediaType ?? "movie";
            MovieDetails? details;

            if (type == "tv")
                details = await Tmdb.TVDetailsAsync(item.Id);
            else
                details = await Tmdb.MovieDetailsAsync(item.Id);

            if (requestId != _detailRequestId) return;
            if (details == null)
            {
                DetailContent.Visibility = Visibility.Visible;
                DetailSkeletonOverlay.Visibility = Visibility.Collapsed;
                return;
            }

            // Update the stored item with details
            _detailItem = new MediaItem
            {
                Id = details.Id,
                MediaType = type,
                Title = details.Title,
                Name = details.Name,
                Overview = details.Overview,
                PosterPath = details.PosterPath,
                BackdropPath = details.BackdropPath,
                VoteAverage = details.VoteAverage,
                ReleaseDate = details.ReleaseDate,
                FirstAirDate = details.FirstAirDate,
                Runtime = details.Runtime,
                NumberOfSeasons = details.NumberOfSeasons,
                ImdbId = details.ExternalIds?.ImdbId,
            };

            var backdropUrl = TmdbService.ResolveBackdrop(details.BackdropPath);
            var backdropLoadTask = SetImageSourceAndWaitAsync(DetailBackdrop, backdropUrl);

            var logoUrl = await Tmdb.GetTitleLogoAsync(details.Id, type);
            if (requestId != _detailRequestId) return;
            var logoLoadTask = SetImageSourceAndWaitAsync(DetailLogo, logoUrl);

            // Title
            DetailTitle.Text = details.Title ?? details.Name ?? "Untitled";
            if (!string.IsNullOrEmpty(logoUrl))
            {
                DetailLogo.Visibility = Visibility.Visible;
                DetailTitle.Visibility = Visibility.Collapsed;
            }
            else
            {
                DetailLogo.Visibility = Visibility.Collapsed;
                DetailTitle.Visibility = Visibility.Visible;
            }

            // Rating
            var rating = details.VoteAverage > 0 ? details.VoteAverage.ToString("F1") : "N/A";
            if (!string.IsNullOrEmpty(details.ExternalIds?.ImdbId))
            {
                var imdbRating = await Tmdb.GetImdbRatingAsync(details.ExternalIds.ImdbId, type);
                if (!string.IsNullOrEmpty(imdbRating)) rating = imdbRating;
            }
            DetailRating.Text = $"\u2605 {rating}";

            // Year
            var year = (details.ReleaseDate ?? details.FirstAirDate ?? "").Length >= 4
                ? (details.ReleaseDate ?? details.FirstAirDate)![..4] : "";
            DetailYear.Text = year;

            // Runtime
            if (details.Runtime > 0)
                DetailRuntime.Text = $"{details.Runtime / 60}h {details.Runtime % 60}m";
            else if (details.EpisodeRunTime?.Count > 0)
                DetailRuntime.Text = $"{details.EpisodeRunTime[0]} min/ep";
            else
                DetailRuntime.Text = "";

            // Type badge
            DetailTypeText.Text = type == "tv" ? "Series" : "Movie";

            // Overview
            DetailOverview.Text = details.Overview ?? "";

            // Detail rows
            DetailInfo.Children.Clear();
            var director = details.Credits?.Crew?.FirstOrDefault(c => c.Job == "Director");
            if (director != null) AddDetailRow("Director", director.Name);
            var cast = details.Credits?.Cast?.Take(6).Select(c => c.Name).ToList();
            if (cast?.Count > 0) AddDetailRow("Cast", string.Join(", ", cast));
            var genres = details.Genres?.Select(g => g.Name).ToList();
            if (genres?.Count > 0) AddDetailRow("Genres", string.Join(", ", genres));

            // My List button state
            UpdateDetailListButton();

            // Season picker
            if (type == "tv" && details.NumberOfSeasons > 0)
            {
                SeasonPickerPanel.Visibility = Visibility.Visible;
                _suppressSeasonChanged = true;
                SeasonSelector.Items.Clear();
                for (var i = 1; i <= details.NumberOfSeasons; i++)
                    SeasonSelector.Items.Add($"Season {i}");
                SeasonSelector.SelectedIndex = 0;
                _suppressSeasonChanged = false;
            }

            // Similar titles
            if (details.Similar?.Results?.Count > 0)
            {
                SimilarPanel.Visibility = Visibility.Visible;
                SimilarGrid.Items.Clear();
                foreach (var similar in details.Similar.Results.Where(s => !string.IsNullOrEmpty(s.PosterPath)).Take(6))
                {
                    similar.MediaType = type;
                    SimilarGrid.Items.Add(Helpers.UIBuilder.BuildMediaCard(
                        similar,
                        clicked => ShowDetail(clicked),
                        width: 120,
                        height: 180));
                }
            }

            if (type == "tv" && details.NumberOfSeasons > 0)
                await LoadEpisodesAsync(details.Id, 1);

            await Task.WhenAll(backdropLoadTask, logoLoadTask);
            if (requestId != _detailRequestId) return;

            DetailContent.Visibility = Visibility.Visible;
            DetailSkeletonOverlay.Visibility = Visibility.Collapsed;
        }
        catch (Exception ex)
        {
            if (requestId != _detailRequestId) return;
            DetailContent.Visibility = Visibility.Visible;
            DetailSkeletonOverlay.Visibility = Visibility.Collapsed;
            ShowToast($"Failed to load details: {ex.Message}", "error");
        }
    }

    private void AddDetailRow(string label, string? value)
    {
        if (string.IsNullOrEmpty(value)) return;
        var sp = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        sp.Children.Add(new TextBlock
        {
            Text = $"{label}:",
            FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
            Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"],
            FontSize = 13
        });
        sp.Children.Add(new TextBlock
        {
            Text = value,
            Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextPrimaryBrush"],
            FontSize = 13,
            TextWrapping = TextWrapping.Wrap
        });
        DetailInfo.Children.Add(sp);
    }

    private static async Task SetImageSourceAndWaitAsync(Image image, string? url)
    {
        if (string.IsNullOrEmpty(url))
        {
            image.Source = null;
            return;
        }

        var tcs = new TaskCompletionSource();
        var bitmap = new BitmapImage();

        void Cleanup()
        {
            bitmap.ImageOpened -= Opened;
            bitmap.ImageFailed -= Failed;
        }

        void Opened(object? sender, RoutedEventArgs e)
        {
            Cleanup();
            tcs.TrySetResult();
        }

        void Failed(object? sender, ExceptionRoutedEventArgs e)
        {
            Cleanup();
            tcs.TrySetResult();
        }

        bitmap.ImageOpened += Opened;
        bitmap.ImageFailed += Failed;
        image.Source = bitmap;
        bitmap.UriSource = new Uri(url);
        await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(8)));
        Cleanup();
    }

    private void UpdateDetailListButton()
    {
        if (_detailItem == null) return;
        var isInList = _myList.Any(m => m.Id == _detailItem.Id && m.MediaType == _detailItem.MediaType);
        DetailListIcon.Glyph = isInList ? "\uE735" : "\uE728";
        DetailListText.Text = isInList ? "Listed" : "My List";
    }

    private void DetailClose_Click(object sender, RoutedEventArgs e)
    {
        _detailRequestId++;
        DetailOverlay.Visibility = Visibility.Collapsed;
        DetailSkeletonOverlay.Visibility = Visibility.Collapsed;
        DetailContent.Visibility = Visibility.Visible;
        _detailItem = null;
    }

    private void DetailOverlay_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        DetailClose_Click(this, new RoutedEventArgs());
        e.Handled = true;
    }

    private void DetailPanel_PointerPressed(object sender, PointerRoutedEventArgs e)
    {
        e.Handled = true;
    }

    private void RootGrid_KeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        if (e.Key == Windows.System.VirtualKey.Escape)
        {
            if (PlayerOverlay.Visibility == Visibility.Visible)
            {
                PlayerBack_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (DetailOverlay.Visibility == Visibility.Visible)
            {
                DetailClose_Click(this, new RoutedEventArgs());
                e.Handled = true;
            }
            else if (_isSearchOpen)
            {
                CollapseSearch(string.IsNullOrWhiteSpace(SearchBox.Text));
                e.Handled = true;
            }
        }
    }

    private void DetailPlay_Click(object sender, RoutedEventArgs e)
    {
        if (_detailItem == null) return;
        PlayItem(_detailItem);
    }

    private void DetailList_Click(object sender, RoutedEventArgs e)
    {
        if (_detailItem == null) return;
        ToggleMyList(_detailItem);
        UpdateDetailListButton();
    }

    private async void SeasonSelector_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressSeasonChanged) return;
        if (_detailItem == null || SeasonSelector.SelectedIndex < 0) return;
        var seasonNum = SeasonSelector.SelectedIndex + 1;
        await LoadEpisodesAsync(_detailItem.Id, seasonNum);
    }

    private async Task LoadEpisodesAsync(int tvId, int seasonNum)
    {
        EpisodesList.Children.Clear();
        EpisodesList.Children.Add(new TextBlock
        {
            Text = "Loading episodes...",
            Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"],
            Margin = new Thickness(0, 8, 0, 8)
        });

        try
        {
            var season = await Tmdb.TVSeasonAsync(tvId, seasonNum);
            EpisodesList.Children.Clear();

            if (season?.Episodes == null) return;

            foreach (var ep in season.Episodes)
            {
                var epGrid = new HandGrid
                {
                    Padding = new Thickness(12),
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(Windows.UI.Color.FromArgb(10, 255, 255, 255)),
                    Margin = new Thickness(0, 0, 0, 4),
                    ColumnDefinitions =
                    {
                        new ColumnDefinition { Width = new GridLength(36) },
                        new ColumnDefinition { Width = new GridLength(140) },
                        new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
                    },
                    Tag = new { Season = seasonNum, Episode = ep.EpisodeNumber, Meta = ep }
                };

                // Episode number
                epGrid.Children.Add(new TextBlock
                {
                    Text = ep.EpisodeNumber.ToString(),
                    FontSize = 20, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextMutedBrush"],
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center
                });

                // Thumbnail
                var thumbGrid = new Grid
                {
                    Width = 128, Height = 72, CornerRadius = new CornerRadius(6),
                    Background = (SolidColorBrush)Application.Current.Resources["VelvetBgCardBrush"],
                    Margin = new Thickness(8, 0, 0, 0)
                };
                if (!string.IsNullOrEmpty(ep.StillPath))
                {
                    thumbGrid.Children.Add(new Image
                    {
                        Source = new BitmapImage(new Uri(TmdbService.Still(ep.StillPath))),
                        Stretch = Stretch.UniformToFill
                    });
                }
                Grid.SetColumn(thumbGrid, 1);
                epGrid.Children.Add(thumbGrid);

                // Info
                var infoPanel = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                infoPanel.Children.Add(new TextBlock
                {
                    Text = ep.Name ?? $"Episode {ep.EpisodeNumber}",
                    FontSize = 14, FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                    Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextPrimaryBrush"],
                    TextTrimming = TextTrimming.CharacterEllipsis
                });
                if (!string.IsNullOrEmpty(ep.Overview))
                {
                    infoPanel.Children.Add(new TextBlock
                    {
                        Text = ep.Overview,
                        FontSize = 12, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis,
                        Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"],
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 2, 0, 0)
                    });
                }
                Grid.SetColumn(infoPanel, 2);
                epGrid.Children.Add(infoPanel);

                // Click to play
                epGrid.PointerPressed += (_, _) =>
                {
                    if (_detailItem == null) return;
                    var title = $"{_detailItem.DisplayTitle} - S{seasonNum}E{ep.EpisodeNumber}";
                    PlayTV(_detailItem, seasonNum, ep.EpisodeNumber, title);
                };
                epGrid.PointerEntered += (s, _) => ((Grid)s).Background = new SolidColorBrush(Windows.UI.Color.FromArgb(20, 255, 255, 255));
                epGrid.PointerExited += (s, _) => ((Grid)s).Background = new SolidColorBrush(Windows.UI.Color.FromArgb(10, 255, 255, 255));

                EpisodesList.Children.Add(epGrid);
            }
        }
        catch
        {
            EpisodesList.Children.Clear();
            EpisodesList.Children.Add(new TextBlock
            {
                Text = "Failed to load episodes.",
                Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"]
            });
        }
    }

    // === PLAYER ===
    public void PlayItem(MediaItem item)
    {
        var type = item.MediaType ?? "movie";
        if (type == "tv")
        {
            var entry = _continueWatching.FirstOrDefault(c => c.Key == $"tv-{item.Id}");
            var season = entry?.Season ?? 1;
            var episode = entry?.Episode ?? 1;
            PlayTV(item, season, episode, $"{item.DisplayTitle} - S{season}E{episode}");
        }
        else
        {
            var entry = _continueWatching.FirstOrDefault(c => c.Key == $"movie-{item.Id}");
            var startTime = entry?.ProgressSeconds ?? 0;
            var url = TmdbService.GetMovieEmbed(item.Id, startTime);
            OpenPlayer(url, item.DisplayTitle);
        }
    }

    public void PlayTV(MediaItem item, int season, int episode, string title)
    {
        var entry = _continueWatching.FirstOrDefault(c => c.Key == $"tv-{item.Id}");
        double startTime = 0;
        if (entry?.Season == season && entry?.Episode == episode)
            startTime = entry.ProgressSeconds;
        var url = TmdbService.GetTVEmbed(item.Id, season, episode, startTime);
        OpenPlayer(url, title);
    }

    private async void OpenPlayer(string url, string title)
    {
        DetailOverlay.Visibility = Visibility.Collapsed;
        PlayerOverlay.Visibility = Visibility.Visible;
        PlayerTitle.Text = title;

        try
        {
            await PlayerWebView.EnsureCoreWebView2Async();
            PlayerWebView.CoreWebView2.Navigate(url);
        }
        catch (Exception ex)
        {
            ShowToast($"Failed to open player: {ex.Message}", "error");
        }
    }

    private void PlayerBack_Click(object sender, RoutedEventArgs e)
    {
        PlayerOverlay.Visibility = Visibility.Collapsed;
        try
        {
            PlayerWebView.CoreWebView2?.Navigate("about:blank");
        }
        catch { }
    }

    // === MY LIST ===
    public void ToggleMyList(MediaItem item)
    {
        var idx = _myList.FindIndex(m => m.Id == item.Id && m.MediaType == item.MediaType);
        if (idx >= 0)
        {
            _myList.RemoveAt(idx);
            ShowToast($"Removed \"{item.DisplayTitle}\" from your list", "info");
        }
        else
        {
            _myList.Add(new MediaItem
            {
                Id = item.Id, Title = item.Title, Name = item.Name,
                PosterPath = item.PosterPath, BackdropPath = item.BackdropPath,
                VoteAverage = item.VoteAverage, ReleaseDate = item.ReleaseDate,
                FirstAirDate = item.FirstAirDate, Overview = item.Overview,
                MediaType = item.MediaType
            });
            ShowToast($"Added \"{item.DisplayTitle}\" to your list", "success");
        }
        _ = LocalStorageService.SaveMyListAsync(_myList);

        // Refresh My List page if visible
        if (NavFrame.Content is MyListPage myListPage)
            myListPage.Refresh();
    }

    public bool IsInMyList(int itemId) => _myList.Any(m => m.Id == itemId);
    public List<MediaItem> GetMyList() => _myList;
    public List<ContinueWatchingEntry> GetContinueWatching() => _continueWatching;

    // === TOAST ===
    public void ShowToast(string message, string type = "info")
    {
        var toast = new Border
        {
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(16, 10, 16, 10),
            MinWidth = 260,
            MaxWidth = 400,
            Background = type switch
            {
                "success" => new SolidColorBrush(Windows.UI.Color.FromArgb(230, 30, 70, 50)),
                "error" => new SolidColorBrush(Windows.UI.Color.FromArgb(230, 100, 20, 20)),
                _ => new SolidColorBrush(Windows.UI.Color.FromArgb(230, 30, 30, 40))
            },
            BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(30, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            HorizontalAlignment = HorizontalAlignment.Right,
            Child = new TextBlock
            {
                Text = message,
                Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(230, 255, 255, 255)),
                FontSize = 13,
                TextWrapping = TextWrapping.Wrap
            }
        };

        ToastContainer.Children.Add(toast);

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            ToastContainer.Children.Remove(toast);
        };
        timer.Start();
    }

    private void SaveAllDataSync()
    {
        try
        {
            LocalStorageService.SaveMyListAsync(_myList).Wait(1000);
            LocalStorageService.SaveContinueWatchingAsync(_continueWatching).Wait(1000);
            LocalStorageService.SaveSettingsAsync(_settings).Wait(1000);
        }
        catch { }
    }
}
