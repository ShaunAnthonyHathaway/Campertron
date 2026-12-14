using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;
using Campertron.ViewModels;
using System;

namespace Campertron.Views
{
    // Settings > System > Web interface (v0.7.0's PR C, D197): the card's clipboard is the window's (a deliberate copy of the address or
    // the setup code, never by itself); the browser is the application's (DesktopWebHost, through the window's launcher). The spelled
    // setup code takes the focus when Spell the setup code shows it.
    public partial class WebInterfaceView : UserControl
    {
        private WebInterfaceViewModel? _Observed;

        public WebInterfaceView()
        {
            InitializeComponent();
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (_Observed != null)
            {
                _Observed.FocusField -= FocusNamed;
                _Observed.CopyText = null;
            }
            _Observed = DataContext as WebInterfaceViewModel;
            if (_Observed != null)
            {
                _Observed.FocusField += FocusNamed;
                _Observed.CopyText = Text => CampgroundDetailsView.CopyTextAsync(TopLevel.GetTopLevel(this)?.Clipboard, Text);
            }
        }

        // after the layout has shown it (a control that is not visible yet can't take the focus)
        private void FocusNamed(string Name)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (this.FindControl<Control>(Name) is Control Target && Target.IsEffectivelyVisible)
                {
                    Target.Focus(NavigationMethod.Tab);
                }
            }, DispatcherPriority.Loaded);
        }
    }
}
