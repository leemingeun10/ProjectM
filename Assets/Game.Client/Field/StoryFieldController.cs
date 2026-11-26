using Game.Client.Audio;
using Game.Client.Character;
using Game.Client.Flow;
using Game.Client.Story;
using UnityEngine;

namespace Game.Client.Field
{
    // The 스토리 screen's walkable map. A chapter that has a FieldMap is shown as a 3D place to
    // walk through instead of the node map: opening the story goes straight to the map of the
    // chapter in progress, and the node map (StoryMapController) keeps the chapters without one.
    //
    // This owns only what is shown and walked: the save, starting a stage and recording its
    // clear stay with StoryMapController and StoryStagePlayer. The protagonist's position is
    // never saved: it is worked out from progress on entering, and kept in memory while a stage
    // or a battle is played so the walk continues from the same spot.
    //
    // While the map shows, the battle camera stops rendering and the sky and fog are the map's;
    // both are put back when it hides (a stage's cuts, a battle, another screen).
    [RequireComponent(typeof(StoryMapController), typeof(StoryStagePlayer))]
    public partial class StoryFieldController : MonoBehaviour
    {
        [SerializeField] private GameFlowController flow;
        [Header("Shaders")]
        [SerializeField] private Shader litShader;
        [SerializeField] private Shader glowShader;
        [SerializeField] private Shader skyShader;
        [Header("Protagonist")]
        [SerializeField] private CharacterAppearanceTable appearances;
        [SerializeField] private AnimationClip idleClip;
        [Tooltip("Optional (Mixamo, in place): a relaxed standing idle, a walk and a jog. Without them the standing idle is used while moving.")]
        [SerializeField] private AnimationClip breathingIdleClip;
        [SerializeField] private AnimationClip walkClip;
        [SerializeField] private AnimationClip jogClip;
        // Walking.fbx: Unity reports an average root speed of 1.047 units/s, but the planted foot
        // stood still only at 0.91 (measured in Play on the 1-3장 protagonist, 2026-11-27): the
        // stride on the retargeted legs is shorter than the hips' travel says.
        [Tooltip("The walk's and the jog's own speed: humanoid units per second at rate 1 at which a planted foot stays put. They are played faster or slower to match the move speed.")]
        [SerializeField] private float walkClipSpeed = 0.91f;
        [SerializeField] private float jogClipSpeed;
        [Header("Stage targets")]
        [SerializeField] private GameObject roninPrefab;
        [SerializeField] private GameObject blackSwordsmanPrefab;
        [SerializeField] private GameObject plumSwordsmanPrefab;
        [SerializeField] private AnimationClip actorIdleClip;

        private StoryMapController map;
        private StoryStagePlayer player;
        // The node map's own pieces, hidden while the walkable map is in charge.
        private GameObject background;
        private GameObject header;
        private GameObject mapCard;

        // Whether the walkable map (rather than the node map) is what the screen shows.
        private bool fieldMode;
        private int fieldChapter;
        private FieldMap fieldMap;
        private FieldWorld world;
        private FieldNavigation nav;
        private FieldWalker walker;
        private FieldCameraRig cameraRig;
        private int cleared;
        // The map is on screen right now (field mode, and no stage playing over it).
        private bool shown;
        private readonly FieldPresenter presenter = new FieldPresenter();

        private Camera battleCamera;
        private Material skyMaterial;
        private Material savedSkybox;
        private Color savedFogColor;
        private float savedFogStart, savedFogEnd;
        private bool lookHeld;

        private RectTransform hudRoot;
        private FieldTouchInput input;
        // A chapter asked for from outside (the 스토리 tab) for the next time the screen opens.
        private int requestedChapter;
        // The stage playing was started from a 스토리 tab card (서장, 종장).
        private bool cardStage;

        public bool IsFieldMode => fieldMode;
        public bool IsShown => shown;
        public FieldWalker Walker => walker;
        public FieldWorld World => world;
        public FieldCameraRig CameraRig => cameraRig;
        public FieldMap Map => fieldMap;
        public int Cleared => cleared;

