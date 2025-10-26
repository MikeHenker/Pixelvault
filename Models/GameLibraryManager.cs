using System;
using System.Collections.ObjectModel;
using System.IO;
using Newtonsoft.Json;

namespace GameLibrary.Models
{
    public class GameLibraryManager
    {
        private const string LibraryFileName = "game_library.json";
        private readonly string _libraryFilePath;

        public ObservableCollection<Game> Games { get; set; }

        public GameLibraryManager()
        {
            _libraryFilePath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "GameLibrary",
                LibraryFileName
            );

            Games = new ObservableCollection<Game>();
            LoadLibrary();
        }

        public void AddGame(Game game)
        {
            // Check if game already exists
            foreach (var existingGame in Games)
            {
                if (existingGame.ExecutablePath.Equals(game.ExecutablePath, StringComparison.OrdinalIgnoreCase))
                {
                    return; // Game already in library
                }
            }

            Games.Add(game);
            SaveLibrary();
        }

        public void RemoveGame(Game game)
        {
            Games.Remove(game);
            SaveLibrary();
        }

        public void UpdateGame(Game game)
        {
            SaveLibrary();
        }

        public void SaveLibrary()
        {
            try
            {
                var directory = Path.GetDirectoryName(_libraryFilePath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                var json = JsonConvert.SerializeObject(Games, Formatting.Indented);
                File.WriteAllText(_libraryFilePath, json);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error saving library: {ex.Message}");
            }
        }

        public void LoadLibrary()
        {
            try
            {
                if (File.Exists(_libraryFilePath))
                {
                    var json = File.ReadAllText(_libraryFilePath);
                    var games = JsonConvert.DeserializeObject<ObservableCollection<Game>>(json);
                    if (games != null)
                    {
                        Games = games;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error loading library: {ex.Message}");
            }
        }
    }
}
