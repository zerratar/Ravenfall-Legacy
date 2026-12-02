using UnityEngine;
using UnityEngine.UIElements;

namespace Shinobytes.UI
{
    /// <summary>
    /// What is new in this version (the user, 2026-11-17: in game, on the website and on Discord, not in chat): the first
    /// time a streamer runs a v0.9.7 build, an IntroWindow explains the new combat in a few pages (health and armour,
    /// elements, combat skills, battle pets, gems, the tower), with the chat commands in gold. It waits until the game has
    /// loaded and nothing else is on screen (a cutscene, another introduction), so it never stacks on them. Once per
    /// streamer per version on this PC; the settings (Interface, "What's new") open it again.
    /// <para>Nobody may be at the PC when it opens (automatic updates restart the game on their own), so that first time
    /// it turns a page every <see cref="PageSeconds"/> seconds and closes itself after the last, unless the streamer
    /// clicks it or presses a key (IntroWindow.AutoAdvance; the owner, 2026-11-29: a stream had it stuck in the middle of
    /// the screen). When it closed itself, a small card in the bottom left corner's stack offers it again ("What's new
    /// in v0.9.7"), on this start and the next ones, until the streamer opens it or hides the card.</para>
    /// </summary>
    public sealed class WhatsNew : MonoBehaviour
    {
        /// <summary>The version these pages are about: a new version gets new pages and a new key.</summary>
        public const string Version = "0.9.8";

        /// <summary>
        ///     The version before, whose pages follow this version's for a streamer who never opened them (an update
        ///     straight from v0.9.6 to v0.9.8 would otherwise never explain the new combat).
        /// </summary>
        private const string PreviousVersion = "0.9.7";

        /// <summary>Seconds after the game has loaded and signed in before it may open.</summary>
        private const float Settle = 8f;

        /// <summary>Seconds a page stays when it opened by itself, before it turns to the next.</summary>
        private const float PageSeconds = 20f;

        // what the seen key holds: opened but not read (it closed itself, or the game stopped while it was open), and read
        private const int Shown = 1;
        private const int Read = 2;