        private void Awake()
        {
            map = GetComponent<StoryMapController>();
            player = GetComponent<StoryStagePlayer>();
            background = transform.Find("Background")?.gameObject;
            header = transform.Find("Header")?.gameObject;
            mapCard = transform.Find("MapCard")?.gameObject;
            BuildHud();
        }

        private void OnEnable()
        {
            if (flow != null)
                flow.ScreenEntered += OnScreenEntered;
            map.ChapterOpening = OpenChapter;
            map.Refreshed += OnRefreshed;
            map.StageFinished += OnStageFinished;
            map.StageLeft += OnStageLeft;
            input.Tapped += OnTapped;
        }

        private void OnDisable()
        {
            if (flow != null)
                flow.ScreenEntered -= OnScreenEntered;
            map.ChapterOpening = null;
            map.Refreshed -= OnRefreshed;
            map.StageFinished -= OnStageFinished;
            map.StageLeft -= OnStageLeft;
            input.Tapped -= OnTapped;
            CancelPassing();
            Show(false);
        }

        private void OnDestroy()
        {
            Show(false);
            DisposeWorld();
            if (skyMaterial != null)
                Destroy(skyMaterial);
        }

        // The next time the story screen opens, it shows this chapter instead of the one the story
        // is in: its walkable map, or, for a chapter without one (서장, 종장), its stage played
        // straight away (StoryChapterRules.StageToPlay).
        public void RequestChapter(int ch) => requestedChapter = ch;

        // The story screen was opened (not: come back to from a stage's battle).
        private void OnScreenEntered(GameScreen screen)
        {
            if (screen != GameScreen.Story || player.IsRunning || map.Book == null)
                return;

            int requested = requestedChapter;
            requestedChapter = 0;
            cardStage = false;
            if (requested > 0 && StoryChapterRules.IsOpen(map.Book, map.Progress, requested))
            {
                if (EnterField(requested))
                    return;
                LeaveField();
                int stage = StoryChapterRules.StageToPlay(map.Book, map.Progress, requested);
                if (stage < 0)
                {
                    map.ShowChapter(requested);
                    return;
                }
                // Played from its card: back to the 스토리 tab when it ends, except a first clear
                // of 서장, which goes on into 1장's walkable map.
                cardStage = true;
                map.PlayStage(stage);
                return;
            }

            // The prologue has no map: it plays as soon as the story is opened for the first time.
            if (map.Progress.Cleared == 0)
            {
                LeaveField();
                map.PlayStage(0);
                return;
            }
            if (!EnterField(StoryProgressRules.CurrentChapter(map.Book, map.Progress)))
                LeaveField();
        }

        // A chapter is about to be shown by the node map: take it over if it has a walkable map.
        private bool OpenChapter(int ch) => EnterField(ch);

        // Shows a chapter's walkable map with the protagonist where progress puts them. False if
        // the chapter has none.
        public bool EnterField(int ch)
        {
            if (map.Book == null || ch < 1 || ch > map.Book.chapters.Length)
                return false;
            FieldMap wanted = FieldMaps.ForChapter(map.Book.Chapter(ch).label);
            if (wanted == null)
                return false;
            if (litShader == null)
            {
                Debug.LogError("[StoryField] 맵 셰이더가 지정되지 않았습니다.", this);
                return false;
            }

            if (world == null || fieldMap != wanted)
            {
                DisposeWorld();
                fieldMap = wanted;
                world = new FieldWorld(wanted, litShader, glowShader);
                world.SetActive(false);
                nav = new FieldNavigation(wanted, world.ToWorld);
                cameraRig = new FieldCameraRig(world.Transform);
                OnWorldBuilt();
            }

            CancelPassing();
            fieldMode = true;
            fieldChapter = ch;
            cleared = -1;
            SyncProgress(true);
            walker = new FieldWalker(nav, FieldRules.Spawn(fieldMap, cleared));
            walker.Teleport(walker.Position, 0f);
            cameraRig.Snap(ProtagonistLocal());
            OnEnteredField();
            return true;
        }

