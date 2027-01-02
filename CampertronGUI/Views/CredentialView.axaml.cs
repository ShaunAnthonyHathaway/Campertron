using Avalonia.Controls;

namespace Campertron.Views
{
    // one secret of a provider in its editor: Pushover's two (v0.7.1's PR 4, D204), OpenClaw's hook token and the webhook's token (v0.7.2, D213, D214)
    public partial class CredentialView : UserControl
    {
        public CredentialView()
        {
            InitializeComponent();
        }
    }
}
