using System.Windows;
using DiskpartManager.Core.Safety;
using DiskpartManager.Services;

namespace DiskpartManager.Views;

/// <summary>
/// The last step before any change. Destructive operations need the exact phrase typed (the button stays off until it
/// matches), plus a Windows acknowledgement on the Windows disk. Cancel is the default button, so Enter never confirms.
/// </summary>
public partial class ConfirmDialog : Window
{
    private readonly SafetyVerdict _verdict;

    public ConfirmDialog(ConfirmationRequest request)
    {
        InitializeComponent();
        _verdict = request.Verdict;

        Title = request.Title;
        TitleText.Text = request.Title;
        SummaryText.Text = request.Summary;
        WarningList.ItemsSource = request.Verdict.Warnings;
        ScriptBox.Text = request.Script.TrimEnd();
        PhraseRun.Text = request.Verdict.ConfirmationPhrase;

        bool simple = request.Verdict.Confirmation == ConfirmationLevel.Simple;
        PhrasePanel.Visibility = simple ? Visibility.Collapsed : Visibility.Visible;
        WindowsAckPanel.Visibility = request.Verdict.Confirmation == ConfirmationLevel.TypedPhraseAndWindowsAcknowledgement
            ? Visibility.Visible
            : Visibility.Collapsed;

        if (simple)
        {
            IconGlyph.Text = ""; // info
            IconGlyph.Foreground = (System.Windows.Media.Brush)FindResource("AccentBrush");
            ConfirmButton.Style = (Style)FindResource("PrimaryButton");
        }

        ConfirmButton.Content = request.Title;
        Input_Changed(this, new RoutedEventArgs());
        Loaded += (_, _) => (simple ? (UIElement)ConfirmButton : PhraseBox).Focus();
    }

    private bool IsSatisfied() => _verdict.Confirmation switch
    {
        ConfirmationLevel.Simple => true,
        ConfirmationLevel.TypedPhrase => SafetyPolicy.PhraseMatches(_verdict.ConfirmationPhrase, PhraseBox.Text),
        ConfirmationLevel.TypedPhraseAndWindowsAcknowledgement =>
            SafetyPolicy.PhraseMatches(_verdict.ConfirmationPhrase, PhraseBox.Text) && WindowsAck.IsChecked == true,
        _ => false,
    };

    private void Input_Changed(object sender, RoutedEventArgs e)
    {
        if (ConfirmButton is not null)
        {
            ConfirmButton.IsEnabled = _verdict is not null && _verdict.IsAllowed && IsSatisfied();
        }
    }

    private void Confirm_Click(object sender, RoutedEventArgs e)
    {
        if (!IsSatisfied())
        {
            return;
        }

        DialogResult = true;
    }
}
