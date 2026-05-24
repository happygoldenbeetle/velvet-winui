using Microsoft.UI.Composition;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Hosting;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media.Imaging;
using Microsoft.UI.Xaml.Shapes;
using Velvet.Controls;
using Velvet.Models;
using Velvet.Services;

namespace Velvet.Helpers;

/// <summary>
/// Builds native WinUI controls matching the Netflix-style UI from the original Electron app.
/// </summary>
public static class UIBuilder
{
    private static FontFamily Font(string key) => (FontFamily)Application.Current.Resources[key];

    private static void EnableHoverTranslation(UIElement element, TimeSpan? duration = null)
    {
        var visual = ElementCompositionPreview.GetElementVisual(element);
        var compositor = visual.Compositor;
        var animation = compositor.CreateVector3KeyFrameAnimation();
        animation.Target = "Translation";
        animation.InsertExpressionKeyFrame(1f, "this.FinalValue");
        animation.Duration = duration ?? TimeSpan.FromMilliseconds(240);

        var animations = compositor.CreateImplicitAnimationCollection();
        animations["Translation"] = animation;
        visual.ImplicitAnimations = animations;
    }

    private static void ForwardWheelToVerticalParent(UIElement source, DependencyObject row)
    {
        source.AddHandler(UIElement.PointerWheelChangedEvent, new PointerEventHandler((_, e) =>
        {
            var delta = e.GetCurrentPoint(null).Properties.MouseWheelDelta;
            var parent = VisualTreeHelper.GetParent(row);
            while (parent != null)
            {
                if (parent is ScrollViewer { VerticalScrollMode: not ScrollMode.Disabled } sv)
                {
                    e.Handled = true;
                    sv.ChangeView(null, Math.Max(0, sv.VerticalOffset - delta), null);
                    return;
                }
                parent = VisualTreeHelper.GetParent(parent);
            }
        }), true);
    }

