using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Campertron.ViewModels;
using System;
using System.ComponentModel;
using System.Threading.Tasks;

namespace Campertron.Views
{
    // Settings > System > Export and Import (v0.4.0's phase 18, D138): the card's file dialogs are the platform's own (Avalonia's
    // StorageProvider of the window): a save dialog with the suggested name (its own question about an existing file is off: the
    // card asks, by its Replace check box, No by default) and an open dialog for one file of any name (a package is recognized by
    // its content). A dialog the platform does not give, or a file that is not on this computer (no local path), is said in fixed
    // words; a cancelled one changes nothing. Nothing here reads or writes a file: the card's view model hands the chosen path to
    // the transfer core. Focus: a step's heading when it opens, Don't apply when the question opens, the result when it is shown;
    // Escape is Don't apply in the question and Cancel elsewhere (never while a step runs).
    public partial class TransferView : UserControl
    {
        private TransferViewModel? _Observed;

        public TransferView()
        {
            InitializeComponent();
            AddHandler(KeyDownEvent, CardKeyDown, RoutingStrategies.Tunnel);
        }

        protected override void OnDataContextChanged(EventArgs e)
        {
            base.OnDataContextChanged(e);
            if (_Observed != null)
            {
                _Observed.PropertyChanged -= ViewModel_PropertyChanged;
                _Observed.FocusField -= FocusNamed;
                _Observed.PickSave = null;
                _Observed.PickOpen = null;
                _Observed.CopyText = null;
            }
            _Observed = DataContext as TransferViewModel;
            if (_Observed != null)
            {
                _Observed.PropertyChanged += ViewModel_PropertyChanged;
                _Observed.FocusField += FocusNamed;
                _Observed.PickSave = PickSave;
                _Observed.PickOpen = PickOpen;
                // since v0.4.0's phase 22b (D151): a deliberate copy of Beam's code, address or port, never by itself
                _Observed.CopyText = Text => CampgroundDetailsView.CopyTextAsync(TopLevel.GetTopLevel(this)?.Clipboard, Text);
            }
        }

        // the window's StorageProvider, or null where the platform gives none
        private IStorageProvider? Storage() => TopLevel.GetTopLevel(this)?.StorageProvider;

        private async Task<TransferPick> PickSave()
        {
            IStorageProvider? Provider = Storage();
            if (Provider == null || !Provider.CanSave)
            {
                return new TransferPick(TransferPickKind.Unavailable);
            }
            IStorageFile? File;
            try
            {
                File = await Provider.SaveFilePickerAsync(new FilePickerSaveOptions
                {
                    Title = DesktopTransferWording.ExportPickerTitle,
                    SuggestedFileName = TransferViewModel.SuggestedFileName,
                    ShowOverwritePrompt = false
                });
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                // the platform's dialog failed: no dialog here (its message is never shown)
                return new TransferPick(TransferPickKind.Unavailable);
            }
            return Chosen(File);
        }

        private async Task<TransferPick> PickOpen()
        {
            IStorageProvider? Provider = Storage();
            if (Provider == null || !Provider.CanOpen)
            {
                return new TransferPick(TransferPickKind.Unavailable);
            }
            IStorageFile? File;
            try
            {
                var Files = await Provider.OpenFilePickerAsync(new FilePickerOpenOptions
                {
                    Title = DesktopTransferWording.ImportPickerTitle,
                    AllowMultiple = false
                });
                File = Files.Count > 0 ? Files[0] : null;
                for (int At = 1; At < Files.Count; At++)
                {
                    Files[At].Dispose();
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return new TransferPick(TransferPickKind.Unavailable);
            }
            return Chosen(File);
        }

        // the dialog's file as a path on this computer, or what it was instead
        private static TransferPick Chosen(IStorageFile? File)
        {
            if (File == null)
            {
                return new TransferPick(TransferPickKind.Cancelled);
            }
            using (File)
            {
                string? Local = File.TryGetLocalPath();
                return string.IsNullOrEmpty(Local) ? new TransferPick(TransferPickKind.NotLocal) : new TransferPick(TransferPickKind.Chosen, Local);
            }
        }

        private void ViewModel_PropertyChanged(object? Sender, PropertyChangedEventArgs e)
        {
            if (_Observed == null)
            {
                return;
            }
            switch (e.PropertyName)
            {
                case nameof(TransferViewModel.Stage):
                    if (_Observed.IsImportResult || _Observed.IsExportResult || _Observed.IsBeamSendResult || _Observed.IsBeamReceiveResult)
                    {
                        FocusLater(_Observed.IsManualRecovery ? ManualRecoveryBlock : TransferResultBlock);
                    }
                    else if (_Observed.IsStart)
                    {
                        FocusLater(ExportSettingsButton);
                    }
                    else
                    {
                        FocusLater(TransferStepHeading);
                    }
                    break;
                case nameof(TransferViewModel.IsConfirmingApply):
                    FocusLater(_Observed.IsConfirmingApply ? DontApplyButton : ApplyButton);
                    break;
                case nameof(TransferViewModel.IsConfirmingSend):
                    FocusLater(_Observed.IsConfirmingSend ? DontSendButton : SendButton);
                    break;
                case nameof(TransferViewModel.Problem) when _Observed.HasProblem:
                    FocusLater(TransferProblemBlock);
                    break;
                case nameof(TransferViewModel.Notice) when _Observed.HasNotice:
                    FocusLater(TransferNoticeBlock);
                    break;
            }
        }

        // Escape: Don't apply in the question, else Cancel before a write; never while a step runs
        private void CardKeyDown(object? Sender, KeyEventArgs e)
        {
            if (e.Key != Key.Escape || e.KeyModifiers != KeyModifiers.None || _Observed == null || _Observed.IsBusy)
            {
                return;
            }
            if (_Observed.IsConfirmingApply)
            {
                _Observed.DontApply();
                e.Handled = true;
            }
            else if (_Observed.IsConfirmingSend)
            {
                _Observed.DontSend();
                e.Handled = true;
            }
            else if (!_Observed.IsStart)
            {
                _Observed.Cancel();
                e.Handled = true;
            }
        }

        // a field the card names (Beam's field with a problem, the spelled code): it takes the focus
        private void FocusNamed(string Name)
        {
            if (this.FindControl<Control>(Name) is Control Target)
            {
                FocusLater(Target);
            }
        }

        // after the layout has shown the target (a control that is not visible yet can't take the focus)
        private static void FocusLater(Control Target)
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (Target.IsEffectivelyVisible && Target.IsEffectivelyEnabled)
                {
                    Target.Focus(NavigationMethod.Tab);
                }
            }, DispatcherPriority.Loaded);
        }
    }
}
