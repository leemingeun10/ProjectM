using UnityEngine;

namespace Game.Client.Field
{
    // The walkable map's own camera: behind (south of) and above the protagonist, looking north
    // and a little down, its heading fixed. It follows only part of the sideways position, so
    // the street slides past rather than the whole view swinging. The battle camera is a
    // different object and is not touched here.
    public sealed class FieldCameraRig
    {
        public readonly Camera Camera;
        private readonly Transform root;
        private Vector3 position;

        public FieldCameraRig(Transform root)
        {
            this.root = root;
            var go = new GameObject("FieldCamera");
            go.transform.SetParent(root, false);
            Camera = go.AddComponent<Camera>();
            Camera.fieldOfView = FieldTuning.CameraFieldOfView;
            Camera.nearClipPlane = 0.3f;
            Camera.farClipPlane = 320f;
            Camera.clearFlags = CameraClearFlags.Skybox;
            Camera.depth = 5f;
            Camera.allowHDR = true;
            go.transform.localRotation = Quaternion.Euler(FieldTuning.CameraPitch, 0f, 0f);
            Camera.enabled = false;
        }

        // In the map's frame.
        public Vector3 Position => position;

        public void Snap(Vector3 protagonist)
        {
            position = FieldOcclusion.CameraPosition(protagonist);
            Camera.transform.localPosition = position;
        }

        public void Follow(Vector3 protagonist, float deltaTime)
        {
            Vector3 want = FieldOcclusion.CameraPosition(protagonist);
            position = Vector3.Lerp(position, want, 1f - Mathf.Exp(-FieldTuning.CameraFollowRate * deltaTime));
            Camera.transform.localPosition = position;
        }

        // The floor point under a screen position, in the map's (x, z). The floor is not flat
        // (the bridge), so the ray is dropped onto the floor's height a few times over.
        public bool ScreenToFloor(Vector2 screen, FieldMap map, out Vector2 point)
        {
            Ray ray = Camera.ScreenPointToRay(screen);
            Vector3 origin = root.InverseTransformPoint(ray.origin);
            Vector3 direction = root.InverseTransformDirection(ray.direction);
            point = default;
            if (direction.y >= -1e-4f)
                return false;

            float height = 0f;
            for (int i = 0; i < 6; i++)
            {
                float t = (height - origin.y) / direction.y;
                if (t <= 0f)
                    return false;
                Vector3 hit = origin + direction * t;
                point = new Vector2(hit.x, hit.z);
                float floor = FieldRules.HeightAt(map, hit.x, hit.z);
                if (Mathf.Abs(floor - height) < 0.01f)
                    break;
                height = floor;
            }
            return true;
        }
    }
}
