using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;

namespace UltraAccessibleKit
{
    /// <summary>
    /// Makes the screen reader say a message without moving focus — "Saved",
    /// "Export finished", "3 files found". Works with JAWS, NVDA and Narrator.
    /// </summary>
    /// <remarks>
    /// <para><see cref="Announce(string, bool)"/> uses the Windows UI Automation
    /// notification event, which needs no visible element.</para>
    /// <para>The overload that takes a <see cref="TextBlock"/> also writes the
    /// message into a status text and raises a live-region change, so the text
    /// is visible to sighted users at the same time and older screen readers
    /// that don't know notification events still speak it.</para>
    /// </remarks>
    public static class Announcer
    {
        /// <summary>Says a message through the screen reader.</summary>
        /// <param name="message">What to say.</param>
        /// <param name="important">
        /// True interrupts whatever the screen reader is saying (for errors and
        /// results the user is waiting for); false waits its turn.
        /// </param>
        public static void Announce(string message, bool important = false)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            var app = Application.Current;
            if (app == null) return;

            app.Dispatcher.BeginInvoke(new Action(() =>
            {
                var peer = FindPeer();
                if (peer == null) return;
                try
                {
                    peer.RaiseNotificationEvent(
                        AutomationNotificationKind.Other,
                        important ? AutomationNotificationProcessing.ImportantMostRecent : AutomationNotificationProcessing.All,
                        message,
                        "UltraAccessibleKit.Announcer");
                }
                catch { /* older Windows without notification events: nothing more to do */ }
            }));
        }

        /// <summary>
        /// Shows a message in a status text and says it through the screen reader.
        /// The text block is made a live region the first time it is used.
        /// </summary>
        public static void Announce(TextBlock statusText, string message, bool important = false)
        {
            if (statusText == null) { Announce(message, important); return; }

            statusText.Dispatcher.BeginInvoke(new Action(() =>
            {
                AutomationProperties.SetLiveSetting(statusText, important ? AutomationLiveSetting.Assertive : AutomationLiveSetting.Polite);
                statusText.Text = message;
                var peer = UIElementAutomationPeer.FromElement(statusText) ?? UIElementAutomationPeer.CreatePeerForElement(statusText);
                peer?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
            }));
            Announce(message, important);
        }

        private static AutomationPeer? FindPeer()
        {
            UIElement? source = Keyboard.FocusedElement as UIElement;
            if (source == null)
            {
                var app = Application.Current;
                source = app?.Windows.OfType<Window>().FirstOrDefault(w => w.IsActive) ?? app?.MainWindow;
            }
            if (source == null) return null;
            return UIElementAutomationPeer.FromElement(source) ?? UIElementAutomationPeer.CreatePeerForElement(source);
        }
    }
}
