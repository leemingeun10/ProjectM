using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Client.Field
{
    // The marks on the map's stage places: a jade ring and a beam of light on the stage to play,
    // a faint ink ring where a stage was played (it can be seen again there), nothing on stages
    // still to come.
    public sealed class FieldMarkers : IDisposable
    {
        private sealed class Mark
        {
            public FieldTarget Target;
            public GameObject Current;
            public GameObject Cleared;
        }

        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private readonly List<Mark> marks = new List<Mark>();
        private readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        private readonly Material currentMaterial;

        public FieldMarkers(FieldWorld world, Shader glowShader)
        {
            currentMaterial = Own(new Material(glowShader) { name = "FieldMarkCurrent" });
            Material clearedMaterial = Own(new Material(glowShader) { name = "FieldMarkCleared" });

            Color jade = FieldPalette.Jade;
            var m = new FieldMeshBuilder();
            m.Ring(new Vector3(0f, 0.04f, 0f), 0.78f, 0.98f, 32, jade, jade);
            m.Ring(new Vector3(0f, 0.035f, 0f), 0.98f, 1.5f, 32, Alpha(jade, 0.35f), Alpha(jade, 0f));
            m.Ring(new Vector3(0f, 0.035f, 0f), 0.4f, 0.78f, 32, Alpha(jade, 0f), Alpha(jade, 0.3f));
            m.Tube(new Vector3(0f, 0.05f, 0f), 0.62f, 0.5f, 7f, 20, Alpha(jade, 0.34f), Alpha(jade, 0f));
            Mesh currentMesh = Own(m.ToMesh("FieldMarkCurrent"));

            m.Clear();
            Color ink = FieldPalette.Ink;
            m.Ring(new Vector3(0f, 0.03f, 0f), 0.62f, 0.74f, 28, Alpha(ink, 0.32f), Alpha(ink, 0.32f));
            m.Ring(new Vector3(0f, 0.03f, 0f), 0.2f, 0.3f, 16, Alpha(ink, 0.26f), Alpha(ink, 0.26f));
            Mesh clearedMesh = Own(m.ToMesh("FieldMarkCleared"));

            foreach (FieldTarget target in world.Map.Targets)
            {
                var at = new Vector3(target.Position.x, FieldRules.HeightAt(world.Map, target.Position.x, target.Position.y), target.Position.y);
                marks.Add(new Mark
                {
                    Target = target,
                    Current = Make($"Mark {target.Stage} current", world.Transform, at, currentMesh, currentMaterial),
                    Cleared = Make($"Mark {target.Stage} cleared", world.Transform, at, clearedMesh, clearedMaterial),
                });
            }
        }

        private static GameObject Make(string name, Transform parent, Vector3 at, Mesh mesh, Material material)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            go.SetActive(false);
            return go;
        }

        public void SetCleared(int cleared)
        {
            foreach (Mark mark in marks)
            {
                FieldTargetState state = FieldRules.StateOf(mark.Target, cleared);
                mark.Current.SetActive(state == FieldTargetState.Current);
                mark.Cleared.SetActive(state == FieldTargetState.Cleared);
            }
        }

        // What is shown on a stage's place right now (for checks).
        public FieldTargetState Shown(FieldTarget target)
        {
            foreach (Mark mark in marks)
            {
                if (mark.Target == target)
                    return mark.Current.activeSelf ? FieldTargetState.Current : mark.Cleared.activeSelf ? FieldTargetState.Cleared : FieldTargetState.Hidden;
            }
            return FieldTargetState.Hidden;
        }

        // A slow breath on the mark of the stage to play.
        public void Tick(float time)
        {
            float pulse = 0.82f + 0.18f * Mathf.Sin(time * 2.4f);
            currentMaterial.SetColor(ColorId, new Color(1f, 1f, 1f, pulse));
            foreach (Mark mark in marks)
            {
                if (mark.Current.activeSelf)
                    mark.Current.transform.localRotation = Quaternion.Euler(0f, time * 20f, 0f);
            }
        }

        private static Color Alpha(Color c, float a) => new Color(c.r, c.g, c.b, a);

        private T Own<T>(T item) where T : UnityEngine.Object
        {
            owned.Add(item);
            return item;
        }

        public void Dispose()
        {
            foreach (UnityEngine.Object item in owned)
            {
                if (item == null)
                    continue;
                if (Application.isPlaying)
                    UnityEngine.Object.Destroy(item);
                else
                    UnityEngine.Object.DestroyImmediate(item);
            }
            owned.Clear();
        }
    }
}
