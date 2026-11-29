using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using PhotoTag.Models;
using PhotoTag.Services;

namespace PhotoTag;

/// <summary>
/// Przewodnik krok po kroku: wczytanie zdjęć → (ślad GPS / folder z telefonu) → automatyczne uzupełnienie →
/// wybór zdjęcia → kliknięcie na mapie → zapis, w pętli aż do końca. Okienko podświetla właściwy przycisk
/// i samo przechodzi dalej, gdy krok zostanie wykonany (stan programu sprawdzany co 0,4 s).
/// </summary>
public partial class MainWindow
{
    private enum TourStep { Folder = 1, Helpers, Auto, Select, Map, Save, Done }
    private const int TourTotal = 6;

    private GuideWindow? _tour;
    private DispatcherTimer? _tourTimer;
    private TourStep _tourStep;
    private bool _tourByBack;
    private string? _tourNote;
    private int _tourItemsMark, _tourUndoMark, _tourTrackMark, _tourRefMark, _tourNoGpsMark;
    private string _tourFoldersMark = "";
    private GeoPoint? _tourPendingMark;
    private PhotoItem? _tourPhoto;
    private (int, int, int, int)? _tourAutoKey;
    private int _tourAutoCount;
    private readonly List<HighlightAdorner> _tourMarks = new();
    private UIElement[] _tourMarkTargets = Array.Empty<UIElement>();

    private void TourMenu_Click(object sender, RoutedEventArgs e) => StartTour();

    private void StartTour()
    {
        if (_tour is not null)
        {
            _tour.Activate();
            return;
        }
        _startWindow?.Close();

        _tour = new GuideWindow { Owner = this };
        _tour.BackRequested += TourBack;
        _tour.SkipRequested += TourSkip;
        _tour.ContentRendered += (_, _) => PlaceTour();
        _tour.SizeChanged += (_, _) => KeepTourOnScreen();
        _tour.Closed += (_, _) =>
        {
            _tourTimer?.Stop();
            _tourTimer = null;
            SetTourMarks();
            _tour = null;
        };
        _tourNote = null;
        TourEnter(TourStep.Folder, byBack: false);
        TourTick();
        _tour.Show();

        _tourTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        _tourTimer.Tick += (_, _) => TourTick();
        _tourTimer.Start();
    }

    /// <summary>Prawy dolny róg głównego okna — nad dołem mapy, nie zasłania listy ani przycisków.</summary>
    private void PlaceTour()
    {
        if (_tour is null || OwnerClientRect() is not { } r) return;
        _tour.Left = r.Right - _tour.ActualWidth - 24;
        _tour.Top = r.Bottom - _tour.ActualHeight - 48;
        KeepTourOnScreen();
    }

    private void KeepTourOnScreen()
    {
        if (_tour is null || !_tour.IsLoaded || OwnerClientRect() is not { } r) return;
        if (_tour.Top + _tour.ActualHeight > r.Bottom - 8)
            _tour.Top = Math.Max(r.Top, r.Bottom - _tour.ActualHeight - 8);
    }

    /// <summary>Obszar klienta głównego okna w jednostkach WPF (działa też po maksymalizacji i na drugim monitorze).</summary>
    private Rect? OwnerClientRect()
    {
        if (PresentationSource.FromVisual(this)?.CompositionTarget is not { } target) return null;
        var m = target.TransformFromDevice;
        return new Rect(m.Transform(PointToScreen(new Point(0, 0))),
                        m.Transform(PointToScreen(new Point(ActualWidth, ActualHeight))));
    }

    // ---------------------------------------------------------------- przejścia

    private void TourEnter(TourStep step, bool byBack)
    {
        _tourStep = step;
        _tourByBack = byBack;
        _tourItemsMark = _items.Count;
        _tourFoldersMark = string.Join("|", _settings.Folders);
        _tourUndoMark = _undo.Count;
        _tourTrackMark = _settings.TrackFiles.Count;
        _tourRefMark = _settings.ReferenceFolders.Count;
        _tourNoGpsMark = TourNoGps();
        _tourPendingMark = _pending;
        _tourPhoto = _current;
    }

