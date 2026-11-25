using System.Collections.Generic;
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
        private Transform figure;
        private FieldTarget inReach;

        public FieldHud Hud => hud;
        public FieldMarkers Markers => markers;
        public FieldTarget InReach => inReach;

        private bool IsBlocked => hud != null && hud.IsModalOpen;

        private void OnHudBuilt()
        {
            Text sample = GetComponentInChildren<Text>(true);
            Font font = sample != null ? sample.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hud = new FieldHud(hudRoot, font);
            hud.ExitClicked += () => flow.GoTo(GameScreen.Home);
            hud.ActionClicked += StartStageInReach;
            hud.ChapterButtonClicked += ShowChapterList;
            hud.ChapterPicked += PickChapter;
        }

        private void OnWorldBuilt()
        {
            markers = new FieldMarkers(world, glowShader);

            // A stand-in until the protagonist's model walks here.
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Protagonist";
            Destroy(capsule.GetComponent<Collider>());
            capsule.transform.SetParent(world.Transform, false);
            capsule.transform.localScale = new Vector3(0.7f, 0.85f, 0.7f);
            capsule.GetComponent<Renderer>().sharedMaterial = world.LitMaterial;
            figure = capsule.transform;
        }

        private void OnWorldDisposing()
        {
            markers?.Dispose();
            markers = null;
            figure = null;
            inReach = null;
        }

        private void OnEnteredField()
        {
            hud.HideChapters();
            hud.HideNotice();
            PlaceFigure(ProtagonistLocal());
            RefreshHeader();
        }

        private void OnProgressSynced(bool instantly)
        {
            markers.SetCleared(cleared);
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

            if (FieldRules.AllCleared(fieldMap, cleared))
                ShowChapterEnd();
        }

        // The chapter's last stage is cleared: say so, and offer the way on. Chapters without a
        // walkable map go on from the node map.
        private void ShowChapterEnd()
        {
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

        private void OnShownChanged(bool visible)
        {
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
            PlaceFigure(protagonist);
            markers.Tick(Time.time);
            hud.Tick(deltaTime);
            hud.SetStick(input.IsDragging, input.StickOrigin, input.StickOffset, FieldTouchInput.StickRadiusPixels);

            // The button of the target in reach: the stage to play, or one to see again.
            inReach = IsBlocked ? null : FieldRules.InReach(fieldMap, walker.Position, cleared);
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
                var head = new Vector3(current.Position.x, FieldRules.HeightAt(fieldMap, current.Position.x, current.Position.y) + 2.5f * current.Scale, current.Position.y);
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

        private void PlaceFigure(Vector3 protagonist)
        {
            if (figure == null)
                return;
            figure.localPosition = protagonist + Vector3.up * 0.85f;
            figure.localRotation = Quaternion.Euler(0f, walker.Facing, 0f);
        }
    }
}
