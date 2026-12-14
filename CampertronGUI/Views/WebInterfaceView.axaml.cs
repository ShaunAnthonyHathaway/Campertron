using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Avalonia.Threading;
using Campertron.ViewModels;
using System;

namespace Campertron.Views
{
    // Settings > System > Web interface (v0.7.0's PR C, D197): the card's clipboard is the window's (a deliberate copy of the address or
    // the setup code, never by itself); the browser is the application's (DesktopWebHost, through the window's launcher). The spelled
    // setup code takes the focus when Spell the setup code shows it. Since PR D (D198) the confirmation without a password on the local
    // network takes the focus on Don't start when it opens, Escape in it is Don't start, and when it closes with the focus in it the
    // focus goes to Start (or, once started, to Stop).
    public partial class WebInterfaceView : UserControl
    {
        private WebInterfaceViewModel? _Observed;

        public WebInterfaceView()
        {
            InitializeComponent();
            WebNoPasswordConfirmation.AddHandler(KeyDownEvent, ConfirmationKeyDown, Avalonia.Interactivity.RoutingStrategies.Tunnel);
        }

        private void ConfirmationKeyDown(object? Sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape && e.KeyModifiers == KeyModifiers.None && _Observed?.IsConfirmingNoPassword == true)
            {
                _Observed.CancelNoPassword();
                e.Handled = true;
            }
        }

        // the question opened: Don't start; it closed with the focus in it: Start, else Stop (a start taken meanwhile)
        private void ConfirmationChanged(bool Open)
        {
            if (Open)
            {
                FocusNamed("CancelNoPasswordButton");
                return;
            }
            if (TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() is Visual Focused && WebNoPasswordConfirmation.IsVisualAncestorOf(Focused))
            {
                FocusNamed(_Observed?.CanStart == true ? "StartWebInterfaceButton" : "StopWebInterfaceButton");
            }
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (_Observed != null)
            {
                _Observed.FocusField -= FocusNamed;
                _Observed.ConfirmationChanged -= ConfirmationChanged;
                _Observed.CopyText = null;
            }
            _Observed = DataContext as WebInterfaceViewModel;
            if (_Observed != null)
            {
                _Observed.FocusField += FocusNamed;
                _Observed.ConfirmationChanged += ConfirmationChanged;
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