        // Back to the node map.
        public void LeaveField()
        {
            fieldMode = false;
            Show(false);
            // The node map (서장, 종장, or a chapter picked there) has the lobby music, no air.
            if (flow != null && flow.Current == GameScreen.Story)
            {
                Sound.Music(SoundIds.MusicLobby);
                Sound.Ambience(null);
            }
        }

        // Follows the save: zones open, the stage to play moves on, the navigation is rebaked.
        private void SyncProgress(bool instantly)
        {
            int now = FieldRules.ClearedInChapter(map.Book, map.Progress, fieldChapter);
            if (now == cleared)
                return;
            cleared = now;
            nav.Build(cleared);
            world.SetCleared(cleared, instantly);
            if (walker != null)
                walker.Teleport(walker.Position);
            OnProgressSynced(instantly);
        }

        private void OnRefreshed()
        {
            if (fieldMode && world != null)
                SyncProgress(false);
        }

        // A card's stage left early (지도로): back to the 스토리 tab rather than the node map.
        private void OnStageLeft()
        {
            if (!cardStage)
                return;
            cardStage = false;
            if (flow != null)
                flow.GoTo(GameScreen.StoryChapters);
        }

        private void OnStageFinished(StoryRun run, bool firstClear)
        {
            if (cardStage)
            {
                cardStage = false;
                bool intoChapter1 = firstClear && !run.Stage.IsEnding
                    && StoryProgressRules.CurrentChapter(map.Book, map.Progress) != run.Stage.ch;
                if (!intoChapter1)
                {
                    if (flow != null)
                        flow.GoTo(GameScreen.StoryChapters);
                    return;
                }
            }
            // An ending plays straight after the final choice, over the last chapter's map; once
            // it is over the story goes on where the endings are listed, as on the node map.
            if (run.Stage.IsEnding)
            {
                LeaveField();
                map.ShowChapter(run.Stage.ch);
                return;
            }
            if (!fieldMode)
            {
                // Finishing the prologue (or a chapter on the node map) leads into the next
                // chapter's walkable map, if it has one.
                if (firstClear)
                {
                    int ch = StoryProgressRules.CurrentChapter(map.Book, map.Progress);
                    if (ch != run.Stage.ch)
                        EnterField(ch);
                }
                return;
            }
            if (run.Stage.ch != fieldChapter)
                return;

            int before = cleared;
            SyncProgress(false);
            FieldTarget target = fieldMap.TargetOf(run.Stage.n);
            if (target != null && target.After.HasValue)
            {
                walker.Teleport(target.After.Value);
                walker.Face(target.Position);
                cameraRig.Snap(ProtagonistLocal());
            }
            OnStageDone(run, firstClear, before);
        }

        private void OnTapped(Vector2 screen)
        {
            if (!shown || walker == null || IsBlocked)
                return;
            if (!cameraRig.ScreenToFloor(screen, fieldMap, out Vector2 point))
                return;
            Vector2 destination = FieldRules.TapDestination(fieldMap, point, walker.Position, cleared, out _);
            walker.GoTo(destination);
        }

        private void Update()
        {
            bool visible = fieldMode && world != null && !player.IsRunning;
            Show(visible);
            SetActive(header, !fieldMode);
            SetActive(mapCard, !fieldMode);
            if (!visible)
                return;

            float dt = Time.deltaTime;
            // A list or a card over the map: the walk waits.
            walker.Step(dt, IsBlocked ? Vector2.zero : input.Direction);
            Vector3 protagonist = ProtagonistLocal();
            cameraRig.Follow(protagonist, dt);
            world.Tick(dt, cameraRig.Position, protagonist);
            world.Render(cameraRig.Camera);
            HoldLook();
            OnFieldUpdate(dt, protagonist);
            CheckPortal();
        }

