using System.Windows.Controls;

namespace MeetingRecorder.Controls;

/// <summary>
///     Presentation of a single audio source: device selector, mute, level meter and gain.
/// </summary>
public partial class AudioSourceControl : UserControl
{
    public AudioSourceControl()
    {
        InitializeComponent();
    }
}
