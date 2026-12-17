using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace Campertron.Views
{
    public partial class EmailSettingsView : UserControl
    {
        public EmailSettingsView()
        {
            InitializeComponent();
            ListRowFocus.Attach(this.FindControl<ItemsControl>("RecipientsList")!, "RecipientBox");
        }

        // Inside the guided setup (GuidedEditor) email's own switch is not shown: it is for Output Notifications only (D203),
        // which the guided setup doesn't set up (D202), and it keeps its value
        protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs Change)
        {
            base.OnPropertyChanged(Change);
            if (Change.Property == GuidedEditor.ContinueCommandProperty && GuidedEditor.IsGuided(this))
            {
                EmailEnabledPanel.SetValue(IsVisibleProperty, false, BindingPriority.Animation);
            }
        }
    }
}