        // The protagonist's place in the map's frame.
        public Vector3 ProtagonistLocal()
        {
            Vector2 p = walker.Position;
            return new Vector3(p.x, FieldRules.HeightAt(fieldMap, p.x, p.y), p.y);
        }

        // Puts the map on screen or takes it off. Also called every frame, so a map built while
        // another was showing (a chapter changed on the map) takes its place on screen.
        private void Show(bool visible)
        {
            bool changed = presenter.Apply(visible, world, cameraRig?.Camera);
            shown = presenter.Shown;
            if (!changed)
                return;
            // Leaving Play mode or unloading the scene destroys the HUD before this runs.
            bool hudAlive = hudRoot != null;
            if (hudAlive)
                hudRoot.gameObject.SetActive(visible);
            SetActive(background, !visible);

            if (visible)
            {
                // The battle camera is the scene's main camera; ours is not tagged.
                battleCamera = Camera.main;
                if (battleCamera != null)
                    battleCamera.enabled = false;
                HoldLook();
            }
            else
            {
                if (battleCamera != null)
                    battleCamera.enabled = true;
                battleCamera = null;
                ReleaseLook();
            }
            if (hudAlive)
                OnShownChanged(visible);
        }

        // The sky and the fog are global: while the map shows they are held at the map's values.
        // Whatever another component sets in the meantime (the battle backdrop picking a theme)
        // is remembered as what to put back.
        private void HoldLook()
        {
            FieldLook look = fieldMap.Look;
            if (skyMaterial == null && skyShader != null)
                skyMaterial = new Material(skyShader) { name = "FieldSky" };
            if (skyMaterial != null)
            {
                skyMaterial.SetColor("_TopColor", look.SkyTop);
                skyMaterial.SetColor("_HorizonColor", look.SkyHorizon);
                if (RenderSettings.skybox != skyMaterial)
                {
                    savedSkybox = RenderSettings.skybox;
                    RenderSettings.skybox = skyMaterial;
                }
            }
            if (!lookHeld || RenderSettings.fogColor != look.Fog)
            {
                savedFogColor = RenderSettings.fogColor;
                RenderSettings.fogColor = look.Fog;
            }
            if (!lookHeld || !Mathf.Approximately(RenderSettings.fogStartDistance, look.FogStart))
            {
                savedFogStart = RenderSettings.fogStartDistance;
                RenderSettings.fogStartDistance = look.FogStart;
            }
            if (!lookHeld || !Mathf.Approximately(RenderSettings.fogEndDistance, look.FogEnd))
            {
                savedFogEnd = RenderSettings.fogEndDistance;
                RenderSettings.fogEndDistance = look.FogEnd;
            }
            lookHeld = true;
        }

        private void ReleaseLook()
        {
            if (!lookHeld)
                return;
            lookHeld = false;
            if (skyMaterial != null && RenderSettings.skybox == skyMaterial)
                RenderSettings.skybox = savedSkybox;
            RenderSettings.fogColor = savedFogColor;
            RenderSettings.fogStartDistance = savedFogStart;
            RenderSettings.fogEndDistance = savedFogEnd;
        }

        private void DisposeWorld()
        {
            OnWorldDisposing();
            nav?.Dispose();
            nav = null;
            world?.Dispose();
            world = null;
            cameraRig = null;
            walker = null;
            fieldMap = null;
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }

        // The layer that catches touches, under everything else the map puts on screen and under
        // the stage overlay.
        private void BuildHud()
        {
            var go = new GameObject("FieldHud", typeof(RectTransform));
            hudRoot = (RectTransform)go.transform;
            hudRoot.SetParent(transform, false);
            hudRoot.SetSiblingIndex(background != null ? background.transform.GetSiblingIndex() + 1 : 0);
            Stretch(hudRoot);

            var touch = new GameObject("Touch", typeof(RectTransform), typeof(CanvasRenderer));
            touch.transform.SetParent(hudRoot, false);
            Stretch((RectTransform)touch.transform);
            input = touch.AddComponent<FieldTouchInput>();
            OnHudBuilt();
            go.SetActive(false);
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