        private static readonly IntroWindow.Page[] Pages =
        {
            new IntroWindow.Page { Picture = "whatsnew-098-1", Title = () => Localization.UI_WHATSNEW098_1_TITLE, Text = () => Localization.UI_WHATSNEW098_1_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-098-2", Title = () => Localization.UI_WHATSNEW098_2_TITLE, Text = () => Localization.UI_WHATSNEW098_2_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-098-3", Title = () => Localization.UI_WHATSNEW098_3_TITLE, Text = () => Localization.UI_WHATSNEW098_3_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-098-4", Title = () => Localization.UI_WHATSNEW098_4_TITLE, Text = () => Localization.UI_WHATSNEW098_4_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-098-5", Title = () => Localization.UI_WHATSNEW098_5_TITLE, Text = () => Localization.UI_WHATSNEW098_5_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-098-6", Title = () => Localization.UI_WHATSNEW098_6_TITLE, Text = () => Localization.UI_WHATSNEW098_6_TEXT },
        };

        // v0.9.7's pages: the new combat, for a streamer who never saw them
        private static readonly IntroWindow.Page[] PreviousPages =
        {
            new IntroWindow.Page { Picture = "whatsnew-1", Title = () => Localization.UI_WHATSNEW_1_TITLE, Text = () => Localization.UI_WHATSNEW_1_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-2", Title = () => Localization.UI_WHATSNEW_2_TITLE, Text = () => Localization.UI_WHATSNEW_2_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-3", Title = () => Localization.UI_WHATSNEW_3_TITLE, Text = () => Localization.UI_WHATSNEW_3_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-4", Title = () => Localization.UI_WHATSNEW_4_TITLE, Text = () => Localization.UI_WHATSNEW_4_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-5", Title = () => Localization.UI_WHATSNEW_5_TITLE, Text = () => Localization.UI_WHATSNEW_5_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-6", Title = () => Localization.UI_WHATSNEW_6_TITLE, Text = () => Localization.UI_WHATSNEW_6_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-7", Title = () => Localization.UI_WHATSNEW_7_TITLE, Text = () => Localization.UI_WHATSNEW_7_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-8", Title = () => Localization.UI_WHATSNEW_8_TITLE, Text = () => Localization.UI_WHATSNEW_8_TEXT },
            new IntroWindow.Page { Picture = "whatsnew-9", Title = () => Localization.UI_WHATSNEW_9_TITLE, Text = () => Localization.UI_WHATSNEW_9_TEXT },
        };

        private static IntroWindow window;
        private float readySince = -1f;
        private float nextCheck;
        private bool offered;           // the first opening is done, or not due this session
        private static VisualElement card;
        private static bool cardHidden; // the card's x, or the pages read: gone for this session

        public static bool IsOpen => window != null && window.IsOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (!Application.isPlaying) return;
            var go = new GameObject("What's New");
            DontDestroyOnLoad(go);
            go.AddComponent<WhatsNew>();
        }

        private static string SeenKey => KeyFor(Version);

        private static string KeyFor(string version)
        {
            var game = GameManager.Instance;
            return "whatsnew." + version + "." + (game && game.RavenNest != null ? game.RavenNest.UserId.ToString() : "local");
        }

        // this version's pages, and the version before's when this streamer never opened them
        private static IntroWindow.Page[] PagesFor()
        {
            if (PlayerPrefs.GetInt(KeyFor(PreviousVersion), 0) != 0) return Pages;
            var all = new IntroWindow.Page[Pages.Length + PreviousPages.Length];
            Pages.CopyTo(all, 0);
            PreviousPages.CopyTo(all, Pages.Length);
            return all;
        }

        /// <summary>Opens the pages for a streamer who asked for them (the settings, the card): they stay until closed.</summary>
        public static void Open() => Open(false);

        private static void Open(bool byItself)
        {
            if (IsOpen) return;
            var key = SeenKey;
            var pages = PagesFor();
            var withPrevious = pages.Length > Pages.Length;
            window = IntroWindow.Open("whats-new", string.Format(Localization.UI_WHATSNEW_EYEBROW, Version), "WhatsNew/", pages, () => Closed(key, withPrevious));
            if (window == null) return;
            if (byItself) window.AutoAdvance = PageSeconds;
            if (PlayerPrefs.GetInt(key, 0) < Shown) Remember(key, Shown);
        }

        private static void Closed(string key, bool withPrevious)
        {
            var closed = window;
            window = null;
            if (closed == null || closed.ClosedByItself) return; // not read: the card offers it again
            Remember(key, Read);
            if (withPrevious) Remember(KeyFor(PreviousVersion), Read);
            cardHidden = true;
        }

        private static void Remember(string key, int state)
        {
            PlayerPrefs.SetInt(key, state);
            PlayerPrefs.Save();
        }

        public static void ForgetSeen()
        {
            PlayerPrefs.DeleteKey(SeenKey);
            PlayerPrefs.Save();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + 1f;
            if (offered)
            {
                RefreshCard();
                return;
            }
            if (!Calm())
            {
                readySince = -1f;
                return;
            }
            if (readySince < 0f) readySince = Time.unscaledTime;
            if (Time.unscaledTime - readySince < Settle) return;
            // never opened for this streamer: open it, turning its own pages; opened before: at most the card
            if (PlayerPrefs.GetInt(SeenKey, 0) == 0) Open(true);
            if (IsOpen || PlayerPrefs.GetInt(SeenKey, 0) != 0) offered = true;
        }

        /// <summary>The card in the bottom left stack: there while the pages were shown but never read.</summary>
        private static void RefreshCard()
        {
            var game = GameManager.Instance;
            var show = !cardHidden && !IsOpen && game && game.RavenNest != null && game.RavenNest.SessionStarted
                       && PlayerPrefs.GetInt(SeenKey, 0) == Shown;
            if (!show)
            {
                if (card != null) card.style.display = DisplayStyle.None;
                return;
            }
            if (card == null || card.panel == null) BuildCard();
            if (card != null) card.style.display = DisplayStyle.Flex;
        }

        private static void BuildCard()
        {
            VisualElement stack = null;
            foreach (var doc in FindObjectsByType<UIDocument>())
            {
                stack = doc.rootVisualElement?.Q<VisualElement>(className: "rf-conn-stack");
                if (stack != null) break;
            }
            if (stack == null) return;

            card?.RemoveFromHierarchy();
            // the update card's look (amber, news), as a button: a click opens the pages
            card = new VisualElement { name = "whats-new-card", tooltip = Localization.UI_WHATSNEW_CARD_TIP };
            card.AddToClassList("rf-conn-server");
            card.AddToClassList("rf-conn-server--outdated");
            card.AddToClassList("rf-update");
            card.AddToClassList("rf-whatsnew-card");
            card.RegisterCallback<UnityEngine.UIElements.ClickEvent>(_ => Open());

            var icon = new Label("\uf005") { pickingMode = PickingMode.Ignore }; // a star
            icon.AddToClassList("rf-icon");
            icon.AddToClassList("rf-conn-server__icon");
            card.Add(icon);

            var body = new VisualElement { pickingMode = PickingMode.Ignore };
            body.AddToClassList("rf-conn-server__body");
            body.AddToClassList("rf-update__body");
            card.Add(body);

            var head = new VisualElement { pickingMode = PickingMode.Ignore };
            head.AddToClassList("rf-update__head");
            var title = new Label(string.Format(Localization.UI_WHATSNEW_EYEBROW, Version)) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("rf-conn-server__title");
            title.AddToClassList("rf-update__title");
            head.Add(title);
            var close = new Button(() =>
            {
                // hidden for good: the streamer saw the offer and said no
                Remember(SeenKey, Read);
                cardHidden = true;
                RefreshCard();
            }) { text = "\uf00d", tooltip = Localization.UI_WHATSNEW_CARD_HIDE };
            close.AddToClassList("rf-icon");
            close.AddToClassList("rf-update__close");
            close.RegisterCallback<UnityEngine.UIElements.ClickEvent>(e => e.StopPropagation());
            head.Add(close);
            body.Add(head);

            var note = new Label(Localization.UI_WHATSNEW_CARD_NOTE) { pickingMode = PickingMode.Ignore };
            note.AddToClassList("rf-conn-server__note");
            body.Add(note);

            // under the update card when there is one, so a new version's news stays on top
            var update = stack.Q<VisualElement>("update-card");
            var at = update != null ? stack.IndexOf(update) + 1 : 0;
            stack.Insert(Mathf.Clamp(at, 0, stack.childCount), card);
        }

        /// <summary>Signed in, loaded, and nothing else on the screen. (The pages come with the build, so no version check.)</summary>
        private static bool Calm()
        {
            var game = GameManager.Instance;
            if (!game || !game.IsLoaded || game.RavenNest == null || !game.RavenNest.SessionStarted) return false;
            if (IntroWindow.Current != null && IntroWindow.Current.IsOpen) return false;
            if (TowerCutscene.Playing || RavebridgeReveal.Playing || HeroController.Active) return false;
            if (game.Camera && !game.Camera.CinematicFree) return false;
            return true;
        }
    }
}
