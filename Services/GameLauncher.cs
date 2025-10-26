using System;
using System.Diagnostics;
using System.IO;
using GameLibrary.Models;

namespace GameLibrary.Services
{
    public class GameLauncher
    {
        public static bool LaunchGame(Game game)
        {
            try
            {
                if (!File.Exists(game.ExecutablePath))
                {
                    throw new FileNotFoundException($"Game executable not found: {game.ExecutablePath}");
                }

                var startInfo = new ProcessStartInfo
                {
                    FileName = game.ExecutablePath,
                    WorkingDirectory = Path.GetDirectoryName(game.ExecutablePath),
                    UseShellExecute = true
                };

                Process.Start(startInfo);

                // Update play statistics
                game.PlayCount++;
                game.LastPlayed = DateTime.Now;

                return true;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error launching game: {ex.Message}");
                return false;
            }
        }
    }
}
