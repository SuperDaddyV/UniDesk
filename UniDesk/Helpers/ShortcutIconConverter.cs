using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace UniDesk.Helpers;

public class ShortcutIconConverter : IValueConverter
{
    private const int MaxCacheEntries = 64;
    private const int DecodedIconWidth = 64;
    private static readonly ConcurrentDictionary<string, BitmapImage> IconCache =
        new(StringComparer.OrdinalIgnoreCase);

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var path = value as string;
        if (string.IsNullOrEmpty(path) || !File.Exists(path))
        {
            return null;
        }

        try
        {
            var fullPath = Path.GetFullPath(path);
            var lastWriteTicks = File.GetLastWriteTimeUtc(fullPath).Ticks;
            var cacheKey = $"{fullPath}|{lastWriteTicks}";
            if (IconCache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            var image = new BitmapImage();
            image.BeginInit();
            image.UriSource = new Uri(fullPath, UriKind.Absolute);
            image.DecodePixelWidth = DecodedIconWidth;
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.EndInit();
            image.Freeze();

            if (IconCache.Count >= MaxCacheEntries)
            {
                IconCache.Clear();
            }

            IconCache[cacheKey] = image;
            return image;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
