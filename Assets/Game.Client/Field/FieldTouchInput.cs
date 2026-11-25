using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Game.Client.Field
{
    // Touch (and mouse) on the walkable map: a see-through layer under the map's buttons, so a
    // press on a button never reaches it.
    //  - A press that moves past the drag threshold becomes a stick anchored where the finger
    //    went down: Direction points the way it is pushed (x east, y north), up to full speed
    //    at the stick's radius.
    //  - A short press that does not move is a tap: Tapped gives its screen position.
    // In the editor (or with a keyboard attached) WASD and the arrow keys walk too.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class FieldTouchInput : Graphic, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        // The canvas is laid out for a screen this wide; pixel figures scale with the real one.
        private const float ReferenceWidth = 1080f;

        private int pointerId = int.MinValue;
        private Vector2 pressPosition;
        private float pressTime;
        private bool dragging;
        private Vector2 stick;

        public event Action<Vector2> Tapped;

        public bool IsDragging => dragging;
        // Where the finger went down and where it is, in screen pixels (for drawing the stick).
        public Vector2 StickOrigin => pressPosition;
        public Vector2 StickOffset { get; private set; }

        private static float PixelScale => Screen.width / ReferenceWidth;
        public static float StickRadiusPixels => FieldTuning.JoystickRadius * PixelScale;

        // The direction asked for this frame: the stick while dragging, else the keys.
        public Vector2 Direction
        {
            get
            {
                if (dragging)
                    return stick;
                Keyboard keys = Keyboard.current;
                if (keys == null)
                    return Vector2.zero;
                var d = new Vector2(
                    (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f),
                    (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f));
                return d.sqrMagnitude > 1f ? d.normalized : d;
            }
        }

        protected override void Awake()
        {
            base.Awake();
            color = Color.clear;
            raycastTarget = true;
        }

        // Nothing to draw: the layer only catches presses.
        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();

        protected override void OnDisable()
        {
            base.OnDisable();
            Release();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (pointerId != int.MinValue)
                return;
            pointerId = eventData.pointerId;
            pressPosition = eventData.position;
            pressTime = Time.unscaledTime;
            dragging = false;
            stick = Vector2.zero;
            StickOffset = Vector2.zero;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId)
                return;
            Vector2 offset = eventData.position - pressPosition;
            if (!dragging && offset.magnitude > FieldTuning.DragThreshold * PixelScale)
                dragging = true;
            if (!dragging)
                return;
            float radius = StickRadiusPixels;
            StickOffset = Vector2.ClampMagnitude(offset, radius);
            stick = StickOffset / radius;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != pointerId)
                return;
            bool tap = !dragging && Time.unscaledTime - pressTime <= FieldTuning.TapSeconds;
            Vector2 at = eventData.position;
            Release();
            if (tap)
                Tapped?.Invoke(at);
        }

        private void Release()
        {
            pointerId = int.MinValue;
            dragging = false;
            stick = Vector2.zero;
            StickOffset = Vector2.zero;
        }
    }
}