    private static HandButton BuildRowArrow(string glyph, string automationName)
    {
        return new HandButton
        {
            Width = 44,
            Height = 76,
            CornerRadius = new CornerRadius(4),
            BorderThickness = new Thickness(0),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(148, 20, 20, 20)),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            VerticalAlignment = VerticalAlignment.Center,
            Content = new FontIcon
            {
                Glyph = glyph,
                FontSize = 22
            },
            IsTabStop = true
        };
    }

    private static void ScrollRowByPage(ScrollViewer scrollViewer, double direction)
    {
        var step = Math.Max(260, scrollViewer.ActualWidth * 0.78);
        var target = Math.Max(0, scrollViewer.HorizontalOffset + step * direction);
        scrollViewer.ChangeView(target, null, null);
    }

    private static Grid BuildHorizontalRowFrame(ScrollViewer scrollViewer)
    {
        var frame = new Grid
        {
            Clip = new RectangleGeometry()
        };
        frame.SizeChanged += (_, e) =>
        {
            frame.Clip = new RectangleGeometry
            {
                Rect = new Windows.Foundation.Rect(0, 0, e.NewSize.Width, e.NewSize.Height)
            };
        };

        frame.Children.Add(scrollViewer);

        var leftArrow = BuildRowArrow("\uE72B", "Scroll row left");
        leftArrow.HorizontalAlignment = HorizontalAlignment.Left;
        leftArrow.Margin = new Thickness(8, 0, 0, 0);
        leftArrow.Click += (_, _) => ScrollRowByPage(scrollViewer, -1);
        frame.Children.Add(leftArrow);

        var rightArrow = BuildRowArrow("\uE72A", "Scroll row right");
        rightArrow.HorizontalAlignment = HorizontalAlignment.Right;
        rightArrow.Margin = new Thickness(0, 0, 8, 0);
        rightArrow.Click += (_, _) => ScrollRowByPage(scrollViewer, 1);
        frame.Children.Add(rightArrow);

        return frame;
    }

    // === HERO BANNER ===
    public static Grid BuildHeroBanner(MediaItem item, Action<MediaItem> onPlay, Action<MediaItem> onInfo)
    {
        var hero = new Grid
        {
            MinHeight = 500,
            Margin = new Thickness(0, 0, 0, 0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch
        };

        // Backdrop image
        var backdrop = new Image
        {
            Stretch = Stretch.UniformToFill,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Top
        };
        var backdropUrl = TmdbService.ResolveBackdrop(item.BackdropPath);
        if (!string.IsNullOrEmpty(backdropUrl))
            backdrop.Source = new BitmapImage(new Uri(backdropUrl));
        hero.Children.Add(backdrop);

        // TOP fade — matches the original .hero::before
        // Gradient from dark at top center, fading to transparent
        var topFade = new Rectangle
        {
            VerticalAlignment = VerticalAlignment.Top,
            Height = 210,
            Margin = new Thickness(0, -72, 0, 0),
            Fill = new LinearGradientBrush
            {
                StartPoint = new Windows.Foundation.Point(0, 0),
                EndPoint = new Windows.Foundation.Point(0, 1),
                GradientStops =
                {
                    new GradientStop { Color = Windows.UI.Color.FromArgb(0, 10, 10, 15), Offset = 0 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(97, 10, 10, 15), Offset = 0.34 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(46, 10, 10, 15), Offset = 0.64 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(0, 10, 10, 15), Offset = 1.0 }
                }
            }
        };
        hero.Children.Add(topFade);

        // BOTTOM gradient — matches the original .hero-gradient
        // Strong fade from solid bg at bottom up to mostly transparent at top
        var bottomGradient = new Rectangle
        {
            Fill = new LinearGradientBrush
            {
                StartPoint = new Windows.Foundation.Point(0, 1),
                EndPoint = new Windows.Foundation.Point(0, 0),
                GradientStops =
                {
                    new GradientStop { Color = Windows.UI.Color.FromArgb(255, 20, 20, 20), Offset = 0 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(178, 10, 10, 15), Offset = 0.25 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(38, 10, 10, 15), Offset = 0.55 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(20, 10, 10, 15), Offset = 1.0 }
                }
            }
        };
        hero.Children.Add(bottomGradient);

        // Side vignette — subtle left-to-right gradient for cinematic depth
        var sideVignette = new Rectangle
        {
            Fill = new LinearGradientBrush
            {
                StartPoint = new Windows.Foundation.Point(0, 0),
                EndPoint = new Windows.Foundation.Point(1, 0),
                GradientStops =
                {
                    new GradientStop { Color = Windows.UI.Color.FromArgb(90, 10, 10, 15), Offset = 0 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(0, 10, 10, 15), Offset = 0.5 }
                }
            }
        };
        hero.Children.Add(sideVignette);

        // Content overlay — positioned at bottom like .hero-content { bottom: 18% }
        var content = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            HorizontalAlignment = HorizontalAlignment.Left,
            Padding = new Thickness(16, 0, 0, 110),
            MaxWidth = 560,
            Spacing = 0
        };
        hero.SizeChanged += (_, e) =>
        {
            content.Padding = new Thickness(16, 0, 0, Math.Max(90, e.NewSize.Height * 0.18));
        };

        // Title/Logo container — min-height: 150px to match .hero-title-block
        var titleBlock = new Grid
        {
            MinHeight = 150,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(0, 0, 0, 14)
        };

        // Text title (shown initially, hidden when logo loads)
        var titleText = new TextBlock
        {
            Text = item.DisplayTitle,
            FontSize = 70,
            FontWeight = Microsoft.UI.Text.FontWeights.Black,
            FontFamily = Font("NetflixSansBlack"),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            TextWrapping = TextWrapping.Wrap,
            MaxLines = 2,
            VerticalAlignment = VerticalAlignment.Bottom
        };
        titleBlock.Children.Add(titleText);

        // Logo image (hidden initially, shown when loaded)
        var logoImage = new Image
        {
            MaxWidth = 440,
            MaxHeight = 160,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Stretch = Stretch.Uniform,
            Visibility = Visibility.Collapsed
        };
        titleBlock.Children.Add(logoImage);

        content.Children.Add(titleBlock);

        // Async logo load
        _ = Task.Run(async () =>
        {
            try
            {
                var tmdb = MainWindow.Instance?.Tmdb;
                if (tmdb == null) return;
                var type = item.MediaType ?? "movie";
                var logoUrl = await tmdb.GetTitleLogoAsync(item.Id, type);
                if (!string.IsNullOrEmpty(logoUrl))
                {
                    hero.DispatcherQueue.TryEnqueue(() =>
                    {
                        logoImage.Source = new BitmapImage(new Uri(logoUrl));
                        logoImage.Visibility = Visibility.Visible;
                        titleText.Visibility = Visibility.Collapsed;
                    });
                }
            }
            catch { /* Logo is optional */ }
        });

        // Overview
        if (!string.IsNullOrEmpty(item.Overview))
        {
            content.Children.Add(new TextBlock
            {
                Text = item.Overview,
                FontSize = 18,
                LineHeight = 24,
                FontFamily = Font("NetflixSansRegular"),
                Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(210, 255, 255, 255)),
                TextWrapping = TextWrapping.Wrap,
                MaxLines = 3,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 0, 14)
            });
        }

        // Meta row
        var meta = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Margin = new Thickness(0, 0, 0, 22) };
        if (item.VoteAverage > 0)
        {
            meta.Children.Add(new TextBlock
            {
                Text = $"\u2605 {item.DisplayRating}",
                FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                Foreground = (SolidColorBrush)Application.Current.Resources["VelvetImdbYellowBrush"],
                FontSize = 14,
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        if (!string.IsNullOrEmpty(item.Year))
        {
            meta.Children.Add(new TextBlock
            {
                Text = item.Year,
                Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"],
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            });
        }
        meta.Children.Add(new Border
        {
            BorderBrush = new SolidColorBrush(Windows.UI.Color.FromArgb(110, 255, 255, 255)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(4),
            Padding = new Thickness(8, 2, 8, 2),
            Child = new TextBlock
            {
                Text = item.TypeLabel,
                FontSize = 11,
                FontWeight = Microsoft.UI.Text.FontWeights.SemiBold,
                Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255))
            }
        });
        content.Children.Add(meta);

        // Action buttons
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };

        var playBtn = new HandButton
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 17, 17, 17)),
            CornerRadius = new CornerRadius(6),
            Height = 42,
            MinHeight = 42,
            Padding = new Thickness(28, 0, 28, 0),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    new FontIcon { Glyph = "\uE768", FontSize = 18, Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 17, 17, 17)) },
                    new TextBlock { Text = "Play", FontFamily = Font("NetflixSansBold"), FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }
                }
            }
        };
        playBtn.Click += (_, _) => onPlay(item);
        buttons.Children.Add(playBtn);

        var infoBtn = new HandButton
        {
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(150, 109, 109, 110)),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            CornerRadius = new CornerRadius(6),
            Height = 42,
            MinHeight = 42,
            Padding = new Thickness(28, 0, 28, 0),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children =
                {
                    new FontIcon { Glyph = "\uE946", FontSize = 16 },
                    new TextBlock { Text = "More Info", FontFamily = Font("NetflixSansBold"), FontWeight = Microsoft.UI.Text.FontWeights.Bold, VerticalAlignment = VerticalAlignment.Center }
                }
            }
        };
        infoBtn.Click += (_, _) => onInfo(item);
        buttons.Children.Add(infoBtn);

        content.Children.Add(buttons);
        hero.Children.Add(content);

        return hero;
    }

    // === CONTENT ROW ===
    public static Grid BuildMediaRow(string title, IEnumerable<MediaItem> items, Action<MediaItem> onClick, bool isRanked = false)
    {
        var row = new Grid { Margin = new Thickness(0, 0, 0, 28) };
        row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        // Row title
        var titleBlock = new TextBlock
        {
            Text = title,
            FontSize = 36,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            FontFamily = Font("NetflixSansBold"),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            Margin = new Thickness(16, 0, 0, 10)
        };
        row.Children.Add(titleBlock);

        var scrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Disabled,
            VerticalScrollMode = ScrollMode.Disabled,
            ZoomMode = ZoomMode.Disabled,
            Padding = new Thickness(16, 28, 16, 44),
            Margin = new Thickness(0, -28, 0, -32),
            ManipulationMode = ManipulationModes.None
        };
        ForwardWheelToVerticalParent(scrollViewer, row);

        var stack = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = isRanked ? 12 : 8
        };
        ForwardWheelToVerticalParent(stack, row);

        int rank = 1;
        foreach (var item in items)
        {
            if (isRanked)
            {
                stack.Children.Add(BuildRankedCard(item, rank, onClick));
                rank++;
            }
            else
            {
                stack.Children.Add(BuildMediaCard(item, onClick));
            }
        }

        scrollViewer.Content = stack;
        var frame = BuildHorizontalRowFrame(scrollViewer);
        ForwardWheelToVerticalParent(frame, row);
        Grid.SetRow(frame, 1);
        row.Children.Add(frame);

        return row;
    }

    // === MEDIA CARD ===
    public static Grid BuildMediaCard(MediaItem item, Action<MediaItem> onClick, double width = 185, double height = 278)
    {
        var container = new HandGrid
        {
            Width = width,
            Height = height + 18,
            Padding = new Thickness(0, 8, 0, 10),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(0, 0, 0, 0)),
            Tag = item
        };
        ForwardWheelToVerticalParent(container, container);

        var card = new Border
        {
            Width = width,
            Height = height,
            CornerRadius = new CornerRadius(4),
            Background = (SolidColorBrush)Application.Current.Resources["VelvetBgCardBrush"],
            VerticalAlignment = VerticalAlignment.Center
        };
        EnableHoverTranslation(card);

        var img = new Image
        {
            Stretch = Stretch.UniformToFill,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        var posterUrl = TmdbService.ResolvePoster(item.PosterPath);
        if (!string.IsNullOrEmpty(posterUrl))
            img.Source = new BitmapImage(new Uri(posterUrl));
        card.Child = img;
        container.Children.Add(card);

        container.PointerEntered += (_, _) =>
        {
            card.Translation = new System.Numerics.Vector3(0, -6, 32);
            card.Shadow = new ThemeShadow();
        };
        container.PointerExited += (_, _) =>
        {
            card.Translation = new System.Numerics.Vector3(0, 0, 0);
            card.Shadow = null;
        };

        container.Tapped += (_, e) =>
        {
            e.Handled = true;
            onClick(item);
        };

        return container;
    }

    // === RANKED CARD ===
    public static Grid BuildRankedCard(MediaItem item, int rank, Action<MediaItem> onClick)
    {
        var cardWidth = rank == 10 ? 318.0 : 246.0;
        var container = new HandGrid
        {
            Width = cardWidth,
            Height = 232,
            Tag = item
        };
        EnableHoverTranslation(container);
        ForwardWheelToVerticalParent(container, container);

        var rankContainer = new Grid
        {
            Height = 170,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(-2, 0, 0, -4)
        };

        var charSpacing = rank == 10 ? -220 : -100;
        
        // Stroke outline by rendering text slightly offset in 8 directions
        for (int x = -4; x <= 4; x += 4)
        {
            for (int y = -4; y <= 4; y += 4)
            {
                if (x == 0 && y == 0) continue;
                rankContainer.Children.Add(new TextBlock
                {
                    Text = rank.ToString(),
                    FontSize = 196,
                    FontWeight = Microsoft.UI.Text.FontWeights.Black,
                    Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 89, 89, 89)),
                    CharacterSpacing = charSpacing,
                    FontFamily = new FontFamily("Arial Black"),
                    Margin = new Thickness(x, y, -x, -y),
                    LineHeight = 168,
                    VerticalAlignment = VerticalAlignment.Bottom
                });
            }
        }

        // Inner text (transparent black effect like CSS)
        rankContainer.Children.Add(new TextBlock
        {
            Text = rank.ToString(),
            FontSize = 196,
            FontWeight = Microsoft.UI.Text.FontWeights.Black,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 20, 20, 20)),
            CharacterSpacing = charSpacing,
            FontFamily = new FontFamily("Arial Black"),
            LineHeight = 168,
            VerticalAlignment = VerticalAlignment.Bottom
        });

        container.Children.Add(rankContainer);

        // Poster
        var posterLeft = rank == 10 ? 162.0 : 86.0;
        var posterGrid = new Grid
        {
            Width = 148,
            CornerRadius = new CornerRadius(4),
            Background = (SolidColorBrush)Application.Current.Resources["VelvetBgCardBrush"],
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Bottom,
            Margin = new Thickness(posterLeft, 0, 0, 0),
            Height = 222
        };
        EnableHoverTranslation(posterGrid);

        var posterClip = new Grid
        {
            CornerRadius = new CornerRadius(4)
        };
        var img = new Image
        {
            Stretch = Stretch.UniformToFill
        };
        var posterUrl = TmdbService.ResolvePoster(item.PosterPath);
        if (!string.IsNullOrEmpty(posterUrl))
            img.Source = new BitmapImage(new Uri(posterUrl));
        posterClip.Children.Add(img);
        posterGrid.Children.Add(posterClip);
        posterGrid.Clip = new RectangleGeometry
        {
            Rect = new Windows.Foundation.Rect(0, 0, 148, 222)
        };

        container.Children.Add(posterGrid);

        // Hover
        container.PointerEntered += (s, _) =>
        {
            ((Grid)s).Translation = new System.Numerics.Vector3(0, -6, 0);
            posterGrid.Shadow = new ThemeShadow();
            posterGrid.Translation = new System.Numerics.Vector3(0, 0, 32);
        };
        container.PointerExited += (s, _) =>
        {
            ((Grid)s).Translation = new System.Numerics.Vector3(0, 0, 0);
            posterGrid.Shadow = null;
            posterGrid.Translation = new System.Numerics.Vector3(0, 0, 0);
        };

        container.Tapped += (_, e) =>
        {
            e.Handled = true;
            onClick(item);
        };

        return container;
    }

    // === CONTINUE WATCHING CARD ===
    public static Grid BuildContinueCard(ContinueWatchingEntry entry, Action<ContinueWatchingEntry> onClick)
    {
        var card = new HandGrid
        {
            Width = 185,
            Height = 296,
            CornerRadius = new CornerRadius(4),
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 24, 24, 24)),
            Tag = entry
        };
        EnableHoverTranslation(card);
        ForwardWheelToVerticalParent(card, card);

        // Poster image
        var img = new Image { Stretch = Stretch.UniformToFill };
        var posterUrl = TmdbService.ResolvePoster(entry.PosterPath);
        if (!string.IsNullOrEmpty(posterUrl))
            img.Source = new BitmapImage(new Uri(posterUrl));
        card.Children.Add(img);
        card.Clip = new RectangleGeometry
        {
            Rect = new Windows.Foundation.Rect(0, 0, 185, 296)
        };

        // Meta label at bottom
        var metaPanel = new Grid
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            Height = 44,
            Padding = new Thickness(8, 0, 8, 6)
        };
        metaPanel.Children.Add(new Rectangle
        {
            Fill = new LinearGradientBrush
            {
                StartPoint = new Windows.Foundation.Point(0, 0),
                EndPoint = new Windows.Foundation.Point(0, 1),
                GradientStops =
                {
                    new GradientStop { Color = Windows.UI.Color.FromArgb(0, 0, 0, 0), Offset = 0 },
                    new GradientStop { Color = Windows.UI.Color.FromArgb(200, 0, 0, 0), Offset = 1 }
                }
            }
        });
        metaPanel.Children.Add(new TextBlock
        {
            Text = entry.MetaLabel,
            FontSize = 10,
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(180, 255, 255, 255)),
            VerticalAlignment = VerticalAlignment.Bottom,
            TextTrimming = TextTrimming.CharacterEllipsis
        });
        card.Children.Add(metaPanel);

        // Progress bar
        var progressBar = new Grid
        {
            VerticalAlignment = VerticalAlignment.Bottom,
            Height = 4,
            Background = new SolidColorBrush(Windows.UI.Color.FromArgb(70, 255, 255, 255))
        };
        var progressFill = new Rectangle
        {
            Fill = (SolidColorBrush)Application.Current.Resources["VelvetAccentBrush"],
            HorizontalAlignment = HorizontalAlignment.Left,
            Width = 185 * (entry.ProgressPercent / 100.0)
        };
        progressBar.Children.Add(progressFill);
        card.Children.Add(progressBar);

        // Hover
        card.PointerEntered += (s, _) =>
        {
            var g = (Grid)s;
            g.Translation = new System.Numerics.Vector3(0, -6, 32);
            g.Shadow = new ThemeShadow();
        };
        card.PointerExited += (s, _) =>
        {
            var g = (Grid)s;
            g.Translation = new System.Numerics.Vector3(0, 0, 0);
            g.Shadow = null;
        };
        card.Tapped += (_, e) =>
        {
            e.Handled = true;
            onClick(entry);
        };

        return card;
    }

    // === CONTINUE WATCHING ROW ===
    public static Grid? BuildContinueWatchingRow(List<ContinueWatchingEntry> entries, Action<ContinueWatchingEntry> onClick)
    {
        if (entries.Count == 0) return null;

        var sorted = entries.OrderByDescending(e => e.UpdatedAt).Take(20).ToList();

        var row = new Grid { Margin = new Thickness(0, 0, 0, 28) };
        row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        row.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        row.Children.Add(new TextBlock
        {
            Text = "Continue Watching",
            FontSize = 36,
            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
            FontFamily = Font("NetflixSansBold"),
            Foreground = new SolidColorBrush(Windows.UI.Color.FromArgb(255, 255, 255, 255)),
            Margin = new Thickness(16, 0, 0, 10)
        });

        var scrollViewer = new ScrollViewer
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility = ScrollBarVisibility.Disabled,
            HorizontalScrollMode = ScrollMode.Disabled,
            VerticalScrollMode = ScrollMode.Disabled,
            ZoomMode = ZoomMode.Disabled,
            Padding = new Thickness(16, 28, 16, 44),
            Margin = new Thickness(0, -28, 0, -32),
            ManipulationMode = ManipulationModes.None
        };
        ForwardWheelToVerticalParent(scrollViewer, row);

        var stack = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        ForwardWheelToVerticalParent(stack, row);
        foreach (var entry in sorted)
            stack.Children.Add(BuildContinueCard(entry, onClick));

        scrollViewer.Content = stack;
        var frame = BuildHorizontalRowFrame(scrollViewer);
        ForwardWheelToVerticalParent(frame, row);
        Grid.SetRow(frame, 1);
        row.Children.Add(frame);
        return row;
    }

    // === EMPTY STATE ===
    public static StackPanel BuildEmptyState(string icon, string title, string subtitle)
    {
        return new StackPanel
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Spacing = 12,
            Margin = new Thickness(0, 80, 0, 0),
            Children =
            {
                new FontIcon
                {
                    Glyph = icon,
                    FontSize = 56,
                    Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextMutedBrush"],
                    HorizontalAlignment = HorizontalAlignment.Center
                },
                new TextBlock
                {
                    Text = title,
                    FontSize = 20,
                    FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextPrimaryBrush"]
                },
                new TextBlock
                {
                    Text = subtitle,
                    FontSize = 14,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = (SolidColorBrush)Application.Current.Resources["VelvetTextSecondaryBrush"]
                }
            }
        };
    }
}
