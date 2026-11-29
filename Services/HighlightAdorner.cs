using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace PhotoTag.Services;

/// <summary>Pulsująca pomarańczowa ramka wokół elementu wskazanego przez przewodnik.</summary>
public sealed class HighlightAdorner : Adorner
{
    private static readonly Pen Pen = CreatePen();

    private HighlightAdorner(UIElement element) : base(element)
    {
        IsHitTestVisible = false;
        BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0.35, TimeSpan.FromMilliseconds(700))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever
        });
    }

    private static Pen CreatePen()
    {
        var p = new Pen(new SolidColorBrush(Color.FromRgb(0xE8, 0x73, 0x0C)), 3);
        p.Freeze();
        return p;
    }

    protected override void OnRender(DrawingContext dc)
    {
        var r = new Rect(AdornedElement.RenderSize);
        r.Inflate(3, 3);   // na zewnątrz — mapa (WebView2) zasłania wszystko, co rysowane na niej
        dc.DrawRoundedRectangle(null, Pen, r, 4, 4);
    }

    public static HighlightAdorner? Add(UIElement? element)
    {
        if (element is null || AdornerLayer.GetAdornerLayer(element) is not { } layer) return null;
        var a = new HighlightAdorner(element);
        layer.Add(a);
        return a;
    }

    public void Remove() => AdornerLayer.GetAdornerLayer(AdornedElement)?.Remove(this);
}
