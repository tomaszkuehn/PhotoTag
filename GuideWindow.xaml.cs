using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace PhotoTag;

/// <summary>
/// Okienko przewodnika (niemodalne, nie zabiera klawiatury głównemu oknu — Enter i N działają dalej).
/// Logika kroków jest w MainWindow.Tour.cs; tu tylko wyświetlanie.
/// </summary>
public partial class GuideWindow : Window
{
    public sealed record GuideAction(string Label, Action Run, bool Primary = false);

    public sealed record GuideView(
        string Title, string Body, string? Hint, string? Note,
        int Index, int Total, bool CanBack, bool CanSkip,
        IReadOnlyList<GuideAction> Actions);

    public event Action? BackRequested;
    public event Action? SkipRequested;

    private string? _shownKey;

    public GuideWindow()
    {
        InitializeComponent();
        Services.ScreenFit.Apply(this);
    }

    public void Show(GuideView v)
    {
        var key = string.Join("\u0001", v.Title, v.Body, v.Hint, v.Note, v.Index, v.Total, v.CanBack, v.CanSkip,
            string.Join("|", v.Actions.Select(a => a.Label)));
        if (key == _shownKey) return;   // odświeżanie co chwilę — przebudowa tylko po zmianie
        _shownKey = key;

        TitleText.Text = v.Title;
        ProgressText.Text = v.Total > 0 ? $"krok {v.Index} z {v.Total}" : "";
        Progress.Maximum = Math.Max(1, v.Total);
        Progress.Value = v.Index;
        SetRich(BodyText, v.Body);
        HintText.Visibility = string.IsNullOrEmpty(v.Hint) ? Visibility.Collapsed : Visibility.Visible;
        SetRich(HintText, v.Hint ?? "");
        NoteText.Visibility = string.IsNullOrEmpty(v.Note) ? Visibility.Collapsed : Visibility.Visible;
        NoteText.Text = v.Note ?? "";
        BackBtn.Visibility = v.CanBack ? Visibility.Visible : Visibility.Hidden;
        SkipBtn.Visibility = v.CanSkip ? Visibility.Visible : Visibility.Collapsed;

        ActionPanel.Children.Clear();
        foreach (var a in v.Actions)
        {
            var b = new Button { Content = a.Label, FontWeight = a.Primary ? FontWeights.SemiBold : FontWeights.Normal };
            var run = a.Run;
            b.Click += (_, _) =>
            {
                ReturnFocus();
                run();
            };
            ActionPanel.Children.Add(b);
        }
        ActionPanel.Visibility = v.Actions.Count == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>Tekst z pogrubieniami w **gwiazdkach**.</summary>
    private static void SetRich(TextBlock tb, string text)
    {
        tb.Inlines.Clear();
        var parts = text.Split("**");
        for (int i = 0; i < parts.Length; i++)
        {
            if (parts[i].Length == 0) continue;
            tb.Inlines.Add(i % 2 == 1 ? new Bold(new Run(parts[i])) : new Run(parts[i]));
        }
    }

    /// <summary>Klawiatura z powrotem do głównego okna (Enter zapisuje, N — następne zdjęcie).</summary>
    private void ReturnFocus() => Owner?.Activate();

    private void BackBtn_Click(object sender, RoutedEventArgs e)
    {
        ReturnFocus();
        BackRequested?.Invoke();
    }

    private void SkipBtn_Click(object sender, RoutedEventArgs e)
    {
        ReturnFocus();
        SkipRequested?.Invoke();
    }

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();
}
