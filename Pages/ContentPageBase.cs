using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Velvet.Controls;
using Velvet.Helpers;
using Velvet.Models;
using Velvet.Services;

namespace Velvet.Pages;

/// <summary>
/// Helper methods shared by content pages (Home, Movies, TV, Anime).
/// Not a base class — just static utilities called from each page.
/// </summary>
public static class ContentPageHelper
{
    private const double HeroViewportRatio = 0.78;
    private const double HeroMinHeight = 500;

    public static (ScrollViewer RootScroll, StackPanel ContentStack, Grid HeroContainer) CreateLayout(Page page)
    {
        page.Background = (SolidColorBrush)Application.Current.Resources["VelvetBgPrimaryBrush"];
        page.FontFamily = (FontFamily)Application.Current.Resources["NetflixSans"];

        var rootScroll = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = (SolidColorBrush)Application.Current.Resources["VelvetBgPrimaryBrush"]
        };

        var contentStack = new StackPanel();

        var heroContainer = new Grid
        {
            MinHeight = HeroMinHeight,
            Background = (SolidColorBrush)Application.Current.Resources["VelvetBgPrimaryBrush"]
        };
        heroContainer.Children.Add(BuildHeroSkeleton());
        contentStack.Children.Add(heroContainer);

        rootScroll.Content = contentStack;
        rootScroll.SizeChanged += (_, e) => ApplyHeroHeight(heroContainer, e.NewSize.Height);
        page.Content = rootScroll;

        return (rootScroll, contentStack, heroContainer);
    }

    private static void ApplyHeroHeight(Grid heroContainer, double viewportHeight)
    {
        if (viewportHeight <= 0) return;
        heroContainer.Height = Math.Max(HeroMinHeight, viewportHeight * HeroViewportRatio);
    }

    public static void SetHero(Grid heroContainer, MediaItem item)
    {
        heroContainer.Children.Clear();
        heroContainer.Children.Add(UIBuilder.BuildHeroBanner(
            item,
            onPlay: i => MainWindow.Instance?.PlayItem(i),
            onInfo: i => MainWindow.Instance?.ShowDetail(i)
        ));
    }

    public static void AddRow(StackPanel contentStack, string title, IEnumerable<MediaItem>? items, bool isRanked = false)
    {
        if (items == null) return;
        var list = items.Where(i => !string.IsNullOrEmpty(i.PosterPath)).ToList();
        if (list.Count == 0) return;

        contentStack.Children.Add(UIBuilder.BuildMediaRow(
            title, list,
            onClick: item => MainWindow.Instance?.ShowDetail(item),
            isRanked: isRanked
        ));
    }

    public static void AddContinueWatchingRow(StackPanel contentStack)
    {
        var entries = MainWindow.Instance?.GetContinueWatching() ?? [];
        var row = UIBuilder.BuildContinueWatchingRow(entries, entry =>
        {
            var item = new MediaItem
            {
                Id = entry.Id,
                MediaType = entry.MediaType,
                Title = entry.Title,
                Name = entry.Name,
                PosterPath = entry.PosterPath,
                BackdropPath = entry.BackdropPath
            };
            MainWindow.Instance?.PlayItem(item);
        });
        if (row != null) contentStack.Children.Add(row);
    }

    public static void ShowLoadingRows(StackPanel contentStack, int count = 3)
    {
        for (var i = 0; i < count; i++)
        {
            var placeholder = new Grid
            {
                Margin = new Thickness(0, 0, 0, 28),
                Height = 332,
                Padding = new Thickness(16, 0, 16, 0)
            };
            placeholder.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            placeholder.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            var titleSkeleton = new SkeletonBlock
            {
                Width = 200, Height = 28,
                HorizontalAlignment = HorizontalAlignment.Left,
                Margin = new Thickness(0, 0, 0, 14)
            };
            placeholder.Children.Add(titleSkeleton);

            var cardsStack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
            Grid.SetRow(cardsStack, 1);
            for (var j = 0; j < 8; j++)
            {
                cardsStack.Children.Add(new SkeletonBlock
                {
                    Width = 185, Height = 278
                });
            }
            placeholder.Children.Add(cardsStack);
            contentStack.Children.Add(placeholder);
        }
    }

    private static Grid BuildHeroSkeleton()
    {
        var hero = new Grid { MinHeight = HeroMinHeight };
        hero.Children.Add(new SkeletonBlock
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            CornerRadius = new CornerRadius(0)
        });

        var content = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(16, 0, 0, 110),
            Width = 560,
            Spacing = 12
        };
        hero.SizeChanged += (_, e) =>
        {
            content.Padding = new Thickness(16, 0, 0, Math.Max(90, e.NewSize.Height * 0.18));
        };

        content.Children.Add(new SkeletonBlock { Width = 360, Height = 76, CornerRadius = new CornerRadius(6) });
        content.Children.Add(new SkeletonBlock { Width = 520, Height = 18, CornerRadius = new CornerRadius(4) });
        content.Children.Add(new SkeletonBlock { Width = 460, Height = 18, CornerRadius = new CornerRadius(4) });

        var meta = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        meta.Children.Add(new SkeletonBlock { Width = 62, Height = 16, CornerRadius = new CornerRadius(4) });
        meta.Children.Add(new SkeletonBlock { Width = 44, Height = 16, CornerRadius = new CornerRadius(4) });
        meta.Children.Add(new SkeletonBlock { Width = 70, Height = 20, CornerRadius = new CornerRadius(4) });
        content.Children.Add(meta);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(0, 6, 0, 0) };
        buttons.Children.Add(new SkeletonBlock { Width = 112, Height = 42, CornerRadius = new CornerRadius(6) });
        buttons.Children.Add(new SkeletonBlock { Width = 148, Height = 42, CornerRadius = new CornerRadius(6) });
        content.Children.Add(buttons);

        hero.Children.Add(content);
        return hero;
    }

    public static void ClearContentRows(StackPanel contentStack)
    {
        while (contentStack.Children.Count > 1)
            contentStack.Children.RemoveAt(1);
    }

    public static void SetItemMediaType(IEnumerable<MediaItem>? items, string type)
    {
        if (items == null) return;
        foreach (var item in items)
            item.MediaType = type;
    }

    public static List<MediaItem> AddRanks(IEnumerable<MediaItem>? items)
    {
        if (items == null) return [];
        var list = items.Where(i => !string.IsNullOrEmpty(i.PosterPath)).Take(10).ToList();
        for (var i = 0; i < list.Count; i++)
            list[i].Rank = i + 1;
        return list;
    }
}