    private void TourGo(TourStep next, string? note = null)
    {
        _tourNote = note;
        TourEnter(next, byBack: false);
        TourTick();
    }

    private void TourBack()
    {
        var prev = _tourStep switch
        {
            TourStep.Helpers => TourStep.Folder,
            TourStep.Auto => TourStep.Helpers,
            TourStep.Select => TourAutoCount() > 0 ? TourStep.Auto : TourStep.Helpers,
            TourStep.Map => TourStep.Select,
            TourStep.Save => TourStep.Map,
            TourStep.Done => TourStep.Select,
            _ => _tourStep
        };
        _tourNote = null;
        TourEnter(prev, byBack: true);
        TourTick();
    }

    private void TourSkip()
    {
        if (_tourStep == TourStep.Helpers) TourGo(TourStep.Auto);
        else if (_tourStep == TourStep.Auto) TourGo(TourStep.Select);
    }

    private int TourNoGps() => _items.Count(i => !i.HasGps && !i.GpsError);

    /// <summary>Ile zdjęć bez GPS da się uzupełnić automatycznie (liczone tylko po zmianie danych).</summary>
    private int TourAutoCount()
    {
        var key = (_items.Count, TourNoGps(), _settings.TrackFiles.Count, _refItems.Count);
        if (_tourAutoKey != key)
        {
            _tourAutoKey = key;
            _tourAutoCount = _items.Count(i => !i.HasGps && !i.GpsError && i.HasValidDate && GetEstimate(i) is not null);
        }
        return _tourAutoCount;
    }

    private static GuideWindow.GuideAction Act(string label, Action run, bool primary = false) => new(label, run, primary);

    private static void TourClick(ButtonBase b) => b.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    // ---------------------------------------------------------------- kroki

