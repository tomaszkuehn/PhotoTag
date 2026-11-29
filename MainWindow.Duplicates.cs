using System.IO;
using System.Windows;
using PhotoTag.Models;
using PhotoTag.Services;

namespace PhotoTag;

/// <summary>
/// Duplikaty zdjęć (to samo zdjęcie skopiowane do kilku folderów / podfolderów). Na liście zostaje jedna kopia:
/// ta z pozycją GPS; gdy żadna jej nie ma — kopia z najwyższego folderu w hierarchii; gdy kopie mają różne
/// pozycje — wszystkie. Pliki na dysku pozostają bez zmian (tylko lista).
/// </summary>
public partial class MainWindow
{
    /// <summary>Pozycje bliżej niż ten próg uznajemy za tę samą (zaokrąglenia przy zapisie EXIF).</summary>
    private const double SameGpsMeters = 30;

    private sealed record DuplicateResult(List<PhotoItem> Kept, List<PhotoItem> Hidden);

    private static DuplicateResult RemoveDuplicates(List<PhotoItem> items)
    {
        var hidden = new List<PhotoItem>();
        var kept = new HashSet<PhotoItem>(ReferenceEqualityComparer.Instance);
        var hashes = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        string? Hash(string path) => hashes.TryGetValue(path, out var h) ? h : hashes[path] = JpegImageHash(path);

        // Kandydaci: ta sama nazwa pliku (bez „_LOCPT”) i ten sam aparat.
        foreach (var byName in items.GroupBy(i => (Name: BaseName(i.Path), i.Camera)))
        {
            var group = byName.ToList();
            if (group.Count == 1) { kept.Add(group[0]); continue; }

            // Wewnątrz: to samo zdjęcie = ta sama data EXIF (albo datę przepisał PhotoTag przy zapisie
            // lokalizacji), a bez daty EXIF — ten sam rozmiar pliku.
            var clusters = new List<List<PhotoItem>>();
            foreach (var item in group)
            {
                var cluster = clusters.FirstOrDefault(c => c.Any(o => SamePhoto(o, item, Hash)));
                if (cluster is null) clusters.Add(new List<PhotoItem> { item });
                else cluster.Add(item);
            }

            foreach (var cluster in clusters)
            {
                foreach (var keep in ChooseCopies(cluster)) kept.Add(keep);
                hidden.AddRange(cluster.Where(i => !kept.Contains(i)));
            }
        }

        return new DuplicateResult(items.Where(kept.Contains).ToList(), hidden);
    }

    private static bool SamePhoto(PhotoItem a, PhotoItem b, Func<string, string?> hash)
    {
        if (a.IsVideo != b.IsVideo) return false;
        // JPEG: porównanie samego obrazu (dane za nagłówkami) — dopisany GPS czy data go nie zmieniają
        if (hash(a.Path) is { } ha && hash(b.Path) is { } hb)
            return ha == hb;
        if (a.DateFromExif && b.DateFromExif)
            return a.DateTaken == b.DateTaken || a.TimeWritten || b.TimeWritten;
        if (a.DateFromExif != b.DateFromExif) return false;
        return FileSize(a.Path) is long sa && sa == FileSize(b.Path);
    }

    /// <summary>Kopie zostające na liście: po jednej na każdą różną pozycję GPS, a bez GPS — jedna, z najwyższego folderu.</summary>
    private static IEnumerable<PhotoItem> ChooseCopies(List<PhotoItem> cluster)
    {
        if (cluster.Count == 1) return cluster;
        var preferred = cluster
            .OrderBy(i => Depth(i.Path))                     // najwyżej w hierarchii folderów
            .ThenByDescending(i => i.GpsFromDevice)          // GPS z aparatu przed dopisanym
            .ThenByDescending(i => IsLocpt(i.Path))          // plik po zapisie lokalizacji przed oryginałem
            .ThenBy(i => i.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var withGps = preferred.Where(i => i.HasGps && !i.GpsError).ToList();
        if (withGps.Count == 0) return new[] { preferred[0] };

        var result = new List<PhotoItem>();
        foreach (var item in withGps)
            if (!result.Any(r => DistanceMeters(r.Gps!, item.Gps!) < SameGpsMeters))
                result.Add(item);
        return result;
    }

    private static string BaseName(string path)
    {
        var stem = Path.GetFileNameWithoutExtension(path);
        if (IsLocpt(path)) stem = stem[..^"_LOCPT".Length];
        return (stem + Path.GetExtension(path)).ToUpperInvariant();
    }

    private static bool IsLocpt(string path) =>
        Path.GetFileNameWithoutExtension(path).EndsWith("_LOCPT", StringComparison.OrdinalIgnoreCase);

    private static int Depth(string path) =>
        (Path.GetDirectoryName(path) ?? "").TrimEnd('\\', '/').Count(c => c is '\\' or '/');

    /// <summary>
    /// Skrót skompresowanych danych obrazu JPEG (od znacznika SOS do końca pliku), z pominięciem segmentów
    /// APPn/COM z EXIF, miniaturą itp. Null, gdy plik nie jest JPEG lub nie da się go odczytać.
    /// </summary>
    private static string? JpegImageHash(string path)
    {
        var ext = Path.GetExtension(path);
        if (!ext.Equals(".jpg", StringComparison.OrdinalIgnoreCase) && !ext.Equals(".jpeg", StringComparison.OrdinalIgnoreCase))
            return null;
        try
        {
            using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 16);
            if (fs.ReadByte() != 0xFF || fs.ReadByte() != 0xD8) return null;
            while (true)
            {
                var b = fs.ReadByte();
                if (b < 0) return null;
                if (b != 0xFF) continue;
                var marker = fs.ReadByte();
                while (marker == 0xFF) marker = fs.ReadByte();
                if (marker < 0) return null;
                if (marker is 0x01 or (>= 0xD0 and <= 0xD7)) continue;   // znaczniki bez długości
                var hi = fs.ReadByte(); var lo = fs.ReadByte();
                if (lo < 0) return null;
                var len = (hi << 8) | lo;
                if (marker == 0xDA)
                {
                    fs.Seek(-4, SeekOrigin.Current);                       // SOS z nagłówkiem + dane obrazu
                    return Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(fs));
                }
                if (len < 2) return null;
                fs.Seek(len - 2, SeekOrigin.Current);
            }
        }
        catch
        {
            return null;
        }
    }

    private static long? FileSize(string path)
    {
        try { return new FileInfo(path).Length; }
        catch { return null; }
    }

    private async void SkipDuplicatesMenu_Click(object sender, RoutedEventArgs e)
    {
        _settings.SkipDuplicates = SkipDuplicatesMenu.IsChecked;
        SettingsService.Save(_settings);
        await LoadFoldersAsync();
    }
}
