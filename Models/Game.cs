using System;
using System.Collections.Generic;

namespace GameLibrary.Models
{
    public class Game
    {
        public string Name { get; set; } = string.Empty;
        public string ExecutablePath { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Developer { get; set; }
        public string? Publisher { get; set; }
        public string? ReleaseDate { get; set; }
        public string? HeaderImageUrl { get; set; }
        public int? SteamAppId { get; set; }
        public DateTime DateAdded { get; set; }
        public int PlayCount { get; set; }
        public DateTime? LastPlayed { get; set; }
        
        // New features
        public bool IsFavorite { get; set; }
        public List<string> Tags { get; set; } = new List<string>();
        public string? IconPath { get; set; } // Path to extracted icon
        public string? Notes { get; set; }
        public TimeSpan TotalPlayTime { get; set; }

        public Game()
        {
            DateAdded = DateTime.Now;
            PlayCount = 0;
            IsFavorite = false;
            TotalPlayTime = TimeSpan.Zero;
        }

        public Game(string executablePath) : this()
        {
            ExecutablePath = executablePath;
            Name = System.IO.Path.GetFileNameWithoutExtension(executablePath);
        }
    }
}
