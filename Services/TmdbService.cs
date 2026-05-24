using System.Net.Http.Json;
using System.Text.Json;
using Velvet.Models;

namespace Velvet.Services;

public class TmdbService
{
    private const string ApiKey = "0cc7f9b606eed786b0c5d01c1bb8e676";
    private const string BaseUrl = "https://api.themoviedb.org/3";
    private const string ImgBase = "https://image.tmdb.org/t/p";
    private const string JikanBase = "https://api.jikan.moe/v4";

    private readonly HttpClient _http;
    private readonly Dictionary<string, string> _imdbRatingCache = new();

    public TmdbService()
    {
        _http = new HttpClient();
        _http.DefaultRequestHeaders.Add("Accept", "application/json");
    }

    // Image URLs
    public static string Poster(string? path) => string.IsNullOrEmpty(path) ? "" : $"{ImgBase}/w500{path}";
    public static string PosterSmall(string? path) => string.IsNullOrEmpty(path) ? "" : $"{ImgBase}/w342{path}";
    public static string Backdrop(string? path) => string.IsNullOrEmpty(path) ? "" : $"{ImgBase}/original{path}";
    public static string Still(string? path) => string.IsNullOrEmpty(path) ? "" : $"{ImgBase}/w300{path}";
    public static string Logo(string? path) => string.IsNullOrEmpty(path) ? "" : $"{ImgBase}/w500{path}";

    public static string ResolvePoster(string? path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        return path.StartsWith("http") ? path : PosterSmall(path);
    }

    public static string ResolveBackdrop(string? path)
    {
        if (string.IsNullOrEmpty(path)) return "";
        return path.StartsWith("http") ? path : Backdrop(path);
    }

    // Fetch helper with retry
    private async Task<T?> FetchAsync<T>(string endpoint, Dictionary<string, string>? parameters = null)
    {
        var url = $"{BaseUrl}{endpoint}?api_key={ApiKey}";
        if (parameters != null)
        {
            foreach (var (key, value) in parameters)
                url += $"&{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}";
        }

        for (var attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                var response = await _http.GetAsync(url);
                if (response.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                {
                    await Task.Delay(1000);
                    continue;
                }
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadFromJsonAsync<T>();
            }
            catch (Exception) when (attempt == 0)
            {
                await Task.Delay(500);
            }
        }
        return default;
    }

    // Trending
    public Task<TmdbResponse?> TrendingAsync(string type = "all", string time = "week")
        => FetchAsync<TmdbResponse>($"/trending/{type}/{time}");

    // Movies
    public Task<TmdbResponse?> PopularMoviesAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/movie/popular", new() { ["page"] = page.ToString() });

    public Task<TmdbResponse?> TopRatedMoviesAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/movie/top_rated", new() { ["page"] = page.ToString() });

    public Task<TmdbResponse?> NowPlayingMoviesAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/movie/now_playing", new() { ["page"] = page.ToString() });

    public Task<TmdbResponse?> UpcomingMoviesAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/movie/upcoming", new() { ["page"] = page.ToString() });

    // TV Shows
    public Task<TmdbResponse?> PopularTVAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/tv/popular", new() { ["page"] = page.ToString() });

    public Task<TmdbResponse?> TopRatedTVAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/tv/top_rated", new() { ["page"] = page.ToString() });

    public Task<TmdbResponse?> AiringTodayTVAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/tv/airing_today", new() { ["page"] = page.ToString() });

    public Task<TmdbResponse?> OnTheAirTVAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/tv/on_the_air", new() { ["page"] = page.ToString() });

