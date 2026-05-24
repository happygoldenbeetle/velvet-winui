using System.Text.Json.Serialization;

namespace Velvet.Models;

public class MediaItem
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("media_type")]
    public string MediaType { get; set; } = "movie";

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("overview")]
    public string? Overview { get; set; }

    [JsonPropertyName("poster_path")]
    public string? PosterPath { get; set; }

    [JsonPropertyName("backdrop_path")]
    public string? BackdropPath { get; set; }

    [JsonPropertyName("vote_average")]
    public double VoteAverage { get; set; }

    [JsonPropertyName("release_date")]
    public string? ReleaseDate { get; set; }

    [JsonPropertyName("first_air_date")]
    public string? FirstAirDate { get; set; }

    [JsonPropertyName("runtime")]
    public int? Runtime { get; set; }

    [JsonPropertyName("number_of_seasons")]
    public int? NumberOfSeasons { get; set; }

    [JsonPropertyName("genre_ids")]
    public List<int>? GenreIds { get; set; }

    [JsonPropertyName("netflix_rank")]
    public int? NetflixRank { get; set; }

    [JsonPropertyName("netflix_weeks")]
    public int? NetflixWeeks { get; set; }

    [JsonPropertyName("original_language")]
    public string? OriginalLanguage { get; set; }

    [JsonPropertyName("original_name")]
    public string? OriginalName { get; set; }

    // Non-TMDB fields
    public int? Rank { get; set; }
    public string? ImdbRating { get; set; }
    public string? ImdbId { get; set; }
    public string? HeroLogoUrl { get; set; }

    // Computed
    [JsonIgnore]
    public string DisplayTitle => Title ?? Name ?? "Untitled";

    [JsonIgnore]
    public string Year => (ReleaseDate ?? FirstAirDate ?? "").Length >= 4
        ? (ReleaseDate ?? FirstAirDate)![..4]
        : "";

    [JsonIgnore]
    public string DisplayRating
    {
        get
        {
            if (!string.IsNullOrEmpty(ImdbRating)) return ImdbRating;
            return VoteAverage > 0 ? VoteAverage.ToString("F1") : "N/A";
        }
    }

    [JsonIgnore]
    public string TypeLabel => MediaType switch
    {
        "tv" => "TV Series",
        "movie" => "Movie",
        _ => "Movie"
    };

    [JsonIgnore]
    public bool IsAnime =>
        OriginalLanguage == "ja" &&
        GenreIds != null && GenreIds.Contains(16);
}

public class TmdbResponse
{
    [JsonPropertyName("results")]
    public List<MediaItem>? Results { get; set; }

    [JsonPropertyName("page")]
    public int Page { get; set; }

    [JsonPropertyName("total_pages")]
    public int TotalPages { get; set; }
}

public class NetflixTop10Cache
{
    [JsonPropertyName("timestamp")]
    public long Timestamp { get; set; }

    [JsonPropertyName("movies")]
    public List<MediaItem>? Movies { get; set; }

    [JsonPropertyName("tv")]
    public List<MediaItem>? TV { get; set; }
}

public class TmdbImagesResponse
{
    [JsonPropertyName("logos")]
    public List<TmdbImage>? Logos { get; set; }
}

public class TmdbImage
{
    [JsonPropertyName("file_path")]
    public string? FilePath { get; set; }

    [JsonPropertyName("iso_639_1")]
    public string? Language { get; set; }

    [JsonPropertyName("vote_average")]
    public double VoteAverage { get; set; }

    [JsonPropertyName("width")]
    public int Width { get; set; }
}

public class MovieDetails : MediaItem
{
    [JsonPropertyName("credits")]
    public CreditsInfo? Credits { get; set; }

    [JsonPropertyName("similar")]
    public TmdbResponse? Similar { get; set; }

    [JsonPropertyName("external_ids")]
    public ExternalIds? ExternalIds { get; set; }

    [JsonPropertyName("genres")]
    public List<Genre>? Genres { get; set; }

    [JsonPropertyName("episode_run_time")]
    public List<int>? EpisodeRunTime { get; set; }

    [JsonPropertyName("release_dates")]
    public ReleaseDatesContainer? ReleaseDates { get; set; }

    [JsonPropertyName("content_ratings")]
    public ContentRatingsContainer? ContentRatings { get; set; }
}

