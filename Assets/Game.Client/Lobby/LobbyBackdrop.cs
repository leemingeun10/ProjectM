using Game.Client.Field;
using UnityEngine;

namespace Game.Client.Lobby
{
    // The lobby's background: a chapter's walkable map rendered once from the map's own camera
    // at the spot where progress puts the protagonist, then softened by halving it down and
    // back up (each step bilinear). The map is built, drawn once and thrown away; only the small
    // blurred texture is kept, so nothing is drawn per frame for it.
    public static class LobbyBackdrop
    {
        public const int RenderWidth = 540;
        public const int RenderHeight = 960;
        // Smallest step of the blur, and the size kept.
        private const int Steps = 3;

        public static RenderTexture Render(FieldMap map, int cleared, Shader lit, Shader glow, Shader sky)
        {
            var world = new FieldWorld(map, lit, glow);
            Material skyMaterial = null;
            Material savedSkybox = RenderSettings.skybox;
            Color savedFog = RenderSettings.fogColor;
            float savedStart = RenderSettings.fogStartDistance, savedEnd = RenderSettings.fogEndDistance;
            RenderTexture full = null;
            try
            {
                world.SetCleared(cleared, true);
                world.SetActive(true);
                var rig = new FieldCameraRig(world.Transform);
                Vector2 spawn = FieldRules.Spawn(map, cleared);
                var protagonist = new Vector3(spawn.x, FieldRules.HeightAt(map, spawn.x, spawn.y), spawn.y);
                rig.Snap(protagonist);
                // Settle the see-through buildings for this camera before the one frame.
                world.Tick(10f, rig.Position, protagonist);

                FieldLook look = map.Look;
                if (sky != null)
                {
                    skyMaterial = new Material(sky) { name = "LobbySky" };
                    skyMaterial.SetColor("_TopColor", look.SkyTop);
                    skyMaterial.SetColor("_HorizonColor", look.SkyHorizon);
                    RenderSettings.skybox = skyMaterial;
                }
                RenderSettings.fogColor = look.Fog;
                RenderSettings.fogStartDistance = look.FogStart;
                RenderSettings.fogEndDistance = look.FogEnd;

                full = new RenderTexture(RenderWidth, RenderHeight, 24) { name = "LobbyMapFull", antiAliasing = 1 };
                Camera camera = rig.Camera;
                camera.targetTexture = full;
                camera.aspect = RenderWidth / (float)RenderHeight;
                world.Render(camera);
                camera.Render();
                camera.targetTexture = null;
                return Blur(full);
            }
            finally
            {
                RenderSettings.skybox = savedSkybox;
                RenderSettings.fogColor = savedFog;
                RenderSettings.fogStartDistance = savedStart;
                RenderSettings.fogEndDistance = savedEnd;
                if (skyMaterial != null)
                    Object.Destroy(skyMaterial);
                world.Dispose();
                if (full != null)
                {
                    full.Release();
                    Object.Destroy(full);
                }
            }
        }

        // Halve Steps times, then double back up twice: a cheap soft blur without a shader.
        private static RenderTexture Blur(RenderTexture source)
        {
            RenderTexture current = source;
            int w = source.width, h = source.height;
            var temps = new System.Collections.Generic.List<RenderTexture>();
            for (int i = 0; i < Steps; i++)
            {
                w /= 2;
                h /= 2;
                RenderTexture next = RenderTexture.GetTemporary(w, h, 0);
                next.filterMode = FilterMode.Bilinear;
                Graphics.Blit(current, next);
                temps.Add(next);
                current = next;
            }
            for (int i = 0; i < 2; i++)
            {
                w *= 2;
                h *= 2;
                RenderTexture next = RenderTexture.GetTemporary(w, h, 0);
                next.filterMode = FilterMode.Bilinear;
                Graphics.Blit(current, next);
                temps.Add(next);
                current = next;
            }
            var kept = new RenderTexture(w, h, 0) { name = "LobbyMapBlurred", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            Graphics.Blit(current, kept);
            foreach (RenderTexture t in temps)
                RenderTexture.ReleaseTemporary(t);
            return kept;
        }
    }
}
