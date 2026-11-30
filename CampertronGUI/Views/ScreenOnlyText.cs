using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using System;

namespace Campertron.Views
{
    // A text for the screen only (v0.4.0's phase 22b, D151): Beam's pairing code as the receiver shows it. Its automation peer gives
    // no name, no text and no element of the control or content view, so an ordinary accessibility tree (a screen reader's, an
    // automation dump's) never holds the code; the card's Spell the pairing code is the explicit, deliberate way for a screen reader
    // user to hear it (it shows the code once more, character by character, in an ordinary focusable text, only on that request).
    public class ScreenOnlyText : TextBlock
    {
        public ScreenOnlyText()
        {
            AutomationProperties.SetAccessibilityView(this, AccessibilityView.Raw);
        }

        protected override Type StyleKeyOverride => typeof(TextBlock);

        protected override AutomationPeer OnCreateAutomationPeer() => new ScreenOnlyTextAutomationPeer(this);
    }

    public sealed class ScreenOnlyTextAutomationPeer : ControlAutomationPeer
    {
        public ScreenOnlyTextAutomationPeer(ScreenOnlyText Owner) : base(Owner)
        {
        }

        protected override string? GetNameCore() => string.Empty;
        protected override string? GetHelpTextCore() => string.Empty;
        protected override bool IsControlElementCore() => false;
        protected override bool IsContentElementCore() => false;
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Text;
    }
}