    private void TourTick()
    {
        if (_tour is null) return;
        var busy = _scanCts is not null;
        var noGps = TourNoGps();
        var actions = new List<GuideWindow.GuideAction>();
        string title, body;
        string? hint = null;
        var canSkip = false;
        UIElement[] marks;

        switch (_tourStep)
        {
            case TourStep.Folder:
            {
                var changed = _tourItemsMark == 0 || string.Join("|", _settings.Folders) != _tourFoldersMark;
                if (!busy && _items.Count > 0 && changed)
                {
                    TourGo(TourStep.Helpers, $"✓ Wczytano zdjęć: {_items.Count} (bez lokalizacji: {noGps}).");
                    return;
                }
                title = "Wczytaj zdjęcia";
                body = busy
                    ? "Wczytuję zdjęcia… poczekaj chwilę."
                    : _items.Count == 0
                        ? "Kliknij **Otwórz folder…** (podświetlony u góry) i wskaż folder ze zdjęciami, np. z jednego wyjazdu. " +
                          "Folder możesz też przeciągnąć na okno programu."
                        : $"Wczytane są już zdjęcia ({_items.Count}, bez lokalizacji: {noGps}). " +
                          "Kliknij **Dalej**, aby je opisać, albo wybierz inny folder.";
                hint = "Zdjęcia są w podfolderach? Zaznacz „z podfolderami”. Oryginały nie są zmieniane — " +
                       "program zapisuje kopie z dopiskiem _LOCPT.";
                actions.Add(Act("Wybierz folder…", () => _ = OpenFolderAsync(add: false), _items.Count == 0));
                if (_items.Count > 0 && !busy)
                    actions.Add(Act("Dalej →", () => TourGo(TourStep.Helpers), primary: true));
                marks = new UIElement[] { OpenFolderBtn };
                break;
            }

            case TourStep.Helpers:
            {
                var tracks = _settings.TrackFiles.Count;
                var refs = _settings.ReferenceFolders.Count;
                if (!busy && (tracks > _tourTrackMark || refs > _tourRefMark))
                {
                    TourGo(TourStep.Auto, tracks > _tourTrackMark ? "✓ Wczytano ślad GPS." : "✓ Dodano folder ze zdjęciami z lokalizacją.");
                    return;
                }
                title = "Ślad GPS lub zdjęcia z telefonu";
                body = "To krok opcjonalny. Jeśli masz **ślad GPS** (plik GPX/KML z zegarka, aplikacji sportowej " +
                       "lub historii lokalizacji Google) albo **zdjęcia z telefonu z lokalizacją** z tego samego czasu, " +
                       "wczytaj je — program sam wyznaczy miejsca zdjęć z aparatu.\nNie masz? Kliknij **Pomiń krok**.";
                if (tracks + refs > 0)
                    hint = $"Już wczytane: ślady GPS: {tracks}, foldery z telefonu (referencyjne): {refs}.";
                actions.Add(Act("Wczytaj ślad GPS…", () => _ = LoadTrackAsync()));
                actions.Add(Act("Dodaj folder z telefonu…", () => _ = AddRefFolderAsync()));
                if (tracks + refs > 0)
                    actions.Add(Act("Dalej →", () => TourGo(TourStep.Auto), primary: true));
                canSkip = true;
                marks = new UIElement[] { LoadTrackBtn, AddRefFolderBtn };
                break;
            }

            case TourStep.Auto:
            {
                if (busy)
                {
                    title = "Uzupełnij automatycznie";
                    body = "Wczytuję dane… poczekaj chwilę.";
                    marks = Array.Empty<UIElement>();
                    break;
                }
                if (_undo.Count > _tourUndoMark)
                {
                    var done = Math.Max(0, _tourNoGpsMark - noGps);
                    TourGo(TourStep.Select, $"✓ Uzupełniono automatycznie: {done}.");
                    return;
                }
                var n = TourAutoCount();
                if (n == 0 && !_tourByBack)
                {
                    TourEnter(TourStep.Select, byBack: false);   // nie ma czego uzupełniać — krok pomijany po cichu
                    TourTick();
                    return;
                }
                title = "Uzupełnij automatycznie";
                body = n == 0
                    ? "Teraz nie ma zdjęć, których lokalizację da się wyznaczyć automatycznie. Kliknij **Pomiń krok**."
                    : $"Program może sam wyznaczyć lokalizację **{n}** zdjęć (ze śladu GPS albo z sąsiednich w czasie " +
                      "zdjęć z lokalizacją). Kliknij **Uzupełnij automatycznie** i potwierdź.";
                hint = "Zapis można cofnąć (Ctrl+Z albo „Cofnij zapis”). Pozostałe zdjęcia opiszesz ręcznie w kolejnych krokach.";
                if (n > 0)
                    actions.Add(Act("Uzupełnij automatycznie", () => TourClick(InterpolateButton), primary: true));
                canSkip = true;
                marks = new UIElement[] { InterpolateButton };
                break;
            }

            case TourStep.Select:
            {
                if (!busy && noGps == 0 && _items.Count > 0)
                {
                    TourGo(TourStep.Done, _tourNote);
                    return;
                }
                if (!busy && _current is { HasGps: false, GpsError: false } &&
                    (!_tourByBack || !ReferenceEquals(_current, _tourPhoto)))
                {
                    TourGo(TourStep.Map, _tourNote);
                    return;
                }
                title = "Wybierz zdjęcie bez lokalizacji";
                body = $"Zdjęcia bez lokalizacji mają na liście **pomarańczowoczerwoną ramkę** (zostało: {noGps}). " +
                       "Kliknij jedno z nich albo naciśnij **N** — program pokaże następne bez GPS.";
                hint = _gpsFilter == 1
                    ? "Uwaga: filtr „Pokaż:” ukrywa teraz zdjęcia bez lokalizacji — przełącz go na wszystkie."
                    : "Kilka zdjęć z tego samego miejsca? Zaznacz je razem (Ctrl lub Shift + kliknięcie) — " +
                      "zapiszesz jedno miejsce dla wszystkich.";
                actions.Add(Act("Pokaż następne bez GPS (N)", () => SelectNextWithoutGps(false), primary: true));
                marks = new UIElement[] { PhotoList };
                break;
            }

            case TourStep.Map:
            {
                if (busy) { title = "Wskaż miejsce na mapie"; body = "Wczytuję zdjęcia…"; marks = Array.Empty<UIElement>(); break; }
                if (_current is not { HasGps: false, GpsError: false })
                {
                    TourEnter(TourStep.Select, byBack: false);
                    TourTick();
                    return;
                }
                if (_pending is not null && !ReferenceEquals(_pending, _tourPendingMark))
                {
                    TourGo(TourStep.Save);
                    return;
                }
                var sel = PhotoList.SelectedItems.Count;
                title = "Wskaż miejsce na mapie";
                body = (sel > 1 ? $"Zaznaczono **{sel} zdjęć**. " : $"Zdjęcie **{_current.FileName}** ({_current.DateText}). ") +
                       "Znajdź na mapie miejsce, w którym zostało zrobione, i **kliknij** je — pojawi się znacznik.";
                hint = "Kółkiem myszy przybliżasz i oddalasz, przeciągnięciem przesuwasz mapę. Adres lub nazwę miejsca " +
                       "wpiszesz w polu wyszukiwania na mapie. Podgląd zdjęcia jest obok mapy.";
                marks = new UIElement[] { MapView };
                break;
            }

            case TourStep.Save:
            {
                if (_undo.Count > _tourUndoMark)
                {
                    TourGo(TourStep.Select, "✓ Zapisano lokalizację. Teraz następne zdjęcie.");
                    return;
                }
                if (!busy && _current is not { HasGps: false, GpsError: false })
                {
                    TourEnter(TourStep.Select, byBack: false);
                    TourTick();
                    return;
                }
                title = "Zapisz lokalizację";
                body = "Sprawdź, czy znacznik stoi we właściwym miejscu (kliknięcie w inne miejsce go przesunie), " +
                       "i naciśnij **Enter** albo **Zapisz lokalizację**.";
                hint = ApplyAllCheck.IsChecked == true
                    ? "Uwaga: zaznaczone jest „wszystkie bez GPS” — punkt trafi do WSZYSTKICH zdjęć bez lokalizacji."
                    : "Program zapisze kopię zdjęcia z dopiskiem _LOCPT (oryginał zostaje). Pomyłkę cofniesz klawiszami Ctrl+Z.";
                actions.Add(Act("Zapisz lokalizację (Enter)", () => TourClick(ApplyButton), primary: true));
                marks = new UIElement[] { ApplyButton };
                break;
            }

            default: // Done
            {
                title = "Gotowe!";
                if (noGps > 0 && !busy)
                {
                    body = $"Zostały jeszcze zdjęcia bez lokalizacji: {noGps}. Możesz je opisać teraz albo zakończyć przewodnik.";
                    actions.Add(Act("Opisz pozostałe", () => TourGo(TourStep.Select), primary: true));
                }
                else
                {
                    body = "Wszystkie zdjęcia mają lokalizację. Zapisane kopie mają w nazwie dopisek **_LOCPT** " +
                           "i leżą obok oryginałów — na mapie widać teraz wszystkie zdjęcia.";
                }
                hint = "Przewodnik uruchomisz ponownie z menu Pomoc → Przewodnik krok po kroku.";
                actions.Add(Act("Zakończ", () => _tour?.Close(), primary: noGps == 0));
                marks = Array.Empty<UIElement>();
                break;
            }
        }

        _tour.Show(new GuideWindow.GuideView(
            title, body, hint, _tourNote,
            Index: Math.Min((int)_tourStep, TourTotal), Total: TourTotal,
            CanBack: _tourStep is not TourStep.Folder && !(_tourStep == TourStep.Done && noGps == 0),
            CanSkip: canSkip, Actions: actions));
        SetTourMarks(marks);
    }

    /// <summary>Podświetla wskazane elementy (pulsująca ramka); bez argumentów — zdejmuje podświetlenie.</summary>
    private void SetTourMarks(params UIElement[] targets)
    {
        if (targets.SequenceEqual(_tourMarkTargets) && _tourMarks.Count == targets.Count(t => t.IsVisible) &&
            _tourMarks.All(a => VisualTreeHelper.GetParent(a) is not null)) return;
        foreach (var a in _tourMarks) a.Remove();
        _tourMarks.Clear();
        _tourMarkTargets = targets;
        foreach (var t in targets)
            if (t.IsVisible && HighlightAdorner.Add(t) is { } a)
                _tourMarks.Add(a);
    }
}
