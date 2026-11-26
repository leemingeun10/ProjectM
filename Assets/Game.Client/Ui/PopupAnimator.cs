using Game.Client.Audio;
using UnityEngine;

namespace Game.Client.Ui
{
    // Opens a popup the same way everywhere: 0.18 s from 0.92 to full size while fading in.
    // Sits on the popup's root; panel is the part that scales (the root itself if unset), and a
    // scrim under the root only fades.
    [DisallowMultipleComponent]
    public class PopupAnimator : MonoBehaviour
    {
        public const float Seconds = 0.18f;
        public const float StartScale = 0.92f;

        [SerializeField] private RectTransform panel;

        private CanvasGroup group;
        private float t;

        public void SetPanel(RectTransform target)
        {
            panel = target;
            // An OnEnable that ran before the panel was known scaled the root itself.
            transform.localScale = Vector3.one;
        }

        private void OnEnable()
        {
            if (group == null)
            {
                group = GetComponent<CanvasGroup>();
                if (group == null)
                    group = gameObject.AddComponent<CanvasGroup>();
            }
            t = 0f;
            Apply(0f);
            Sound.Play(SoundIds.UiPopup);
        }

        private void Update()
        {
            if (t >= Seconds)
                return;
            t += Time.unscaledDeltaTime;
            Apply(Mathf.Clamp01(t / Seconds));
        }

        private void Apply(float k)
        {
            float eased = 1f - (1f - k) * (1f - k);
            group.alpha = eased;
            RectTransform target = panel != null ? panel : (RectTransform)transform;
            if (panel != null && panel != transform)
                transform.localScale = Vector3.one;
            float s = Mathf.Lerp(StartScale, 1f, eased);
            target.localScale = new Vector3(s, s, 1f);
        }
    }
}
