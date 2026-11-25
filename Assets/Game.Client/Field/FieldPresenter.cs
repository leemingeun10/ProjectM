using UnityEngine;

namespace Game.Client.Field
{
    // Which walkable map is on screen, and through which camera. Kept apart from the controller so
    // the two ways it went wrong can be tested:
    //  - a map built while another was showing (changing chapter on the map) must be shown in
    //    its place, not left hidden with no camera drawing the screen;
    //  - putting the map away after its objects were destroyed (leaving Play mode, unloading the
    //    scene) must not touch them.
    public sealed class FieldPresenter
    {
        private FieldWorld presentedWorld;
        private Camera presentedCamera;

        public bool Shown { get; private set; }

        // Shows (or hides) this map through this camera. Returns true when the map as a whole
        // came on screen or went off it, so the caller hands the screen over (battle camera, sky,
        // fog, HUD); a swap of one map for another while shown returns false.
        public bool Apply(bool visible, FieldWorld world, Camera camera)
        {
            bool changed = visible != Shown;
            if (!changed && (!visible || (world == presentedWorld && camera == presentedCamera)))
                return false;

            // The map shown before, if it is another one, is put away (it may already be gone).
            if (presentedWorld != null && presentedWorld != world)
                presentedWorld.SetActive(false);
            if (presentedCamera != null && presentedCamera != camera)
                presentedCamera.enabled = false;

            Shown = visible;
            world?.SetActive(visible);
            // A destroyed camera compares equal to null.
            if (camera != null)
                camera.enabled = visible;
            presentedWorld = visible ? world : null;
            presentedCamera = visible ? camera : null;
            return changed;
        }
    }
}
