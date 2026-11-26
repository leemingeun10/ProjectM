using Game.Client.Audio;
using System.Collections.Generic;
using Game.Client.Character;
using Game.Client.Flow;
using Game.Client.Story;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Field
{
    // What the walkable map shows besides the map itself, and how it leads into a stage: the
    // marks on the stage places, the protagonist's figure, the bar on top, and the button that
    // starts the stage of the target in reach.
    public partial class StoryFieldController
    {
        private FieldHud hud;
        private FieldMarkers markers;
        // The protagonist, in the appearance their progress gives them, and whoever waits at the
        // stage to play.
        private FieldFigure hero;
        private int heroAppearance = -1;
        private GameObject headband;
        private FieldFigure actor;
        private FieldTarget actorTarget;
        private float actorFacing;
        private FieldTarget inReach;

        public FieldFigure Hero => hero;
        public FieldFigure Actor => actor;

        public FieldHud Hud => hud;
        public FieldMarkers Markers => markers;
        public FieldTarget InReach => inReach;

        private bool IsBlocked => (hud != null && hud.IsModalOpen) || passing != null;

        private void OnHudBuilt()
        {
            hud = new FieldHud(hudRoot, Game.Client.Ui.UiFonts.Legacy);
            hud.ExitClicked += () => flow.GoTo(GameScreen.Home);
            hud.ActionClicked += StartStageInReach;
            hud.ChapterButtonClicked += ShowChapterList;
            hud.ChapterPicked += PickChapter;
        }

        private void OnWorldBuilt()
        {
            markers = new FieldMarkers(world, glowShader);
        }

        // The protagonist's model in the appearance of their progress (the character screen's
        // table), with a jade headband. Rebuilt only when the appearance changes.
        private void EnsureHero()
        {
            if (appearances == null || appearances.Count == 0)
            {
                Debug.LogError("[StoryField] 주인공 외형 표가 지정되지 않았습니다.", this);
                return;
            }
            int index = 0;
            try
            {
                index = appearances.IndexFor(map.Book, map.Progress.Cleared);
            }
            catch (AppearanceTableException e)
            {
                Debug.LogError($"[StoryField] 외형 표를 읽을 수 없어 첫 외형을 씁니다: {e.Message}", this);
            }
            if (hero != null && index == heroAppearance)
                return;

            hero?.Dispose();
            hero = null;
            CharacterAppearanceTable.Row row = appearances[index];
            if (row.prefab == null)
            {
                Debug.LogError("[StoryField] 외형에 모델이 지정되지 않았습니다.", this);
                return;
            }
            heroAppearance = index;
            hero = new FieldFigure("Protagonist", world.Transform, row.prefab, row.tint, 1f, 0f,
                breathingIdleClip != null ? breathingIdleClip : idleClip, walkClip, jogClip, walkClipSpeed, jogClipSpeed);
            hero.EnableFootPlacement((x, z) => fieldMap != null ? FieldRules.SurfaceAt(fieldMap, x, z) : 0f);
            hero.Feet.Footfall += OnFootfall;
            AttachHeadband();
        }

        // A jade band around the forehead, its ends hanging behind: tied to the head bone while
        // the model still stands in its bind pose.
        private void AttachHeadband()
        {
            Transform head = hero.Bone(HumanBodyBones.Head);
            if (head == null)
                return;
            var m = new FieldMeshBuilder();
            Color jade = FieldPalette.Jade;
            m.Cylinder(Vector3.zero, 0.108f, 0.04f, 12, jade, 0.106f, false);
            m.Box(new Vector3(0f, 0.02f, -0.115f), new Vector3(0.05f, 0.05f, 0.03f), jade);
            m.Box(new Vector3(-0.03f, -0.08f, -0.125f), new Vector3(0.03f, 0.2f, 0.012f), Quaternion.Euler(8f, 0f, 8f), jade);
            m.Box(new Vector3(0.035f, -0.06f, -0.125f), new Vector3(0.03f, 0.16f, 0.012f), Quaternion.Euler(10f, 0f, -10f), jade);

            headband = new GameObject("Headband");
            Transform body = hero.Transform;
            headband.transform.SetPositionAndRotation(head.position + body.up * 0.105f + body.forward * 0.012f, body.rotation);
            headband.transform.SetParent(head, true);
            headband.AddComponent<MeshFilter>().sharedMesh = m.ToMesh("Headband");
            headband.AddComponent<MeshRenderer>().sharedMaterial = world.LitMaterial;
        }

        // Whoever waits at the stage to play: one of the existing models, recoloured.
        private void RefreshActor()
        {
            FieldTarget target = fieldMap.TargetOf(cleared + 1);
            if (target == actorTarget && (actor != null || target == null))
                return;
            actor?.Dispose();
            actor = null;
            actorTarget = target;
            if (target == null)
                return;

            GameObject prefab;
            float lift;
            switch (target.Model)
            {
                case FieldActorModel.BlackSwordsman: prefab = blackSwordsmanPrefab; lift = 0.024f; break;
                case FieldActorModel.PlumSwordsman: prefab = plumSwordsmanPrefab; lift = 0.023f; break;
                default: prefab = roninPrefab; lift = 0.029f; break;
            }
            if (prefab == null)
            {
                Debug.LogError($"[StoryField] {target.Model} 모델이 지정되지 않았습니다.", this);
                return;
            }
            actor = new FieldFigure($"Target {target.Stage}", world.Transform, prefab, target.Tint, target.Scale, lift * target.Scale,
                actorIdleClip != null ? actorIdleClip : idleClip);
            actorFacing = 180f;
            PlaceActor(0f, true);
        }

        // The person at the stage to play turns to face the protagonist.
        private void PlaceActor(float deltaTime, bool instantly)
        {
            if (actor == null || actorTarget == null)
                return;
            Vector2 at = actorTarget.ActorPosition;
            if (walker != null)
            {
                Vector2 to = walker.Position - at;
                if (to.sqrMagnitude > 0.04f)
                {
                    float want = Mathf.Atan2(to.x, to.y) * Mathf.Rad2Deg;
                    actorFacing = instantly ? want : Mathf.MoveTowardsAngle(actorFacing, want, 200f * deltaTime);
                }
            }
            actor.Place(new Vector3(at.x, FieldRules.GroundAt(fieldMap, at.x, at.y), at.y), actorFacing, 0f, deltaTime);
        }

        private void OnWorldDisposing()
        {
            markers?.Dispose();
            markers = null;
            hero?.Dispose();
            hero = null;
            heroAppearance = -1;
            headband = null;
            actor?.Dispose();
            actor = null;
            actorTarget = null;
            inReach = null;
        }

        private void OnEnteredField()
        {
            hud.HideChapters();
            hud.HideNotice();
            EnsureHero();
            hero?.Place(ProtagonistLocal(), walker.Facing, 0f, 0f);
            PlaceActor(0f, true);
            RefreshHeader();
        }

        private void OnProgressSynced(bool instantly)
        {
            markers.SetCleared(cleared);
            // The appearance follows the story (2-1 puts on the chapter-2 look).
            EnsureHero();
            RefreshActor();
            RefreshHeader();
        }

        // A stage of this chapter reached its end.
        private void OnStageDone(StoryRun run, bool firstClear, int clearedBefore)
        {
            if (!firstClear)
                return;

            bool opened = false;
            foreach (FieldZone zone in fieldMap.Zones)
                opened |= zone.OpenAfter > clearedBefore && zone.OpenAfter <= cleared;
            hud.Toast(opened ? $"{run.Stage.id} 클리어 · 길이 열렸다" : $"{run.Stage.id} 클리어");

            // The final choice leads straight into its ending (the story player plays it next);
            // there is no next chapter to offer.
            if (FieldRules.AllCleared(fieldMap, cleared) && !run.Stage.HasFinalChoice)
                ShowChapterEnd();
        }

        // The chapter's last stage is cleared: say so, and offer the way on. Chapters without a
        // walkable map go on from the node map.
        private void ShowChapterEnd()
        {
            Sound.Play(SoundIds.FieldChapterClear);
            StoryBook book = map.Book;
            StoryChapter chapter = book.Chapter(fieldChapter);
            int nextCh = fieldChapter + 1;
            if (nextCh > book.chapters.Length)
            {
                hud.ShowNotice($"{chapter.label} 끝", $"{ChapterTitle(chapter)}의 이야기를 마쳤다.", "지도로", () => PickChapter(StoryProgressRules.CurrentChapter(book, map.Progress)), "머무른다");
                return;
            }
            StoryChapter next = book.Chapter(nextCh);
            bool walkable = FieldMaps.ForChapter(next.label) != null;
            hud.ShowNotice($"{chapter.label} 끝",
                $"{ChapterTitle(chapter)}의 이야기를 마쳤다.\n다음은 {ChapterTitle(next)}." + (walkable ? string.Empty : "\n아직 걸어 다닐 수 없어 지도에서 이어진다."),
                $"{next.label}으로", () => PickChapter(nextCh), "머무른다");
        }

        private static string ChapterTitle(StoryChapter chapter)
            => string.IsNullOrEmpty(chapter.title) ? chapter.label : $"{chapter.label} {chapter.title}";

        // A foot came down while walking: the sound of the floor under it.
        private void OnFootfall(Vector3 local)
        {
            if (fieldMap != null && shown)
                Sound.Play(SoundRules.FootstepFor(FieldRules.FloorAt(fieldMap, local.x, local.z)));
        }

        private void OnShownChanged(bool visible)
        {
            // The map's chapter music and air while it is up (it stays under a stage's cuts).
            if (visible && fieldMap != null)
            {
                Sound.Music(SoundRules.FieldMusicFor(fieldMap.ChapterLabel));
                Sound.Ambience(SoundRules.FieldAmbienceFor(fieldMap.ChapterLabel, FieldRules.InCutaway(fieldMap, walker.Position)));
            }
            if (!visible)
            {
                inReach = null;
                hud.HideAction();
                hud.SetStick(false, default, default, 0f);
                hud.SetTag(false, default, null);
            }
        }

        private void OnFieldUpdate(float deltaTime, Vector3 protagonist)
        {
            hero?.Place(protagonist, walker.Facing, walker.Pace, deltaTime);
            PlaceActor(deltaTime, false);
            markers.Tick(Time.time);
            hud.Tick(deltaTime);
            hud.SetStick(input.IsDragging, input.StickOrigin, input.StickOffset, FieldTouchInput.StickRadiusPixels);

            // The button of the target in reach: the stage to play, or one to see again.
            FieldTarget reachBefore = inReach;
            inReach = IsBlocked ? null : FieldRules.InReach(fieldMap, walker.Position, cleared);
            if (inReach != null && inReach != reachBefore)
                Sound.Play(SoundIds.FieldMarkerNear);
            // The chapter's music (a chapter changed on the map changes it too); the jail has its own air.
            Sound.Music(SoundRules.FieldMusicFor(fieldMap.ChapterLabel));
            Sound.Ambience(SoundRules.FieldAmbienceFor(fieldMap.ChapterLabel, FieldRules.InCutaway(fieldMap, walker.Position)));
            if (inReach == null)
            {
                hud.HideAction();
            }
            else
            {
                StoryStage stage = StageOf(inReach);
                hud.ShowAction($"{stage.id} {stage.name}", ActionWord(stage, FieldRules.StateOf(inReach, cleared)));
            }

            // The name of the stage to play floats over its place.
            FieldTarget current = fieldMap.TargetOf(cleared + 1);
            bool tagged = false;
            if (current != null)
            {
                Vector2 stand = current.ActorPosition;
                var head = new Vector3(stand.x, FieldRules.GroundAt(fieldMap, stand.x, stand.y) + 2.5f * current.Scale, stand.y);
                Vector3 screen = cameraRig.Camera.WorldToScreenPoint(world.Transform.TransformPoint(head));
                if (screen.z > 0f)
                {
                    StoryStage stage = StageOf(current);
                    hud.SetTag(true, screen, $"{stage.id} {stage.name}");
                    tagged = true;
                }
            }
            if (!tagged)
                hud.SetTag(false, default, null);
        }

        private static string ActionWord(StoryStage stage, FieldTargetState state)
        {
            if (state == FieldTargetState.Cleared)
                return "다시 보기";
            return stage.Kind == StoryStageKind.Story ? "말을 건다" : "싸움을 건다";
        }

        // The story's stage a target stands for.
        public StoryStage StageOf(FieldTarget target) => map.Book.stages[StageIndexOf(target)];

        private int StageIndexOf(FieldTarget target) => map.Book.StageIndicesOf(fieldChapter)[target.Stage - 1];

        // The start button was pressed: the existing stage player takes over from here. The map
        // hides while it plays and comes back, the protagonist where they stood, when it ends.
        public void StartStageInReach()
        {
            if (!shown || inReach == null || player.IsRunning)
                return;
            FieldTarget target = inReach;
            Sound.Play(SoundIds.FieldStageStart);
            walker.Stop();
            walker.Face(target.Position);
            map.PlayStage(StageIndexOf(target));
        }

        private void ShowChapterList()
        {
            var rows = new List<(int, string, bool)>();
            foreach (StoryChapter chapter in map.Book.chapters)
                rows.Add((chapter.ch, ChapterTitle(chapter), chapter.ch == fieldChapter));
            hud.ShowChapters(rows);
        }

        // A chapter with a walkable map is walked; any other is shown by the node map.
        public void PickChapter(int ch)
        {
            if (fieldMode && ch == fieldChapter)
                return;
            if (!EnterField(ch))
            {
                LeaveField();
                map.ShowChapter(ch);
            }
        }

        private void RefreshHeader()
        {
            if (hud == null || fieldMap == null || map.Book == null)
                return;
            StoryChapter chapter = map.Book.Chapter(fieldChapter);
            FieldTarget current = fieldMap.TargetOf(cleared + 1);
            string goal = current != null
                ? $"다음  {StageOf(current).id} {StageOf(current).name}"
                : "이 장을 마쳤다 · 장 바꾸기로 다음 장에";
            hud.SetHeader(ChapterTitle(chapter), goal, $"<b>{cleared}</b> / {fieldMap.StageCount} 클리어");
        }
    }
}