    // Anime
    public Task<TmdbResponse?> PopularAnimeTVAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/discover/tv", new()
        {
            ["with_genres"] = "16",
            ["with_original_language"] = "ja",
            ["sort_by"] = "popularity.desc",
            ["page"] = page.ToString()
        });

    public Task<TmdbResponse?> TopRatedAnimeTVAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/discover/tv", new()
        {
            ["with_genres"] = "16",
            ["with_original_language"] = "ja",
            ["sort_by"] = "vote_average.desc",
            ["vote_count.gte"] = "200",
            ["page"] = page.ToString()
        });

    public Task<TmdbResponse?> PopularAnimeMoviesAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/discover/movie", new()
        {
            ["with_genres"] = "16",
            ["with_original_language"] = "ja",
            ["sort_by"] = "popularity.desc",
            ["page"] = page.ToString()
        });

    public Task<TmdbResponse?> TopRatedAnimeMoviesAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/discover/movie", new()
        {
            ["with_genres"] = "16",
            ["with_original_language"] = "ja",
            ["sort_by"] = "vote_average.desc",
            ["vote_count.gte"] = "200",
            ["page"] = page.ToString()
        });

    // Discover
    public Task<TmdbResponse?> DiscoverMoviesAsync(Dictionary<string, string> parameters)
        => FetchAsync<TmdbResponse>("/discover/movie", parameters);

    public Task<TmdbResponse?> DiscoverTVAsync(Dictionary<string, string> parameters)
        => FetchAsync<TmdbResponse>("/discover/tv", parameters);

    // Netflix Pakistan fallbacks
    public Task<TmdbResponse?> PopularMoviesPakistanAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/discover/movie", new()
        {
            ["with_watch_providers"] = "8",
            ["watch_region"] = "PK",
            ["sort_by"] = "popularity.desc",
            ["page"] = page.ToString()
        });

    public Task<TmdbResponse?> PopularTVPakistanAsync(int page = 1)
        => FetchAsync<TmdbResponse>("/discover/tv", new()
        {
            ["with_watch_providers"] = "8",
            ["watch_region"] = "PK",
            ["sort_by"] = "popularity.desc",
            ["page"] = page.ToString()
        });

    public async Task<TmdbResponse?> NetflixPakistanTop10MoviesAsync()
    {
        var cached = await LoadNetflixTop10CacheAsync();
        if (cached?.Movies?.Count > 0)
        {
            foreach (var item in cached.Movies)
            {
                item.MediaType = "movie";
                item.Rank = item.NetflixRank;
            }
            return new TmdbResponse { Results = cached.Movies.OrderBy(i => i.Rank ?? 999).Take(10).ToList() };
        }

        var fallback = await PopularMoviesPakistanAsync();
        var results = fallback?.Results?.Take(10).ToList() ?? [];
        for (var i = 0; i < results.Count; i++)
        {
            results[i].MediaType = "movie";
            results[i].Rank = i + 1;
        }
        return new TmdbResponse { Results = results };
    }

    public async Task<TmdbResponse?> NetflixPakistanTop10TVAsync()
    {
        var cached = await LoadNetflixTop10CacheAsync();
        if (cached?.TV?.Count > 0)
        {
            foreach (var item in cached.TV)
            {
                item.MediaType = "tv";
                item.Rank = item.NetflixRank;
            }
            return new TmdbResponse { Results = cached.TV.OrderBy(i => i.Rank ?? 999).Take(10).ToList() };
        }

        var fallback = await PopularTVPakistanAsync();
        var results = fallback?.Results?.Take(10).ToList() ?? [];
        for (var i = 0; i < results.Count; i++)
        {
            results[i].MediaType = "tv";
            results[i].Rank = i + 1;
        }
        return new TmdbResponse { Results = results };
    }

    private static async Task<NetflixTop10Cache?> LoadNetflixTop10CacheAsync()
    {
        var cachePath = FindNetflixTop10CachePath();
        if (cachePath == null) return null;

        try
        {
            var json = await File.ReadAllTextAsync(cachePath);
            return JsonSerializer.Deserialize<NetflixTop10Cache>(json);
        }
        catch
        {
            return null;
        }
    }

    private static string? FindNetflixTop10CachePath()
    {
        var candidates = new List<string>();

        void AddCandidatesFrom(string start)
        {
            var dir = new DirectoryInfo(start);
            for (var i = 0; i < 8 && dir != null; i++, dir = dir.Parent)
            {
                candidates.Add(Path.Combine(dir.FullName, "app", "top10_cache.json"));
                candidates.Add(Path.Combine(dir.FullName, "..", "app", "top10_cache.json"));
            }
        }

        AddCandidatesFrom(Directory.GetCurrentDirectory());
        AddCandidatesFrom(AppContext.BaseDirectory);

        return candidates
            .Select(Path.GetFullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault(File.Exists);
    }

    // Details
    public Task<MovieDetails?> MovieDetailsAsync(int id)
        => FetchAsync<MovieDetails>($"/movie/{id}", new()
        {
            ["append_to_response"] = "credits,videos,similar,external_ids,release_dates"
        });

    public Task<MovieDetails?> TVDetailsAsync(int id)
        => FetchAsync<MovieDetails>($"/tv/{id}", new()
        {
            ["append_to_response"] = "credits,videos,similar,external_ids,content_ratings"
        });

    public Task<SeasonDetails?> TVSeasonAsync(int tvId, int seasonNum)
        => FetchAsync<SeasonDetails>($"/tv/{tvId}/season/{seasonNum}");

    // Title logo
    public async Task<string?> GetTitleLogoAsync(int id, string type = "movie")
    {
        var mediaType = type == "tv" ? "tv" : "movie";
        var data = await FetchAsync<TmdbImagesResponse>($"/{mediaType}/{id}/images");
        if (data?.Logos == null || data.Logos.Count == 0) return null;

        var english = data.Logos
            .Where(l => l.Language == "en" && !string.IsNullOrEmpty(l.FilePath))
            .OrderByDescending(l => l.VoteAverage * 1000 + l.Width)
            .ToList();
        var neutral = data.Logos
            .Where(l => string.IsNullOrEmpty(l.Language) && !string.IsNullOrEmpty(l.FilePath))
            .OrderByDescending(l => l.VoteAverage * 1000 + l.Width)
            .ToList();

        var best = english.FirstOrDefault() ?? neutral.FirstOrDefault();
        return best != null ? Logo(best.FilePath) : null;
    }

    // Search
    public Task<TmdbResponse?> SearchMoviesAsync(string query, int page = 1)
        => FetchAsync<TmdbResponse>("/search/movie", new()
        {
            ["query"] = query,
            ["page"] = page.ToString()
        });

    public Task<TmdbResponse?> SearchTVAsync(string query, int page = 1)
        => FetchAsync<TmdbResponse>("/search/tv", new()
        {
            ["query"] = query,
            ["page"] = page.ToString()
        });

    // Anime Right Now via Jikan
    public async Task<List<MediaItem>> AnimeRightNowAsync(int limit = 10)
    {
        try
        {
            var url = $"{JikanBase}/seasons/now?limit={Math.Max(limit + 4, 14)}&sfw=true";
            var response = await _http.GetFromJsonAsync<JikanSeasonResponse>(url);
            var candidates = response?.Data?.Take(Math.Max(limit + 4, 14)).ToList() ?? [];

            var seen = new HashSet<string>();
            var resolved = new List<MediaItem>();

            foreach (var candidate in candidates)
            {
                if (resolved.Count >= limit) break;
                var query = candidate.TitleEnglish ?? candidate.Title ?? candidate.TitleJapanese;
                if (string.IsNullOrEmpty(query)) continue;

                var preferTV = candidate.Type != "Movie";
                var searchResults = preferTV
                    ? await SearchTVAsync(query)
                    : await SearchMoviesAsync(query);

                var best = searchResults?.Results?.FirstOrDefault(r => !string.IsNullOrEmpty(r.PosterPath));
                if (best == null && preferTV)
                {
                    searchResults = await SearchMoviesAsync(query);
                    best = searchResults?.Results?.FirstOrDefault(r => !string.IsNullOrEmpty(r.PosterPath));
                    if (best != null) best.MediaType = "movie";
                }
                else if (best != null)
                {
                    best.MediaType = preferTV ? "tv" : "movie";
                }

                if (best == null) continue;
                var key = $"{best.MediaType}-{best.Id}";
                if (seen.Contains(key)) continue;
                seen.Add(key);
                best.Rank = resolved.Count + 1;
                resolved.Add(best);
            }
            return resolved;
        }
        catch
        {
            return [];
        }
    }

    // IMDb rating via Cinemeta
    public async Task<string?> GetImdbRatingAsync(string? imdbId, string type = "movie")
    {
        if (string.IsNullOrEmpty(imdbId)) return null;
        if (_imdbRatingCache.TryGetValue(imdbId, out var cached)) return cached;
        try
        {
            var metaType = type == "tv" ? "series" : "movie";
            var data = await _http.GetFromJsonAsync<CinemetaResponse>(
                $"https://v3-cinemeta.strem.io/meta/{metaType}/{imdbId}.json");
            var rating = data?.Meta?.ImdbRating;
            if (!string.IsNullOrEmpty(rating))
                _imdbRatingCache[imdbId] = rating;
            return rating;
        }
        catch { return null; }
    }

    // Curated rows
    public async Task<List<ContentRow>> GetCuratedRowsAsync(string page)
    {
        var configs = page switch
        {
            "home" => new (string Title, string Type, Func<Task<TmdbResponse?>> Fetch)[]
            {
                ("Action Movies", "movie", () => DiscoverMoviesAsync(new() { ["with_genres"] = "28", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "200" })),
                ("K-Dramas", "tv", () => DiscoverTVAsync(new() { ["with_origin_country"] = "KR", ["with_genres"] = "18", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "100" })),
                ("Anime Spotlight", "tv", () => PopularAnimeTVAsync()),
            },
            "movies" => new (string Title, string Type, Func<Task<TmdbResponse?>> Fetch)[]
            {
                ("Action Hits", "movie", () => DiscoverMoviesAsync(new() { ["with_genres"] = "28", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "200" })),
                ("Crime Thrillers", "movie", () => DiscoverMoviesAsync(new() { ["with_genres"] = "80,53", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "200" })),
                ("Sci-Fi Adventures", "movie", () => DiscoverMoviesAsync(new() { ["with_genres"] = "878,12", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "200" })),
            },
            "tvshows" => new (string Title, string Type, Func<Task<TmdbResponse?>> Fetch)[]
            {
                ("K-Dramas", "tv", () => DiscoverTVAsync(new() { ["with_origin_country"] = "KR", ["with_genres"] = "18", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "100" })),
                ("Crime Series", "tv", () => DiscoverTVAsync(new() { ["with_genres"] = "80", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "100" })),
                ("Sci-Fi & Fantasy", "tv", () => DiscoverTVAsync(new() { ["with_genres"] = "10765", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "100" })),
            },
            "anime" => new (string Title, string Type, Func<Task<TmdbResponse?>> Fetch)[]
            {
                ("Fantasy Anime", "tv", () => DiscoverTVAsync(new() { ["with_genres"] = "16,10765", ["with_original_language"] = "ja", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "100" })),
                ("Shonen Adventure", "tv", () => DiscoverTVAsync(new() { ["with_genres"] = "16,10759", ["with_original_language"] = "ja", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "100" })),
                ("Anime Movie Gems", "movie", () => DiscoverMoviesAsync(new() { ["with_genres"] = "16,14", ["with_original_language"] = "ja", ["sort_by"] = "popularity.desc", ["vote_count.gte"] = "100" })),
            },
            _ => Array.Empty<(string Title, string Type, Func<Task<TmdbResponse?>> Fetch)>()
        };

        var rows = new List<ContentRow>();
        var tasks = configs.Select(async c =>
        {
            try
            {
                var data = await c.Fetch();
                var items = data?.Results?.Where(i => !string.IsNullOrEmpty(i.PosterPath)).ToList() ?? [];
                if (items.Count > 0)
                {
                    foreach (var item in items)
                        item.MediaType = c.Type;
                    return new ContentRow { Title = c.Title, Items = items };
                }
            }
            catch { }
            return null;
        });

        var results = await Task.WhenAll(tasks);
        rows.AddRange(results.Where(r => r != null)!);
        return rows;
    }

    // VidSrc embed URLs
    public static string GetMovieEmbed(int tmdbId, double startTime = 0)
    {
        var url = $"https://vidsrc-embed.ru/embed/movie?tmdb={tmdbId}&autoplay=1";
        if (startTime > 0) url += $"&t={Math.Floor(startTime)}";
        return url;
    }

    public static string GetTVEmbed(int tmdbId, int season, int episode, double startTime = 0)
    {
        var url = $"https://vidsrc-embed.ru/embed/tv?tmdb={tmdbId}&season={season}&episode={episode}&autoplay=1";
        if (startTime > 0) url += $"&t={Math.Floor(startTime)}";
        return url;
    }
}
