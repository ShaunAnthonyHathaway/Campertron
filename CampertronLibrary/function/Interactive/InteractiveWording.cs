using System.Globalization;

namespace CampertronLibrary.function.Interactive
{
    // The interactive console's own words (v0.4.0's phase 6, D121; business-rules §11): its questions, its main menu, its
    // help and its status. They are the console's alone: neither the desktop GUI nor the web UI shows them (a word both UIs
    // show stays the shared form layer's, ER-37). Fixed words: no settings value, no secret and no exception's text.
    public static class InteractiveWording
    {
        // ---- the start ----

        // --interactive without a terminal on standard input and output (redirected, or no terminal at all): exit code 1
        public const string NeedsTerminal = "the interactive console needs an interactive terminal. Start CampertronConsole in a terminal, without redirecting its input or output.";

        public const string Title = "Campertron interactive console";
        public const string Introduction = "Type the number of a choice and press Enter. Esc or Ctrl+C cancels a question; Help says more.";
        // since v0.4.0's phase 19a (D141): said after the introduction where the terminal can mark a choice
        public const string ArrowsIntroduction = "On this terminal the Up and Down arrows also mark a choice with > and Enter takes it; a number always works too.";

        // ---- the main menu ----

        public const string MainMenu = "Main menu";
        public const string Status = "Status";
        public const string Help = "Help";
        public const string Exit = "Exit";
        // Esc at the main menu: there is no question to cancel
        public const string NothingToCancel = "There is nothing to cancel here. Choose Exit to leave.";
        // a question below the main menu was cancelled: back to the main menu
        public const string Cancelled = "Cancelled.";
        // since D130: before a new screen takes away what is shown (a result, an error, a summary)
        public const string PressEnter = "Press Enter to continue.";
        // the end of the input: the console ends (exit code 0)
        public const string InputEnded = "The input ended, so the interactive console ended.";
        // since phase 9 (D125): the process was asked to stop while the campground data's refresh (since phase 10, D126, also
        // a search of Results) ran, which was waited for
        public const string AskedToStop = "Campertron was asked to stop, so the interactive console ended.";
        // an unexpected problem of a choice: never the exception's text, only its kind
        public static string ChoiceFailed(string Kind) => "That could not be done because of an unexpected problem (" + Kind + ").";
        public static string ConsoleFailed(string Kind) => "the interactive console stopped because of an unexpected problem (" + Kind + ").";

        // ---- questions ----

        public static string ChoosePrompt(int Count) => Count == 1 ? "Type 1 and press Enter: " : "Choose a number from 1 to " + Number(Count) + ": ";
        public static string NoChoice(int Count) => "Type the number of a choice, from 1 to " + Number(Count) + ", then press Enter.";
        public static string NotAChoice(int Count) => "That is not one of the choices. Type a number from 1 to " + Number(Count) + ".";
        public const string YesOrNo = "Type y for yes or n for no.";
        public const string OptionalSuffix = " (optional, Enter leaves it empty): ";
        // since v0.4.0's phase 22 (D150): an optional answer whose Enter alone means a value the question names (Beam's port)
        public static string EnterKeeps(string Value) => " (Enter keeps " + Value + "): ";
        public const string Required = "An answer is needed here. Type it, or press Esc to cancel.";
        public const string TooManyAttempts = "No usable answer after several tries, so the question was cancelled.";
        public const string SecretSuffix = " (not shown as you type): ";
        public const string SecretEmpty = "Nothing was typed. Type it, or press Esc to cancel.";
        public const string SecretNeedsTerminal = "This needs a terminal that can hide what you type, and this one can't, so nothing was read.";

        private static string Number(int Value) => Value.ToString(CultureInfo.InvariantCulture);

        // ---- help ----

