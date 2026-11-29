using System.Windows;

namespace PhotoTag.Services;

/// <summary>Okna o stałym rozmiarze nie mogą być większe niż obszar roboczy ekranu (laptop, skalowanie 125–150 %).</summary>
public static class ScreenFit
{
    /// <summary>Wywołać w konstruktorze po InitializeComponent.</summary>
    public static void Apply(Window w)
    {
        var work = SystemParameters.WorkArea;
        var maxW = Math.Floor(work.Width * 0.96);
        var maxH = Math.Floor(work.Height * 0.96);
        w.MinWidth = Math.Min(w.MinWidth, maxW);
        w.MinHeight = Math.Min(w.MinHeight, maxH);
        if (w.SizeToContent is SizeToContent.Height or SizeToContent.WidthAndHeight)
            w.MaxHeight = Math.Min(w.MaxHeight, maxH);       // zawartość dłuższa niż ekran → przewijanie / przycięcie
        else if (!double.IsNaN(w.Height))
            w.Height = Math.Min(w.Height, maxH);
        if (w.SizeToContent is SizeToContent.Width or SizeToContent.WidthAndHeight)
            w.MaxWidth = Math.Min(w.MaxWidth, maxW);
        else if (!double.IsNaN(w.Width))
            w.Width = Math.Min(w.Width, maxW);
    }
}
