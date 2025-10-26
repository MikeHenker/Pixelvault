using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using GameLibrary.Models;
using GameLibrary.Services;
using Microsoft.Win32;

namespace GameLibrary
{
    public partial class MainWindow : Window
    {
        private readonly GameLibraryManager _libraryManager;
        private readonly SteamApiService _steamApiService;
        private Game? _selectedGame;
        private ObservableCollection<Game> _filteredGames;
        private string _currentFilter = "all";
        private bool _isGridView = false;

        public MainWindow()
        {
            InitializeComponent();
            
            _libraryManager = new GameLibraryManager();
            _steamApiService = new SteamApiService();
            _filteredGames = new ObservableCollection<Game>();

            // Bind the games collection to the sidebar
            GameSidebarList.ItemsSource = _filteredGames;

            // Listen to collection changes to update count
            _libraryManager.Games.CollectionChanged += (s, e) => {
                UpdateGameCount();
                ApplyFilter();
            };

            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyFilter();
            UpdateGameCount();
            UpdateStatus($"Library loaded");
        }

        #region Drag and Drop Handlers

        private void Window_DragEnter(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                e.Effects = DragDropEffects.Copy;
            }
            else
            {
                e.Effects = DragDropEffects.None;
            }
        }

        private void Window_DragLeave(object sender, DragEventArgs e)
        {
            // Optional: Add visual feedback
        }

