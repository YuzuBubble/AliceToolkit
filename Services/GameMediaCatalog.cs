using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media.Imaging;
using AliceToolkit.Models;

namespace AliceToolkit.Services;

internal static class GameMediaCatalog
{
    private static readonly Lazy<GameMediaManifest> Manifest = new(ReadManifest);
    private static readonly Lazy<Dictionary<string, GameIconAsset>> Icons = new(() =>
        Manifest.Value.Icons.ToDictionary(asset => Normalize(asset.Name), StringComparer.OrdinalIgnoreCase));
    private static readonly Dictionary<string, BitmapSource?> Images = new(StringComparer.Ordinal);

    public static IReadOnlyList<GameIconAsset> Catalog => Manifest.Value.Icons;

    public static IReadOnlyList<OfficialAnnouncementAsset> Announcements => Manifest.Value.Announcements;

    public static BitmapSource? Icon(string name)
    {
        return Icons.Value.TryGetValue(Normalize(name), out var asset) ? Bitmap(asset.File) : null;
    }

    public static BitmapSource? TuningIcon(string itemId, string name)
    {
        if (Icon(name) is { } byName)
        {
            return byName;
        }
        if (!string.IsNullOrEmpty(itemId) && itemId.All(char.IsAsciiDigit))
        {
            var agent = $"icons/agent-{itemId}.png";
            var weapon = $"icons/engine-{itemId}.png";
            if (Manifest.Value.Icons.FirstOrDefault(icon => icon.File == agent || icon.File == weapon) is { } asset)
            {
                return Bitmap(asset.File);
            }
        }
        return null;
    }

    public static BitmapSource? Bitmap(string file)
    {
        if (Images.TryGetValue(file, out var image))
        {
            return image;
        }

        try
        {
            using var source = Application.GetResourceStream(Resource(file))?.Stream;
            if (source is not null)
            {
                var decoded = new BitmapImage();
                decoded.BeginInit();
                decoded.CacheOption = BitmapCacheOption.OnLoad;
                decoded.StreamSource = source;
                if (file.StartsWith("icons/", StringComparison.Ordinal))
                {
                    decoded.DecodePixelWidth = 144;
                }
                decoded.EndInit();
                decoded.Freeze();
                image = decoded;
            }
        }
        catch (IOException)
        {
            // The published preview can also be built without a prepared image pack.
        }
        catch (NotSupportedException)
        {
            // A missing codec can affect only the individual image.
        }

        Images[file] = image;
        return image;
    }

    private static GameMediaManifest ReadManifest()
    {
        try
        {
            using var source = Application.GetResourceStream(Resource("GameMedia.json"))?.Stream;
            if (source is not null)
            {
                return JsonSerializer.Deserialize<GameMediaManifest>(source) ?? new("", [], []);
            }
        }
        catch (Exception error) when (error is IOException or JsonException)
        {
            Debug.WriteLine($"GameMedia.json: {error.Message}");
        }
        return new("", [], []);
    }

    private static string Normalize(string value)
    {
        return string.Concat(value.Normalize(NormalizationForm.FormKC).Where(char.IsLetterOrDigit));
    }

    private static Uri Resource(string file) =>
        new($"pack://application:,,,/AliceToolkit;component/Assets/GameMedia/{file}", UriKind.Absolute);
}
