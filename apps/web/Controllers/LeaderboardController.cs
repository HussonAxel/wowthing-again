using System.ComponentModel.DataAnnotations.Schema;
using Wowthing.Lib.Contexts;
using Wowthing.Lib.Models;
using Wowthing.Lib.Models.API;
using Wowthing.Web.Services;
using Wowthing.Web.ViewModels;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace Wowthing.Web.Controllers;

public class LeaderboardController : Controller
{
    private const string LeaderboardSql = @"
WITH latest AS (
    SELECT  DISTINCT ON (user_id)
            user_id,
            achievement_points_alliance,
            achievement_points_horde,
            achievement_points_overall,
            appearance_id_count,
            appearance_source_count,
            completed_quest_count,
            heirloom_count,
            heirloom_levels,
            illusion_count,
            mount_count,
            pet_count,
            recipe_count,
            reputation_count,
            title_count,
            toy_count
    FROM    user_leaderboard_snapshot
    ORDER BY user_id, date DESC
),
user_leaderboard AS MATERIALIZED (
    SELECT  latest.*,
            u.user_name,
            u.settings,
            u.settings -> 'Leaderboard' AS leaderboard
    FROM    latest
    INNER JOIN asp_net_users u ON u.id = latest.user_id
),
enabled_users AS MATERIALIZED (
    SELECT  user_id,
            user_name,
            leaderboard,
            settings -> 'Privacy' AS privacy,
            CASE
                WHEN leaderboard IS NOT NULL THEN true
                WHEN settings IS NULL THEN false
                ELSE jsonb_typeof(settings) = 'object'
            END AS is_settings_object,
            achievement_points_alliance,
            achievement_points_horde,
            achievement_points_overall,
            appearance_id_count,
            appearance_source_count,
            completed_quest_count,
            heirloom_count,
            heirloom_levels,
            illusion_count,
            mount_count,
            pet_count,
            recipe_count,
            reputation_count,
            title_count,
            toy_count
    FROM    user_leaderboard
    WHERE   leaderboard IS NULL
            OR jsonb_typeof(leaderboard) <> 'object'
            OR (leaderboard -> 'Enabled') IS DISTINCT FROM 'false'::jsonb
)
SELECT  user_name,
        (
            is_settings_object
            AND (leaderboard IS NULL OR jsonb_typeof(leaderboard) = 'object')
            AND (leaderboard -> 'Anonymous') IS DISTINCT FROM 'true'::jsonb
        ) AS show_username,
        (
            is_settings_object
            AND (privacy IS NULL OR jsonb_typeof(privacy) = 'object')
            AND (privacy -> 'Public') IS DISTINCT FROM 'false'::jsonb
        ) AS has_public_link,
        achievement_points_alliance,
        achievement_points_horde,
        achievement_points_overall,
        appearance_id_count,
        appearance_source_count,
        completed_quest_count,
        heirloom_count,
        heirloom_levels,
        illusion_count,
        mount_count,
        pet_count,
        recipe_count,
        reputation_count,
        title_count,
        toy_count
FROM    enabled_users
ORDER BY user_id
";

    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly MemoryCacheService _memoryCacheService;
    private readonly WowDbContext _context;

    public LeaderboardController(
        JsonSerializerOptions jsonSerializerOptions,
        MemoryCacheService memoryCacheService,
        WowDbContext context)
    {
        _jsonSerializerOptions = jsonSerializerOptions;
        _memoryCacheService = memoryCacheService;
        _context = context;
    }

    [HttpGet("leaderboard")]
    public async Task<IActionResult> Index()
    {
        var rows = await _context.Database
            .SqlQueryRaw<LeaderboardRow>(LeaderboardSql)
            .ToArrayAsync();

        string currentUserName = User.Identity?.Name;
        var data = new List<ApiLeaderboard>(rows.Length);
        foreach (var row in rows)
        {
            bool isCurrentUser = currentUserName == row.UserName;
            data.Add(new ApiLeaderboard
            {
                Username = row.ShowUsername || isCurrentUser ? row.UserName : null,
                LinkTo = row.HasPublicLink,
                AchievementPointsAlliance = row.AchievementPointsAlliance,
                AchievementPointsHorde = row.AchievementPointsHorde,
                AchievementPointsOverall = row.AchievementPointsOverall,
                AppearanceIdCount = row.AppearanceIdCount,
                AppearanceSourceCount = row.AppearanceSourceCount,
                CompletedQuestCount = row.CompletedQuestCount,
                HeirloomCount = row.HeirloomCount,
                HeirloomLevels = row.HeirloomLevels,
                IllusionCount = row.IllusionCount,
                MountCount = row.MountCount,
                PetCount = row.PetCount,
                RecipeCount = row.RecipeCount,
                ReputationCount = row.ReputationCount,
                TitleCount = row.TitleCount,
                ToyCount = row.ToyCount,
            });
        }

        string leaderboardJson = JsonSerializer.Serialize(data, _jsonSerializerOptions);

        // Settings
        ApplicationUserSettings settings = null;
        if (User.Identity?.Name != null)
        {
            var user = await _memoryCacheService.FindUserByNameAsync(User.Identity.Name);
            if (user != null)
            {
                settings = user.Settings;
            }
        }

        settings ??= new ApplicationUserSettings();
        settings.Migrate();
        string settingsJson = JsonSerializer.Serialize(settings, _jsonSerializerOptions);

        return View(new LeaderboardViewModel(leaderboardJson, settingsJson));
    }

    private sealed class LeaderboardRow
    {
        [Column("user_name")]
        public string UserName { get; set; }

        [Column("show_username")]
        public bool ShowUsername { get; set; }

        [Column("has_public_link")]
        public bool HasPublicLink { get; set; }

        [Column("achievement_points_alliance")]
        public int AchievementPointsAlliance { get; set; }

        [Column("achievement_points_horde")]
        public int AchievementPointsHorde { get; set; }

        [Column("achievement_points_overall")]
        public int AchievementPointsOverall { get; set; }

        [Column("appearance_id_count")]
        public int AppearanceIdCount { get; set; }

        [Column("appearance_source_count")]
        public int AppearanceSourceCount { get; set; }

        [Column("completed_quest_count")]
        public int CompletedQuestCount { get; set; }

        [Column("heirloom_count")]
        public short HeirloomCount { get; set; }

        [Column("heirloom_levels")]
        public short HeirloomLevels { get; set; }

        [Column("illusion_count")]
        public short IllusionCount { get; set; }

        [Column("mount_count")]
        public short MountCount { get; set; }

        [Column("pet_count")]
        public short PetCount { get; set; }

        [Column("recipe_count")]
        public short RecipeCount { get; set; }

        [Column("reputation_count")]
        public short ReputationCount { get; set; }

        [Column("title_count")]
        public short TitleCount { get; set; }

        [Column("toy_count")]
        public short ToyCount { get; set; }
    }
}
