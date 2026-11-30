using Game.Client.Audio;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using Game.Client.Stroke;
using Game.Client.Ui;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Game.Client.Flow
{
    // Work a screen wants done behind the loading screen when the app starts (e.g. the lobby's
    // backdrop render). report takes 0..1 for this piece of work.
    public interface IStartupWork
    {
        IEnumerator Prepare(Action<float> report);
    }

    // Single hub for screen transitions. Each screen is a root GameObject under the UI canvas;
    // GoTo swaps which root is active and raises ScreenExited/ScreenEntered, under one of the
    // transitions of ScreenTransitionRules: a quick fade-and-slide between tabs, the brush wipe
    // for weighty moves (story, battle), the loading screen for a slow first entry, or the old
    // ink fade. Controllers react to the events for their own enter/exit work instead of toggling
    // each other's panels. The app starts on the loading screen, then the title.
    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private GameObject titleScreen;
        [SerializeField] private GameObject homeScreen;
        [SerializeField] private GameObject workshopScreen;
        [SerializeField] private GameObject sparringScreen;
        [SerializeField] private GameObject battleScreen;
        [SerializeField] private GameObject cultivationScreen;
        [SerializeField] private GameObject storyScreen;
        [SerializeField] private GameObject storyChaptersScreen;
        // The old record HUD; the top bars show the record now, so it stays hidden.
        [SerializeField] private GameObject hudRoot;
        // Full-screen ink overlay used for the ink fade; blocks input while a transition runs.
        [SerializeField] private CanvasGroup fadeOverlay;
        [SerializeField] private float fadeDuration = 0.22f;
        // Drawing only happens on the workshop screen; elsewhere the input is switched off.
        [SerializeField] private StrokeInputController strokeInput;

        private Coroutine transition;
        private BrushWipe brush;
        private LoadingOverlay loading;
        private readonly HashSet<GameScreen> visited = new HashSet<GameScreen>();

        public GameScreen Current { get; private set; } = GameScreen.Title;
        public bool IsTransitioning => transition != null;
        public BrushWipe Brush => brush;
        public LoadingOverlay Loading => loading;
        // How long the last screen swap took (the synchronous enter work), for the checks.
        public float LastSwapSeconds { get; private set; }

        public event Action<GameScreen> ScreenExited;
        public event Action<GameScreen> ScreenEntered;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.Portrait;
            Transform canvas = fadeOverlay.transform.parent;
            brush = BrushWipe.Create(canvas);
            loading = LoadingOverlay.Create(canvas);
            fadeOverlay.transform.SetAsLastSibling();
        }

        private void Start()
        {
            ShowOnly(GameScreen.Title);
            visited.Add(GameScreen.Title);
            transition = StartCoroutine(StartUp());
        }

        // App start: the loading screen while the screens' startup work runs, then the title.
        private IEnumerator StartUp()
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            loading.Show();
            // Sign-in (and the cloud save sync) first, so the screens prepare from the merged saves.
            var work = new List<IStartupWork> { new Game.Client.Online.OnlineStartupWork() };
            foreach (GameObject root in Roots())
            {
                if (root != null)
                    work.AddRange(root.GetComponentsInChildren<IStartupWork>(true));
            }

            // One frame on screen before anything heavy runs.
            yield return null;
            for (int i = 0; i < work.Count; i++)
            {
                int index = i;
                yield return work[i].Prepare(k => loading.SetProgress((index + Mathf.Clamp01(k)) / work.Count));
            }
            loading.SetProgress(1f);
            ScreenEntered?.Invoke(GameScreen.Title);
            SoundDirector.ScreenEntered(GameScreen.Title);
            yield return loading.Hide();
            transition = null;
        }

        public GameObject RootOf(GameScreen screen)
        {
            switch (screen)
            {
                case GameScreen.Title: return titleScreen;
                case GameScreen.Home: return homeScreen;
                case GameScreen.Workshop: return workshopScreen;
                case GameScreen.Sparring: return sparringScreen;
                case GameScreen.Battle: return battleScreen;
                case GameScreen.Cultivation: return cultivationScreen;
                case GameScreen.Story: return storyScreen;
                case GameScreen.StoryChapters: return storyChaptersScreen;
                default: return null;
            }
        }

        private IEnumerable<GameObject> Roots()
        {
            foreach (GameScreen s in (GameScreen[])Enum.GetValues(typeof(GameScreen)))
                yield return RootOf(s);
        }

        // onEntered runs after the new screen is active and its ScreenEntered handlers have run,
        // while the transition is still revealing it (e.g. to start a replay on the battle screen).
        public void GoTo(GameScreen screen, Action onEntered = null, ScreenTransition style = ScreenTransition.Auto)
        {
            if (transition != null)
            {
                StopCoroutine(transition);
                brush.Hide();
            }
            if (style == ScreenTransition.Auto)
                style = ScreenTransitionRules.Pick(Current, screen, !visited.Contains(screen));
            switch (style)
            {
                case ScreenTransition.Tab:
                    transition = StartCoroutine(TabTransition(screen, onEntered));
                    break;
                case ScreenTransition.Brush:
                    transition = StartCoroutine(BrushTransition(screen, onEntered));
                    break;
                case ScreenTransition.Loading:
                    transition = StartCoroutine(LoadingTransition(screen, onEntered));
                    break;
                default:
                    transition = StartCoroutine(InkTransition(screen, onEntered));
                    break;
            }
        }

        private void Swap(GameScreen screen, Action onEntered)
        {
            var watch = Stopwatch.StartNew();
            GameScreen previous = Current;
            if (previous != screen)
                ScreenExited?.Invoke(previous);
            Current = screen;
            visited.Add(screen);
            ShowOnly(screen);
            if (previous != screen)
                ScreenEntered?.Invoke(screen);
                SoundDirector.ScreenEntered(screen);
            onEntered?.Invoke();
            LastSwapSeconds = (float)watch.Elapsed.TotalSeconds;
            if (LastSwapSeconds > ScreenTransitionRules.LoadingThresholdSeconds)
                Debug.Log($"[Flow] {screen} 진입 {LastSwapSeconds * 1000f:F0}ms");
        }

        private IEnumerator InkTransition(GameScreen screen, Action onEntered)
        {
            yield return Fade(fadeOverlay.alpha, 1f);
            Swap(screen, onEntered);
            yield return Fade(1f, 0f);
            transition = null;
        }

        private IEnumerator BrushTransition(GameScreen screen, Action onEntered)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            yield return brush.Run(() => Swap(screen, onEntered));
            transition = null;
        }

        private IEnumerator LoadingTransition(GameScreen screen, Action onEntered)
        {
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = false;
            loading.Show();
            // Drawn once before the slow work starts, so the wait is on the loading screen.
            yield return null;
            loading.SetProgress(0.15f);
            yield return null;
            Swap(screen, onEntered);
            loading.SetProgress(1f);
            yield return loading.Hide();
            transition = null;
        }

        private IEnumerator TabTransition(GameScreen screen, Action onEntered)
        {
            GameScreen from = Current;
            fadeOverlay.alpha = 0f;
            fadeOverlay.blocksRaycasts = true;
            Swap(screen, onEntered);

            GameObject root = RootOf(screen);
            var rt = root != null ? root.transform as RectTransform : null;
            CanvasGroup group = null;
            if (rt != null)
            {
                group = root.GetComponent<CanvasGroup>();
                if (group == null)
                    group = root.AddComponent<CanvasGroup>();
            }
            int direction = ScreenTransitionRules.SlideDirection(from, screen);
            Vector2 rest = rt != null ? rt.anchoredPosition : Vector2.zero;
            for (float t = 0f; t < ScreenTransitionRules.TabSeconds && rt != null; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / ScreenTransitionRules.TabSeconds);
                group.alpha = k;
                rt.anchoredPosition = rest + new Vector2(direction * ScreenTransitionRules.TabSlide * (1f - k), 0f);
                yield return null;
            }
            if (rt != null)
            {
                group.alpha = 1f;
                rt.anchoredPosition = rest;
            }
            fadeOverlay.blocksRaycasts = false;
            transition = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            fadeOverlay.blocksRaycasts = true;
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.unscaledDeltaTime;
                fadeOverlay.alpha = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / fadeDuration));
                yield return null;
            }
            fadeOverlay.alpha = to;
            fadeOverlay.blocksRaycasts = to > 0f;
        }

        private void ShowOnly(GameScreen screen)
        {
            foreach (GameScreen s in (GameScreen[])Enum.GetValues(typeof(GameScreen)))
            {
                GameObject root = RootOf(s);
                if (root == null)
                    continue;
                root.SetActive(s == screen);
                // A screen left mid-slide or mid-fade comes back whole.
                CanvasGroup group = root.GetComponent<CanvasGroup>();
                if (group != null && s == screen)
                    group.alpha = 1f;
                SafeAreaFitter fitter = root.GetComponent<SafeAreaFitter>();
                if (fitter != null && s == screen)
                    fitter.Apply(true);
            }
            if (hudRoot != null)
                hudRoot.SetActive(false);
            strokeInput.enabled = screen == GameScreen.Workshop;
        }
    }
}