        private async void Window_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                
                foreach (var file in files)
                {
                    if (Path.GetExtension(file).Equals(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        UpdateStatus($"Adding {Path.GetFileName(file)}...");

                        // Create game object
                        var game = new Game(file);

                        // Extract icon
                        var iconPath = IconExtractor.ExtractAndSaveIcon(file, IconExtractor.GetIconCacheDirectory());
                        if (iconPath != null)
                        {
                            game.IconPath = iconPath;
                        }

                        // Try to fetch metadata from Steam
                        UpdateStatus($"Fetching metadata for {game.Name}...");
                        var metadataFetched = await _steamApiService.EnrichGameMetadataAsync(game);

                        if (metadataFetched)
                        {
                            UpdateStatus($"Added {game.Name} with metadata");
                        }
                        else
                        {
                            UpdateStatus($"Added {game.Name}");
                        }

                        // Add to library
                        _libraryManager.AddGame(game);
                        
                        // Auto-select the newly added game
                        _selectedGame = game;
                        ShowGameDetails(game);
                    }
                    else
                    {
                        UpdateStatus($"Invalid file type: {Path.GetExtension(file)}");
                    }
                }
            }
        }

        #endregion

        #region Filter and Search

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilter();
        }

        private void FavoritesFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "favorites";
            UpdateFilterButtons();
            ApplyFilter();
        }

        private void RecentFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "recent";
            UpdateFilterButtons();
            ApplyFilter();
        }

        private void AllGamesFilter_Click(object sender, RoutedEventArgs e)
        {
            _currentFilter = "all";
            UpdateFilterButtons();
            ApplyFilter();
        }

        private void UpdateFilterButtons()
        {
            // Create gradient brush
            var gradientBrush = new LinearGradientBrush();
            gradientBrush.StartPoint = new System.Windows.Point(0, 0);
            gradientBrush.EndPoint = new System.Windows.Point(1, 1);
            gradientBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#6c5ce7"), 0));
            gradientBrush.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#a29bfe"), 1));
            
            var glowEffect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = (Color)ColorConverter.ConvertFromString("#6c5ce7"),
                BlurRadius = 12,
                ShadowDepth = 0,
                Opacity = 0.5
            };
            
            // Reset all
            FavoritesFilterBorder.Background = Brushes.Transparent;
            FavoritesFilterBorder.Effect = null;
            FavoritesFilterBtn.FontWeight = FontWeights.Normal;
            
            RecentFilterBorder.Background = Brushes.Transparent;
            RecentFilterBorder.Effect = null;
            RecentFilterBtn.FontWeight = FontWeights.Normal;
            
            AllGamesFilterBorder.Background = Brushes.Transparent;
            AllGamesFilterBorder.Effect = null;
            AllGamesFilterBtn.FontWeight = FontWeights.Normal;
            
            // Highlight selected
            switch (_currentFilter)
            {
                case "favorites":
                    FavoritesFilterBorder.Background = gradientBrush;
                    FavoritesFilterBorder.Effect = glowEffect;
                    FavoritesFilterBtn.FontWeight = FontWeights.Bold;
                    break;
                case "recent":
                    RecentFilterBorder.Background = gradientBrush;
                    RecentFilterBorder.Effect = glowEffect;
                    RecentFilterBtn.FontWeight = FontWeights.Bold;
                    break;
                case "all":
                    AllGamesFilterBorder.Background = gradientBrush;
                    AllGamesFilterBorder.Effect = glowEffect;
                    AllGamesFilterBtn.FontWeight = FontWeights.Bold;
                    break;
            }
        }

        private void ApplyFilter()
        {
            if (_libraryManager == null || _filteredGames == null)
                return;
                
            var searchText = SearchBox?.Text?.ToLower() ?? "";
            IEnumerable<Game> games = _libraryManager.Games;

            // Apply category filter
            switch (_currentFilter)
            {
                case "favorites":
                    games = games.Where(g => g.IsFavorite);
                    break;
                case "recent":
                    games = games.Where(g => g.LastPlayed.HasValue)
                                .OrderByDescending(g => g.LastPlayed)
                                .Take(10);
                    break;
            }

            // Apply search filter
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                games = games.Where(g => g.Name.ToLower().Contains(searchText));
            }

            // Apply sorting
            games = ApplySorting(games);

            _filteredGames.Clear();
            foreach (var game in games)
            {
                _filteredGames.Add(game);
            }
        }

        #endregion

        #region Sorting

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilter();
        }

        private IEnumerable<Game> ApplySorting(IEnumerable<Game> games)
        {
            if (SortComboBox == null || SortComboBox.SelectedItem == null)
                return games.OrderBy(g => g.Name);

            var selectedItem = (SortComboBox.SelectedItem as ComboBoxItem)?.Content.ToString();

            return selectedItem switch
            {
                "Name (A-Z)" => games.OrderBy(g => g.Name),
                "Name (Z-A)" => games.OrderByDescending(g => g.Name),
                "Most Played" => games.OrderByDescending(g => g.PlayCount).ThenBy(g => g.Name),
                "Recently Added" => games.OrderByDescending(g => g.DateAdded),
                "Last Played" => games.OrderByDescending(g => g.LastPlayed ?? DateTime.MinValue),
                _ => games.OrderBy(g => g.Name)
            };
        }

        #endregion

        #region View Toggle

        private void GridView_Click(object sender, RoutedEventArgs e)
        {
            _isGridView = true;
            GridViewBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1e3044"));
            ListViewBtn.Background = Brushes.Transparent;
            // TODO: Implement grid view layout
            UpdateStatus("Grid view not yet implemented");
        }

        private void ListView_Click(object sender, RoutedEventArgs e)
        {
            _isGridView = false;
            ListViewBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1e3044"));
            GridViewBtn.Background = Brushes.Transparent;
        }

        #endregion

        #region Steam Import

        private void ImportSteam_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var steamPath = GetSteamInstallPath();
                if (string.IsNullOrEmpty(steamPath))
                {
                    MessageBox.Show("Steam installation not found.", "Import Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var steamAppsPath = Path.Combine(steamPath, "steamapps", "common");
                if (!Directory.Exists(steamAppsPath))
                {
                    MessageBox.Show("Steam games folder not found.", "Import Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var exeFiles = Directory.GetFiles(steamAppsPath, "*.exe", SearchOption.AllDirectories);
                var imported = 0;

                foreach (var exePath in exeFiles)
                {
                    // Check if game already exists
                    if (_libraryManager.Games.Any(g => g.ExecutablePath.Equals(exePath, StringComparison.OrdinalIgnoreCase)))
                        continue;

                    var game = new Game(exePath);
                    var iconPath = IconExtractor.ExtractAndSaveIcon(exePath, IconExtractor.GetIconCacheDirectory());
                    if (iconPath != null)
                    {
                        game.IconPath = iconPath;
                    }

                    _libraryManager.AddGame(game);
                    imported++;
                }

                UpdateStatus($"Imported {imported} games from Steam");
                MessageBox.Show($"Successfully imported {imported} games from Steam.", "Import Complete", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error importing Steam games: {ex.Message}", "Import Error", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private string? GetSteamInstallPath()
        {
            try
            {
                using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam"))
                {
                    return key?.GetValue("InstallPath") as string;
                }
            }
            catch
            {
                try
                {
                    using (var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Valve\Steam"))
                    {
                        return key?.GetValue("InstallPath") as string;
                    }
                }
                catch
                {
                    return null;
                }
            }
        }

        #endregion

        #region UI Event Handlers

        private void SidebarGame_Click(object sender, RoutedEventArgs e)
        {
            var button = sender as Button;
            if (button?.Tag is Game game)
            {
                _selectedGame = game;
                ShowGameDetails(game);
            }
        }

        private void LaunchButton_Click(object sender, RoutedEventArgs e)
        {
            LaunchSelectedGame();
        }

        private void RemoveButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame != null)
            {
                var result = MessageBox.Show(
                    $"Remove '{_selectedGame.Name}' from your library?",
                    "Remove Game",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question
                );

                if (result == MessageBoxResult.Yes)
                {
                    _libraryManager.RemoveGame(_selectedGame);
                    UpdateStatus($"Removed {_selectedGame.Name}");
                    HideGameDetails();
                    _selectedGame = null;
                }
            }
        }

        private void FavoriteButton_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame != null)
            {
                _selectedGame.IsFavorite = !_selectedGame.IsFavorite;
                _libraryManager.UpdateGame(_selectedGame);
                UpdateFavoriteButton();
                UpdateStatus(_selectedGame.IsFavorite ? "Added to favorites" : "Removed from favorites");
            }
        }

        private void AddTag_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame != null && !string.IsNullOrWhiteSpace(TagInputBox.Text))
            {
                var tag = TagInputBox.Text.Trim();
                if (!_selectedGame.Tags.Contains(tag))
                {
                    _selectedGame.Tags.Add(tag);
                    _libraryManager.UpdateGame(_selectedGame);
                    TagsList.ItemsSource = null;
                    TagsList.ItemsSource = _selectedGame.Tags;
                    TagInputBox.Clear();
                }
            }
        }

        private void RemoveTag_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedGame != null && sender is Button button && button.Tag is string tag)
            {
                _selectedGame.Tags.Remove(tag);
                _libraryManager.UpdateGame(_selectedGame);
                TagsList.ItemsSource = null;
                TagsList.ItemsSource = _selectedGame.Tags;
            }
        }

        private void NotesBox_LostFocus(object sender, RoutedEventArgs e)
        {
            if (_selectedGame != null)
            {
                _selectedGame.Notes = NotesBox.Text;
                _libraryManager.UpdateGame(_selectedGame);
            }
        }

        #endregion

        #region Helper Methods

        private void LaunchSelectedGame()
        {
            if (_selectedGame != null)
            {
                UpdateStatus($"Launching {_selectedGame.Name}...");
                
                var success = GameLauncher.LaunchGame(_selectedGame);
                
                if (success)
                {
                    _libraryManager.UpdateGame(_selectedGame);
                    UpdateStatus($"Launched {_selectedGame.Name}");
                    ShowGameDetails(_selectedGame); // Refresh details
                    ApplyFilter(); // Refresh list if in recent filter
                }
                else
                {
                    UpdateStatus($"Failed to launch {_selectedGame.Name}");
                    MessageBox.Show(
                        $"Failed to launch {_selectedGame.Name}. The executable may have been moved or deleted.",
                        "Launch Error",
                        MessageBoxButton.OK,
                        MessageBoxImage.Error
                    );
                }
            }
        }

        private void ShowGameDetails(Game game)
        {
            _selectedGame = game;
            EmptyState.Visibility = Visibility.Collapsed;
            GameDetailPanel.Visibility = Visibility.Visible;
            
            // Set game title and developer
            GameTitle.Text = game.Name;
            GameDeveloper.Text = !string.IsNullOrEmpty(game.Developer) ? game.Developer : "Unknown Developer";
            
            // Set description
            GameDescription.Text = !string.IsNullOrEmpty(game.Description) 
                ? game.Description 
                : "No description available. This game may not be available on Steam or metadata could not be fetched.";
            
            // Set stats
            PlayTimeText.Text = game.PlayCount == 0 ? "Never played" : $"Played {game.PlayCount} time{(game.PlayCount > 1 ? "s" : "")}";
            LastPlayedText.Text = game.LastPlayed.HasValue ? game.LastPlayed.Value.ToString("MMM dd, yyyy") : "Never";
            ReleaseDateText.Text = !string.IsNullOrEmpty(game.ReleaseDate) ? game.ReleaseDate : "Unknown";
            
            // Set publisher and developer details
            if (!string.IsNullOrEmpty(game.Publisher))
            {
                PublisherPanel.Visibility = Visibility.Visible;
                PublisherText.Text = game.Publisher;
            }
            else
            {
                PublisherPanel.Visibility = Visibility.Collapsed;
            }
            
            if (!string.IsNullOrEmpty(game.Developer))
            {
                DeveloperPanel.Visibility = Visibility.Visible;
                DeveloperText.Text = game.Developer;
            }
            else
            {
                DeveloperPanel.Visibility = Visibility.Collapsed;
            }
            
            // Set file path
            FilePathText.Text = game.ExecutablePath;
            
            // Set favorite button
            UpdateFavoriteButton();
            
            // Set tags
            TagsList.ItemsSource = game.Tags;
            
            // Set notes
            NotesBox.Text = game.Notes ?? "";
            
            // Load header image if available
            if (!string.IsNullOrEmpty(game.HeaderImageUrl))
            {
                try
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.UriSource = new Uri(game.HeaderImageUrl, UriKind.Absolute);
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    
                    HeaderImage.Source = bitmap;
                    HeaderImagePlaceholder.Visibility = Visibility.Collapsed;
                }
                catch
                {
                    // If image fails to load, show placeholder
                    HeaderImage.Source = null;
                    HeaderImagePlaceholder.Visibility = Visibility.Visible;
                }
            }
            else
            {
                HeaderImage.Source = null;
                HeaderImagePlaceholder.Visibility = Visibility.Visible;
            }
        }

        private void UpdateFavoriteButton()
        {
            if (_selectedGame != null)
            {
                FavoriteButton.Content = _selectedGame.IsFavorite ? "★" : "☆";
                FavoriteButton.ToolTip = _selectedGame.IsFavorite ? "Remove from Favorites" : "Add to Favorites";
            }
        }

        private void HideGameDetails()
        {
            GameDetailPanel.Visibility = Visibility.Collapsed;
            EmptyState.Visibility = Visibility.Visible;
        }

        private void UpdateStatus(string message)
        {
            StatusText.Text = message;
        }
        
        private void UpdateGameCount()
        {
            var count = _libraryManager.Games.Count;
            var favCount = _libraryManager.Games.Count(g => g.IsFavorite);
            GameCountText.Text = $"{count} Game{(count != 1 ? "s" : "")} • {favCount} Favorite{(favCount != 1 ? "s" : "")}";
        }

        #endregion
    }
}
