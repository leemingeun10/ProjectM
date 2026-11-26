using System.Collections.Generic;
using Game.Client.Field;
using Game.Client.Flow;
using Game.Client.Ui;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Client.Story
{
    // The 스토리 tab: one card per chapter after the prologue (1장, 2장, 3장, 종장) with how far
    // it has been played. A chapter the story has reached opens on the Story screen: its
    // walkable map where it has one, the node map otherwise (종장). Later chapters are locked.
    // Built in code under this object on first enable.
    public class StoryChaptersScreen : MonoBehaviour
    {
        private const float CardHeight = 230f;

        [SerializeField] private GameFlowController flow;
        [SerializeField] private StoryFieldController field;
        [SerializeField] private TextAsset storyData;

        private StoryBook book;
        private RectTransform list;
        private TextMeshProUGUI summary;
        private readonly List<(int ch, Button card, TextMeshProUGUI detail, Image bar)> cards = new List<(int, Button, TextMeshProUGUI, Image)>();

        private void OnEnable()
        {
            if (list == null)
                Build();
            Refresh();
        }

        private void Build()
        {
            try
            {
                book = StoryBook.Parse(storyData != null ? storyData.text : null);
            }
            catch (StoryDataException e)
            {
                Debug.LogError($"[StoryTab] 스토리 데이터를 읽을 수 없습니다: {e.Message}", this);
            }

            var root = (RectTransform)transform;
            Image background = UiKit.Image(root, "Background", InkTheme.Charcoal);
            UiKit.Stretch(background.rectTransform);

            summary = UiKit.Label(root, "Summary", "", 32, InkTheme.TextMuted, UiFace.Body, TextAlignmentOptions.MidlineLeft);
            UiKit.Band(summary.rectTransform, true, 24f, 70f);
            summary.rectTransform.offsetMin = new Vector2(56f, summary.rectTransform.offsetMin.y);

            list = UiKit.Rect(root, "Chapters");
            UiKit.Stretch(list, 40f, 24f, 40f, 110f);
            var layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 28f;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childAlignment = TextAnchor.UpperCenter;

            if (book == null)
                return;
            foreach (StoryChapter chapter in book.chapters)
            {
                // The prologue plays by itself the first time the story is opened.
                if (chapter.ch == 1)
                    continue;
                int ch = chapter.ch;
                Button card = UiKit.Button(list, $"Chapter{ch}", "", UiButtonKind.Secondary, () => Open(ch));
                var rt = (RectTransform)card.transform;
                rt.sizeDelta = new Vector2(0f, CardHeight);

                TextMeshProUGUI title = UiKit.LabelOf(card);
                title.text = string.IsNullOrEmpty(chapter.title) ? chapter.label : $"{chapter.label}  <size=40>{chapter.title}</size>";
                title.font = UiFonts.Get(UiFace.Title) ?? title.font;
                title.fontStyle = FontStyles.Normal;
                title.fontSize = 56;
                title.alignment = TextAlignmentOptions.TopLeft;
                UiKit.Stretch(title.rectTransform, 44f, 0f, 44f, 34f);

                TextMeshProUGUI detail = UiKit.Label(rt, "Detail", "", 30, InkTheme.TextMuted, UiFace.Body, TextAlignmentOptions.BottomLeft);
                UiKit.Stretch(detail.rectTransform, 46f, 58f, 46f, 0f);

                Image track = UiKit.Image(rt, "Track", new Color(1f, 1f, 1f, 0.12f));
                UiKit.Place(track.rectTransform, new Vector2(0f, 0f), new Vector2(46f, 34f), new Vector2(0f, 6f));
                track.rectTransform.anchorMax = new Vector2(1f, 0f);
                track.rectTransform.offsetMax = new Vector2(-46f, track.rectTransform.offsetMax.y);
                Image bar = UiKit.Image(track.transform, "Fill", InkTheme.Gold);
                bar.sprite = BrushTexture.Sprite;
                bar.type = Image.Type.Filled;
                bar.fillMethod = Image.FillMethod.Horizontal;
                UiKit.Stretch(bar.rectTransform, 0f, -4f, 0f, -4f);
                cards.Add((ch, card, detail, bar));
            }
        }

        private void Refresh()
        {
            if (book == null)
                return;
            StoryProgress progress = StoryProgressStore.Load(book);
            int current = StoryProgressRules.CurrentChapter(book, progress);
            summary.text = $"이야기  {StoryProgressRules.ClearedTotal(progress)} / {book.PlayCount}";
            foreach ((int ch, Button card, TextMeshProUGUI detail, Image bar) in cards)
            {
                List<int> stages = book.StageIndicesOf(ch);
                bool ending = stages.Count > 0 && book.stages[stages[0]].IsEnding;
                int total = ending ? 1 : stages.Count;
                int cleared = ending ? (progress.EndingCleared ? 1 : 0) : FieldRules.ClearedInChapter(book, progress, ch);
                bool open = ch <= current && progress.Cleared > 0;
                card.interactable = open;
                bool hasMap = FieldMaps.ForChapter(book.Chapter(ch).label) != null;
                string where = hasMap ? "걷는 지도" : "이야기 지도";
                detail.text = !open ? "잠김 · 앞 장을 마치면 열린다"
                    : cleared >= total ? $"모두 마침 · {where}"
                    : ch == current ? $"진행 중  {cleared} / {total} · {where}"
                    : $"{cleared} / {total} · {where}";
                bar.fillAmount = total > 0 ? cleared / (float)total : 0f;
            }
        }

        private void Open(int ch)
        {
            if (flow.IsTransitioning)
                return;
            field.RequestChapter(ch);
            flow.GoTo(GameScreen.Story);
        }
    }
}
