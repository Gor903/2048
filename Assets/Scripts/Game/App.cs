using System.Globalization;
using Tilevault.Core;
using Tilevault.Game.Localisation;
using Tilevault.Game.Screens;
using Tilevault.Game.Services;
using Tilevault.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Tilevault.Game
{
    // Builds everything in Awake, so the scene holds one object and the whole UI is reviewable as code.
    public sealed class App : MonoBehaviour
    {
        public static App I { get; private set; }

#if UNITY_EDITOR
        // Lets a play-mode test swap in a scripted ad service before Awake builds the app.
        public static System.Func<IAdService> AdServiceOverride;
#endif

        public SaveService Save { get; private set; }
        public ThemeService Themes { get; private set; }
        public AudioService Audio { get; private set; }
        public HapticsService Haptics { get; private set; }
        public IAdService Ads { get; private set; }

        public ScreenStack Stack { get; private set; }

        public RectTransform SafeRoot { get; private set; }

        public RectTransform OverlayRoot { get; private set; }

        // Exposed so the editor capture pass can render it to a texture.
        public Canvas Canvas { get; private set; }

        public Theme Theme => Themes.Current;

        HomeScreen home;
        GameScreen game;
        ModeScreen mode;
        ThemesScreen themesScreen;
        SettingsScreen settings;

        SafeAreaFitter safeArea;
        Image background;
        Camera cam;

        void Awake()
        {
            if (I != null && I != this)
            {
                Destroy(gameObject);
                return;
            }

            I = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.SystemSetting;

            SelectLanguage();
            BuildServices();
            BuildCamera();
            BuildCanvas();
            BuildScreens();

            Themes.Changed += ApplyTheme;
            ApplyTheme();

            Ads.BannerHeightChanged += () => safeArea.BottomInsetPixels = Ads.BannerHeightPixels;
            Ads.Init();
            Stack.Replace(home);
        }

        void OnDestroy()
        {
            if (I == this) I = null;
        }

#if UNITY_EDITOR
        // Unity never calls Awake on a component added outside play mode, so the capture pass starts it by hand.
        public void EditorBootstrap()
        {
            if (!Application.isPlaying) Awake();
        }
#endif

        static void SelectLanguage()
        {
            string code;
            try
            {
                code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            }
            catch
            {
                code = Strings.Lang_English;
            }
            Strings.SelectLanguage(code);
        }

        void BuildServices()
        {
            Save = new SaveService();
            Themes = new ThemeService(Save);
            // The one place that knows the platform; everything else talks to the interfaces.
#if UNITY_IOS
            Haptics = new HapticsService(Save, new IosHapticsDriver());
#else
            Haptics = new HapticsService(Save, new AndroidHapticsDriver());
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            Ads = new AdMobAdService(new NoTrackingPrompt());
#elif UNITY_IOS && !UNITY_EDITOR
            Ads = new AdMobAdService(new IosTrackingPrompt());
#elif UNITY_EDITOR
            Ads = AdServiceOverride?.Invoke() ?? new NullAdService();
#else
            Ads = new NullAdService();
#endif

            var audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            Audio = new AudioService(audioSource, Save);
        }

        void BuildCamera()
        {
            // Unity plays no sound without exactly one AudioListener in the scene.
            var go = new GameObject("Camera", typeof(Camera), typeof(AudioListener));
            go.transform.SetParent(transform, false);
            cam = go.GetComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Theme.Background;
            cam.orthographic = true;
            cam.cullingMask = 0;   // the canvas is screen-space overlay; nothing to render in 3D
        }

        void BuildCanvas()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);

            Canvas canvas = canvasGo.GetComponent<Canvas>();
            Canvas = canvas;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            // Match width: portrait-locked, so a tall screen gains vertical room rather than shrinking everything.
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0f;

            background = UIFactory.Panel(canvasGo.transform, Theme.Background, 0, "Background");
            UIFactory.Fill(background.rectTransform);
            background.raycastTarget = false;

            SafeRoot = UIFactory.Rect("SafeArea", canvasGo.transform);
            UIFactory.Fill(SafeRoot);
            safeArea = SafeRoot.gameObject.AddComponent<SafeAreaFitter>();

            OverlayRoot = UIFactory.Rect("Overlays", canvasGo.transform);
            UIFactory.Fill(OverlayRoot);

            EnsureEventSystem();
        }

        // The legacy input manager is disabled, so the standalone module would silently receive nothing.
        static void EnsureEventSystem()
        {
            if (EventSystem.current != null) return;

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            // DontDestroyOnLoad throws outside play mode, where the capture pass builds this same hierarchy.
            if (Application.isPlaying) DontDestroyOnLoad(go);
        }

        void BuildScreens()
        {
            Stack = new ScreenStack();

            home = Make<HomeScreen>("HomeScreen");
            game = Make<GameScreen>("GameScreen");
            mode = Make<ModeScreen>("ModeScreen");
            themesScreen = Make<ThemesScreen>("ThemesScreen");
            settings = Make<SettingsScreen>("SettingsScreen");
        }

        T Make<T>(string name) where T : UiScreen
        {
            RectTransform rt = UIFactory.Rect(name, SafeRoot);
            var screen = rt.gameObject.AddComponent<T>();
            // Explicit: the capture pass builds screens outside play mode, where Awake never runs.
            screen.Initialise();
            screen.gameObject.SetActive(false);
            return screen;
        }

        public void GoHome() => Stack.Replace(home);
        public void OpenMode() => Stack.Push(mode);
        public void OpenThemes() => Stack.Push(themesScreen);
        public void OpenSettings() => Stack.Push(settings);
        public void StartGame(int size, GameMode gameMode)
        {
            game.StartNew(size, gameMode);
            Stack.Replace(game);
        }

        public void ResumeSavedGame()
        {
            if (!game.ResumeSaved())
            {
                StartGame(Save.Data.preferredSize, (GameMode)Save.Data.preferredMode);
                return;
            }
            Stack.Replace(game);
        }

        public void StartDaily()
        {
            game.StartDaily();
            Stack.Replace(game);
        }

        public void ApplyTheme()
        {
            background.color = Theme.Background;
            if (cam != null) cam.backgroundColor = Theme.Background;
            Stack.ApplyTheme();

            // Hidden screens restyle too, so switching back never flashes the previous palette.
            home.ApplyTheme();
            game.ApplyTheme();
            mode.ApplyTheme();
            themesScreen.ApplyTheme();
            settings.ApplyTheme();
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            // Android routes its back button to Escape through the Input System.
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Back();
        }

        // The on-screen arrow and Android's system back both land here, so they can never disagree.
        public void Back()
        {
            if (Dialog.CancelOpen()) return;
            if (Stack.Current != null && Stack.Current.OnBack()) return;
            if (Stack.Pop()) return;

            Dialog.Confirm(OverlayRoot, Theme,
                Strings.Get(Strings.Key.ExitGame),
                Strings.Get(Strings.Key.Yes),
                Strings.Get(Strings.Key.No),
                Application.Quit);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) game.PersistIfPlaying();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused) game.PersistIfPlaying();
        }

        void OnApplicationQuit()
        {
            game.PersistIfPlaying();
        }
    }
}
