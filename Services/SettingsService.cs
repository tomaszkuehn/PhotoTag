using System.IO;
using System.Text.Json;

namespace PhotoTag.Services;

public sealed record SavedPlace(string Name, double Lat, double Lng);

/// <summary>Położenie i rozmiar okna (DIP) przy ostatnim zamknięciu.</summary>
public sealed record WindowPlacement(double Left, double Top, double Width, double Height, bool Maximized);

public sealed class AppSettings
{
    /// <summary>Starsze wersje: jeden folder. Teraz tylko do migracji — patrz <see cref="Folders"/>.</summary>
    public string? LastFolder { get; set; }
    /// <summary>Wczytane foldery ze zdjęciami (lista zdjęć łączy wszystkie).</summary>
    public List<string> Folders { get; set; } = new();
    /// <summary>Skanowanie folderów ze zdjęciami razem z podfolderami.</summary>
    public bool IncludeSubfolders { get; set; }
    /// <summary>Kreator „Jak zacząć” przy starcie, gdy nie ma wczytanych folderów.</summary>
    public bool ShowStartGuide { get; set; } = true;
    public List<string> ReferenceFolders { get; set; } = new();
    public List<string> TrackFiles { get; set; } = new();
    /// <summary>Przesunięcie zegara aparatu w sekundach (czas poprawny = czas EXIF + przesunięcie).</summary>
    public Dictionary<string, double> ClockOffsets { get; set; } = new();
    public List<SavedPlace> Favorites { get; set; } = new();
    public List<SavedPlace> Recents { get; set; } = new();
    public int SessionGapMinutes { get; set; } = 30;
    /// <summary>Szerokość listy zdjęć (px) ustawiona przeciągnięciem podziału; null = domyślna.</summary>
    public double? PhotoListWidth { get; set; }
    /// <summary>Ukrywanie duplikatów (to samo zdjęcie w kilku folderach) — zostaje kopia z GPS albo z najwyższego folderu.</summary>
    public bool SkipDuplicates { get; set; } = true;
    public WindowPlacement? Window { get; set; }
    /// <summary>Ręcznie ustawiony czas lokalny zdjęcia (ścieżka → czas), np. po przesunięciu na liście.</summary>
    public Dictionary<string, DateTime> TimeOverrides
    {
        get => _timeOverrides;
        set => _timeOverrides = new Dictionary<string, DateTime>(value, StringComparer.OrdinalIgnoreCase);
    }
    private Dictionary<string, DateTime> _timeOverrides = new(StringComparer.OrdinalIgnoreCase);
}

public static class SettingsService
{
    private static readonly string Dir =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "PhotoTag");
    private static readonly string FilePath = Path.Combine(Dir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
        }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Dir);
            // zapis przez plik tymczasowy — przerwany zapis nie zniszczy ustawień (ulubione, korekty zegara)
            var tmp = FilePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, FilePath, overwrite: true);
        }
        catch
        {
        }
    }
}
