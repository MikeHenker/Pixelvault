using System;
using System.Net.Http;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using GameLibrary.Models;

namespace GameLibrary.Services
{
    public class SteamApiService
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        private const string SearchBaseUrl = "https://steamcommunity.com/actions/SearchApps/";
        private const string AppDetailsBaseUrl = "https://store.steampowered.com/api/appdetails?appids=";

        /// <summary>
        /// Searches for a game on Steam by name and returns the first match's AppID
        /// </summary>
        public async Task<int?> SearchGameAsync(string gameName)
        {
            try
            {
                var searchUrl = $"{SearchBaseUrl}{Uri.EscapeDataString(gameName)}";
                var response = await _httpClient.GetStringAsync(searchUrl);
                var results = JArray.Parse(response);

                if (results.Count > 0)
                {
                    var firstResult = results[0];
                    return firstResult["appid"]?.Value<int>();
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error searching for game: {ex.Message}");
            }

            return null;
        }

        /// <summary>
        /// Fetches game metadata from Steam using the AppID
        /// </summary>
        public async Task<bool> FetchGameMetadataAsync(Game game, int appId)
        {
            try
            {
                var url = $"{AppDetailsBaseUrl}{appId}";
                var response = await _httpClient.GetStringAsync(url);
                var json = JObject.Parse(response);

                var appData = json[appId.ToString()]?["data"];
                if (appData == null)
                {
                    return false;
                }

                // Extract metadata
                game.SteamAppId = appId;
                game.Name = appData["name"]?.Value<string>() ?? game.Name;
                game.Description = appData["short_description"]?.Value<string>();
                game.HeaderImageUrl = appData["header_image"]?.Value<string>();
                
                // Developers and publishers
                var developers = appData["developers"];
                if (developers != null && developers.Type == JTokenType.Array && developers.HasValues)
                {
                    game.Developer = developers[0]?.Value<string>();
                }

                var publishers = appData["publishers"];
                if (publishers != null && publishers.Type == JTokenType.Array && publishers.HasValues)
                {
                    game.Publisher = publishers[0]?.Value<string>();
                }

                // Release date
                var releaseDate = appData["release_date"];
                if (releaseDate != null)
                {
                    game.ReleaseDate = releaseDate["date"]?.Value<string>();
                }

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error fetching game metadata: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Searches for a game and fetches its metadata
        /// </summary>
        public async Task<bool> EnrichGameMetadataAsync(Game game)
        {
            // Try to search by the game's name
            var appId = await SearchGameAsync(game.Name);
            if (appId.HasValue)
            {
                return await FetchGameMetadataAsync(game, appId.Value);
            }

            return false;
        }
    }
}
