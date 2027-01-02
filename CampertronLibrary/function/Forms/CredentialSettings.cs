using CampertronLibrary.function.Base;
using System;

namespace CampertronLibrary.function.Forms
{
    // One secret of a notification provider in its settings form: Pushover's application token and user key (v0.7.1's PR 4,
    // D204) and, since v0.7.2 (D211), OpenClaw's hook token and the webhook's token (business-rules-settings §54, §57, §58). The file that holds it, the
    // plain text in the provider's settings file (write-only), what is stored or will be, and the removal of each. No value,
    // length or path is in any word of it.
    public abstract class CredentialSettings : FormObject
    {
        private protected CredentialSettings(string FileName, string Noun, TextSettingField File, TextSettingField Plain, string Variable, Func<bool> VariableIsSet)
        {
            SettingsFile = FileName;
            this.Noun = Noun;
            this.File = File;
            this.Plain = Plain;
            this.Variable = Variable;
            _VariableIsSet = VariableIsSet;
            RemoveFileCommand = new RelayCommand(RemoveFile, () => CanRemoveFile);
            RemoveCommand = new RelayCommand(Remove, () => CanRemove);
        }

        private readonly Func<bool> _VariableIsSet;
        private protected readonly string SettingsFile;
        // what it is called: "application token", "user key", "hook token"
        public string Noun { get; }
        public TextSettingField File { get; }
        public TextSettingField Plain { get; }

        // its environment variable and whether that is set where this program runs, yes or no only (ER-53): a host says it in
        // SecretVariableWording's words
        internal string Variable { get; }
        internal bool VariableIsSet => _VariableIsSet();

        // whether the settings file stores the secret, or what a save will do with it: never the value or its length
        public abstract string State { get; }

        public string ReplaceHelp => "To replace it, enter the new " + Noun + "; an empty box keeps what is stored.";
        public string RemoveLabel => "Remove the " + Noun;
        public string RemoveTip => "Takes the stored value out of " + SettingsFile + " when you save";
        public string RemoveFileLabel => "Stop using the " + Noun + " file";
        public string RemoveFileTip => "Takes the file out of " + SettingsFile + " when you save (the file itself is not deleted): the monitoring then uses the next source above";

        // the stored or entered secret can be taken out of the settings file
        public abstract bool CanRemove { get; }
        public RelayCommand RemoveCommand { get; }

        // its file's key is written (also empty): it can be taken out, so the monitoring uses the next source
        public abstract bool CanRemoveFile { get; }
        public RelayCommand RemoveFileCommand { get; }

        // takes the secret out of the settings file (an edit, saved with Save); its file, its variable and every other secret stay
        public abstract void Remove();

        // takes the file's line out of the settings file (an edit, saved with Save); the file itself is never touched
        public abstract void RemoveFile();
    }

    internal sealed class CredentialSettings<T> : CredentialSettings where T : class, new()
    {
        private readonly ProviderSettingsViewModel<T> _Form;

        internal CredentialSettings(ProviderSettingsViewModel<T> Form, string Noun, TextSettingField File, TextSettingField Plain, string Variable, Func<bool> VariableIsSet)
            : base(Form.FileName, Noun, File, Plain, Variable, VariableIsSet)
        {
            _Form = Form;
        }

        public override string State
        {
            get
            {
                if (!_Form.Session.IsChanged(Plain.Key))
                {
                    return IsText(_Form.Session.OriginalValue(Plain.Key)) ? "The " + Noun + " is stored in " + SettingsFile + ". It is never shown here."
                        : "No " + Noun + " is stored in " + SettingsFile + ".";
                }
                return IsText(_Form.Session.Value(Plain.Key))
                    ? "A new " + Noun + " was entered: Save writes it into " + SettingsFile + ". It is never shown here."
                    : "The " + Noun + " will be removed from " + SettingsFile + " when you save.";
            }
        }

        public override bool CanRemove => _Form.IsEditable && Plain.IsEditable && IsText(_Form.Session.Value(Plain.Key));
        public override bool CanRemoveFile => _Form.IsEditable && File.IsEditable && _Form.Session.InFile(File.Key) && !_Form.Session.IsRemoved(File.Key);

        public override void Remove()
        {
            if (CanRemove)
            {
                _Form.Edited(() =>
                {
                    Plain.Fill(string.Empty);
                    _Form.Session.Set(Plain.Key, null);
                });
            }
        }

        public override void RemoveFile()
        {
            if (CanRemoveFile)
            {
                _Form.Edited(() =>
                {
                    _Form.Session.Remove(File.Key);
                    File.Fill(string.Empty);
                });
            }
        }

        // D75: its file's metadata (never its contents), an error while the monitoring would read it
        internal void Refresh(bool InUse)
        {
            if (!_Form.Session.IsRemoved(File.Key))
            {
                SecretFileMessages.Show(File, _Form.Session.Value(File.Key) as string, Noun, InUse);
            }
            this.RaisePropertyChanged(nameof(State));
            this.RaisePropertyChanged(nameof(CanRemove));
            this.RaisePropertyChanged(nameof(CanRemoveFile));
            RemoveCommand.Refresh();
            RemoveFileCommand.Refresh();
        }

        private static bool IsText(object? Value) => Value is string Text && Text.Length > 0;
    }
}