        public static readonly IReadOnlyList<string> HelpLines = Array.AsReadOnly(new[]
        {
            "This is Campertron's interactive console: CampertronConsole opens it in a terminal, and so does CampertronConsole --interactive.",
            "Choices: type the number of a choice and press Enter. Where the terminal can show it, the Up and Down arrows also mark a choice with > at its start, and Enter takes the marked choice as if its number had been typed. A menu starts with its first choice marked, so Enter alone takes it, except where Enter alone would change something at once (checking items in a list, a setting's value, a removal, Stop) or confirm a risk: there nothing is marked until you press an arrow. The mark stops at the first and the last choice. A number always works, and on a terminal that can't show the mark (a dumb terminal, one without TERM, or a terminal whose size is not known) the numbers are the only way.",
            "Questions: type the answer and press Enter. Where a question has a default, its letter is a capital, as in [y/N], and Enter alone chooses it.",
            "Cancel: Esc or Ctrl+C cancels the question you are answering and returns to the main menu.",
            "Exit: choose Exit. Ctrl+C at the main menu stops the console too, and so does Ctrl+D (on Windows also Ctrl+Z) on an empty line.",
            "With --classic, and without a terminal (its input or output redirected) or in a container, CampertronConsole starts the classic way of earlier versions: General.yaml's outputTo decides (the classic menu for Console or HtmlFile, the monitoring for Email, Ntfy or Notifications). CampertronConsole --monitor starts the unattended monitoring alone, without a menu, where nobody is at a terminal (a container, a scheduled start). CampertronConsole --help lists every way to start it.",
            "Missing or incomplete settings can limit what Campertron can do. Status shows which settings files exist and whether the campground data is prepared, and changes nothing.",
            "Notifications: Email.yaml, Ntfy.yaml, Pushover.yaml, OpenClaw.yaml and Webhook.yaml, the settings of the unattended monitoring's emails and of its notifications with ntfy, Pushover, OpenClaw and a webhook, with the same choices, checks and words as the desktop app and the web UI, a test email, a test notification for each of the others and a random ntfy topic. Each is turned on in its own file; with outputTo: Notifications the monitoring sends with every one that is on. Nothing is saved or sent until you choose it and answer y; leaving a file keeps only what was saved. The password, Pushover's application token and user key, OpenClaw's hook token and the webhook's token are typed without being shown and are never shown, and the topic and the webhook's address only when you ask.",
            "Settings: General.yaml (where results go, outputTo, and the campground data's automatic update) and Web.yaml (the web UI's settings), with the same choices, checks and words as the desktop app and the web UI. Nothing is saved until you choose Save and answer y, and saving starts, stops and restarts nothing. The web UI's password is set and changed in the web UI only.",
            "Searches: the search files, with the same choices, checks and words as the desktop app and the web UI: list them, create one with New search, change every setting (the campground, the dates, the days of the week, the campsite filters), save, save under a new name, revert and reload. Nothing is written until you choose it and answer y, nothing here runs a search, and no search file is deleted or renamed. Choosing a campground needs the campground data, which Campgrounds can install; CampertronConsole --classic, or the desktop app, prepares the copy that comes with Campertron.",
            "Campgrounds: look up a campground (find it by name, city, state, park or exact ID, or list them by park, city or state) and see its details and its campsites' values, with the same words as the desktop app and the web UI; see the campground data's status; and refresh or install the campground data from Recreation.gov (about 570 MB), with its progress. Looking changes nothing. A refresh starts only after you answer y; Esc or Ctrl+C cancels it until the new data is being installed, and then it finishes. It never searches, and it starts no monitoring.",
            "Results: run saved search files now at recreation.gov and see what they found, with the same choices and words as the desktop app and the web UI: choose the search files (the enabled ones that can be searched are chosen at first), Start search, then each search's result and its openings or stays a part at a time, and a campsite's booking link as text to copy. Nothing is searched until you choose Start search; Esc or Ctrl+C cancels a running search, and searches that already finished keep their results. A search here sends no email or notification, never reads or changes Camp.History or a search file, and starts no monitoring. The results stay until the next search or the end of the console.",
            "Monitoring: start, stop and restart the unattended monitoring, which checks the enabled search files (autoRun) every minute and notifies new openings by email, ntfy, Pushover, OpenClaw or a webhook as General.yaml's outputTo says, exactly as CampertronConsole --monitor does, and see its status and its last check's new openings, with the same words as the desktop app and the web UI. It starts only when you choose Start and answer y, never by itself, and a later start of the console does not start it again. It goes on while you use the other menus; a refresh of the campground data pauses it and starts it again afterwards; ending the console stops it first, and Exit asks before it does.",
            "Guided setup: set up the unattended monitoring step by step, with the same steps, checks and words as the desktop app and the web UI: how you are notified (email or ntfy), its settings with a test, a search to check, then a review that saves outputTo in General.yaml. Each step uses the same forms as Notifications and Searches, saves only when you choose Save and continue (or Turn the monitoring on) and answer y, and starts where the saved files say, so you can leave at any time and come back later. It never starts the monitoring by itself: at the end it offers Start the monitoring.",
            "Export and Import: Export writes the saved settings files and the search files you choose into one settings package file, and Import reads one, shows what it would change, and applies it only after you answer y. Secrets (" + CampertronLibrary.function.Transfer.TransferWording.EverySecret + ") are left out unless you include each one, and a package with one is encrypted with a passphrase you type twice at export, never shown. Web.yaml, Camp.History and the campground data are never exported or imported. Pushover's settings, email's Enabled and outputTo: Notifications need Campertron " + CampertronLibrary.function.Transfer.TransferFormat.Needs(CampertronLibrary.function.Transfer.TransferFormat.NotificationsVersion) + " or later where they are imported, OpenClaw's and the webhook's settings " + CampertronLibrary.function.Transfer.TransferFormat.Needs(CampertronLibrary.function.Transfer.TransferFormat.WebhooksVersion) + " or later. An import deletes no search file, keeps a backup of every file it replaces (without passwords, tokens, topic, webhook address or Pushover credentials), and starts, stops and restarts no monitoring; once it applies, it can't be cancelled and finishes in a moment."
        });

        // ---- status ----

        public const string StatusTitle = "Status (read only: nothing is changed)";
        public const string VersionLabel = "Version";
        public const string FolderLabel = "Settings folder";
        // since D182 (PS-11): the three facts the desktop app's and the web UI's current configuration had and Status lacked
        public const string CacheFolderLabel = "Cache folder";
        public const string OperatingSystemLabel = "Operating system";
        public const string FrameworkLabel = "Framework";
        public const string SearchFilesLabel = "Search files";
        public const string CampgroundDataLabel = "Campground data";
        public const string Unknown = "unknown";
        public const string NoFolder = "unknown: this computer gives Campertron no folder for its settings";
        public const string FolderMissing = " (not created yet: Guided setup, in the main menu, offers to create it)";
        public const string ContainerFolderMissing = " (not found: in a container, mount the settings folder at /config)";
        public const string Found = "found";
        public const string NotFound = "not found";
        public const string FoundSearchFile = "found; it is a search file, so this provider can't be set up under this name";
        public static string GeneralFound(string Output) => "found; outputTo: " + Output;
        public const string GeneralUnusable = "found, but it can't be used as it is: a start stops with its problem";
        public const string GeneralMissing = "not found: Settings, in the main menu, offers to create it (outputTo: Console); CampertronConsole --classic, or the desktop app, creates it too";
        public const string DataPrepared = "prepared";
        public const string DataMissing = "not prepared yet: Campgrounds, in the main menu, can install it; CampertronConsole --classic, or the desktop app, prepares the copy that comes with Campertron";
    }
}
