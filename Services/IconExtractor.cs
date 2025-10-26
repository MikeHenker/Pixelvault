using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace GameLibrary.Services
{
    public static class IconExtractor
    {
        [DllImport("shell32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr ExtractIcon(IntPtr hInst, string lpszExeFileName, int nIconIndex);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        public static string? ExtractAndSaveIcon(string exePath, string outputDirectory)
        {
            try
            {
                if (!File.Exists(exePath))
                    return null;

                // Create output directory if it doesn't exist
                if (!Directory.Exists(outputDirectory))
                {
                    Directory.CreateDirectory(outputDirectory);
                }

                // Extract icon
                IntPtr hIcon = ExtractIcon(IntPtr.Zero, exePath, 0);
                
                if (hIcon == IntPtr.Zero || hIcon == new IntPtr(1))
                {
                    return null;
                }

                try
                {
                    using (Icon icon = Icon.FromHandle(hIcon))
                    {
                        // Generate unique filename
                        string fileName = $"{Path.GetFileNameWithoutExtension(exePath)}_{Guid.NewGuid()}.png";
                        string outputPath = Path.Combine(outputDirectory, fileName);

                        // Convert icon to bitmap and save as PNG
                        using (Bitmap bitmap = icon.ToBitmap())
                        {
                            bitmap.Save(outputPath, ImageFormat.Png);
                        }

                        return outputPath;
                    }
                }
                finally
                {
                    DestroyIcon(hIcon);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error extracting icon: {ex.Message}");
                return null;
            }
        }

        public static string GetIconCacheDirectory()
        {
            string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            return Path.Combine(appDataPath, "GameLibrary", "Icons");
        }
    }
}
