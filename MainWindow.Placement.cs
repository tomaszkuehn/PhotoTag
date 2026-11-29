using System.Windows;
using PhotoTag.Services;

namespace PhotoTag;

/// <summary>
/// Rozmiar i położenie okna: zapamiętywane przy zamknięciu, a przy starcie zawsze dopasowane do ekranu
/// (mały ekran / skalowanie 125–150 %, odłączony drugi monitor).
/// </summary>
public partial class MainWindow
{
    private void RestorePlacement()
    {
        WindowStartupLocation = WindowStartupLocation.Manual;
        var work = SystemParameters.WorkArea;                       // ekran główny bez paska zadań (DIP)
        var virt = new Rect(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop,
                            SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight);
        // jeden monitor: granicą jest obszar roboczy (bez paska zadań), przy kilku — cały pulpit
        if (Math.Abs(virt.Width - SystemParameters.PrimaryScreenWidth) < 1 &&
            Math.Abs(virt.Height - SystemParameters.PrimaryScreenHeight) < 1)
            virt = work;

        // minimalny rozmiar nie może być większy niż ekran
        MinWidth = Math.Min(MinWidth, work.Width);
        MinHeight = Math.Min(MinHeight, work.Height);

        var p = _settings.Window;
        if (p is { Width: > 0, Height: > 0 } && IsVisibleOnScreen(new Rect(p.Left, p.Top, p.Width, p.Height), virt))
        {
            Width = Math.Max(MinWidth, Math.Min(p.Width, virt.Width));
            Height = Math.Max(MinHeight, Math.Min(p.Height, virt.Height));
            Left = Math.Max(virt.Left, Math.Min(p.Left, virt.Right - Width));
            Top = Math.Max(virt.Top, Math.Min(p.Top, virt.Bottom - Height));
            if (p.Maximized) WindowState = WindowState.Maximized;
            return;
        }

        // domyślnie: 1500×900, ale nie więcej niż ekran główny; na małym ekranie od razu zmaksymalizowane
        Width = Math.Min(1500, work.Width);
        Height = Math.Min(900, work.Height);
        Left = work.Left + (work.Width - Width) / 2;
        Top = work.Top + (work.Height - Height) / 2;
        if (work.Width < 1400 || work.Height < 820) WindowState = WindowState.Maximized;
    }

    /// <summary>Pasek tytułu okna (górne 40 px, co najmniej 150 px szerokości) jest na którymś ekranie.</summary>
    private static bool IsVisibleOnScreen(Rect r, Rect virt)
    {
        var title = new Rect(r.Left, r.Top, r.Width, Math.Min(40, r.Height));
        title.Intersect(virt);
        return !title.IsEmpty && title.Width >= 150 && title.Height >= 20;
    }

    private void SavePlacement()
    {
        var b = WindowState == WindowState.Normal ? new Rect(Left, Top, ActualWidth, ActualHeight) : RestoreBounds;
        if (b.IsEmpty || b.Width <= 0 || b.Height <= 0) return;
        _settings.Window = new WindowPlacement(Math.Round(b.Left), Math.Round(b.Top), Math.Round(b.Width),
            Math.Round(b.Height), WindowState == WindowState.Maximized);
        SettingsService.Save(_settings);
    }
}