public class CreditsInfo
{
    [JsonPropertyName("cast")]
    public List<CastMember>? Cast { get; set; }

    [JsonPropertyName("crew")]
    public List<CrewMember>? Crew { get; set; }
}

public class CastMember
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("character")]
    public string? Character { get; set; }
}

public class CrewMember
{
    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("job")]
    public string? Job { get; set; }
}

public class ExternalIds
{
    [JsonPropertyName("imdb_id")]
    public string? ImdbId { get; set; }
}

public class Genre
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }
}

public class ReleaseDatesContainer
{
    [JsonPropertyName("results")]
    public List<ReleaseDateRegion>? Results { get; set; }
}

public class ReleaseDateRegion
{
    [JsonPropertyName("iso_3166_1")]
    public string? Country { get; set; }

    [JsonPropertyName("release_dates")]
    public List<ReleaseDateEntry>? ReleaseDates { get; set; }
}

public class ReleaseDateEntry
{
    [JsonPropertyName("certification")]
    public string? Certification { get; set; }
}

public class ContentRatingsContainer
{
    [JsonPropertyName("results")]
    public List<ContentRatingEntry>? Results { get; set; }
}

public class ContentRatingEntry
{
    [JsonPropertyName("iso_3166_1")]
    public string? Country { get; set; }

    [JsonPropertyName("rating")]
    public string? Rating { get; set; }
}

public class SeasonDetails
{
    [JsonPropertyName("season_number")]
    public int SeasonNumber { get; set; }

    [JsonPropertyName("episodes")]
    public List<EpisodeInfo>? Episodes { get; set; }
}

public class EpisodeInfo
{
    [JsonPropertyName("episode_number")]
    public int EpisodeNumber { get; set; }

    [JsonPropertyName("name")]
    public string? Name { get; set; }

    [JsonPropertyName("overview")]
    public string? Overview { get; set; }

    [JsonPropertyName("still_path")]
    public string? StillPath { get; set; }

    [JsonPropertyName("runtime")]
    public int? Runtime { get; set; }
}

public class ContinueWatchingEntry
{
    public string Key { get; set; } = "";
    public int Id { get; set; }
    public string MediaType { get; set; } = "movie";
    public string? Title { get; set; }
    public string? Name { get; set; }
    public string? DisplayTitle { get; set; }
    public string? PosterPath { get; set; }
    public string? BackdropPath { get; set; }
    public int? Season { get; set; }
    public int? Episode { get; set; }
    public double ProgressSeconds { get; set; }
    public double DurationSeconds { get; set; }
    public long UpdatedAt { get; set; }

    public double ProgressPercent => DurationSeconds > 0
        ? Math.Clamp(ProgressSeconds / DurationSeconds * 100, 3, 100)
        : 0;

    public string WatchTimeLabel
    {
        get
        {
            var mins = Math.Max(1, (int)(ProgressSeconds / 60));
            if (mins < 60) return $"{mins} min watched";
            var hrs = mins / 60;
            var rem = mins % 60;
            return rem > 0 ? $"{hrs}h {rem}m watched" : $"{hrs}h watched";
        }
    }

    public string MetaLabel
    {
        get
        {
            if (MediaType == "tv" && Season.HasValue)
                return $"S{Season}:E{Episode ?? 1} - {WatchTimeLabel}";
            return WatchTimeLabel;
        }
    }
}

public class ContentRow
{
    public string Title { get; set; } = "";
    public List<MediaItem> Items { get; set; } = [];
    public bool IsRanked { get; set; }
}

public class JikanSeasonResponse
{
    [JsonPropertyName("data")]
    public List<JikanAnime>? Data { get; set; }
}

public class JikanAnime
{
    [JsonPropertyName("title_english")]
    public string? TitleEnglish { get; set; }

    [JsonPropertyName("title")]
    public string? Title { get; set; }

    [JsonPropertyName("title_japanese")]
    public string? TitleJapanese { get; set; }

    [JsonPropertyName("type")]
    public string? Type { get; set; }
}

public class CinemetaResponse
{
    [JsonPropertyName("meta")]
    public CinemetaMeta? Meta { get; set; }
}

public class CinemetaMeta
{
    [JsonPropertyName("imdbRating")]
    public string? ImdbRating { get; set; }
}
