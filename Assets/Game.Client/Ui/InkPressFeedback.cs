using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.Client.Ui
{
    // Every button's touch response: it sinks a little while held (the darkening comes from its
    // ColorBlock's pressed colour) and a disabled one is faded. NavShell adds it to every
    // Selectable on the canvas, so code-built screens get it too.
    [DisallowMultipleComponent]
    public class InkPressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public const float PressedScale = 0.95f;
        public const float DisabledAlpha = 0.45f;
        // Scale units per second.
        private const float Speed = 1.2f;

        private Selectable selectable;
        private CanvasGroup group;
        private bool held;
        private float scale = 1f;

        public static void AttachAll(Transform root)
        {
            foreach (Selectable s in root.GetComponentsInChildren<Selectable>(true))
            {
                if (s.GetComponent<InkPressFeedback>() == null)
                    s.gameObject.AddComponent<InkPressFeedback>();
            }
        }

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
            group = GetComponent<CanvasGroup>();
            if (group == null)
                group = gameObject.AddComponent<CanvasGroup>();
        }

        private void OnDisable()
        {
            held = false;
            scale = 1f;
            transform.localScale = Vector3.one;
        }

        public void OnPointerDown(PointerEventData eventData) => held = selectable == null || selectable.IsInteractable();

        public void OnPointerUp(PointerEventData eventData) => held = false;

        public void OnPointerExit(PointerEventData eventData) => held = false;

        private void LateUpdate()
        {
            bool interactable = selectable == null || selectable.IsInteractable();
            group.alpha = interactable ? 1f : DisabledAlpha;
            float want = held && interactable ? PressedScale : 1f;
            if (Mathf.Approximately(scale, want))
                return;
            scale = Mathf.MoveTowards(scale, want, Speed * Time.unscaledDeltaTime);
            transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
