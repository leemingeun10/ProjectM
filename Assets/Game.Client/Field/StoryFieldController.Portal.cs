using Game.Client.Audio;
using System.Collections;
using UnityEngine;

namespace Game.Client.Field
{
    // Ways between floors that do not touch (2장: the jail's door in the cliff and the steps up
    // out of the jail). Walking onto one end darkens the screen, puts the protagonist at the
    // other end and brings the screen back; nothing is walked or tapped meanwhile.
    public partial class StoryFieldController
    {
        private Coroutine passing;
        // Set once the protagonist has stood off every end, so arriving next to one, or spawning
        // on one, never takes them straight through.
        private bool portalArmed;

        public bool IsPassingThrough => passing != null;

        private void CheckPortal()
        {
            if (passing != null || fieldMap.Portals.Length == 0)
                return;
            FieldPortal portal = FieldRules.PortalAt(fieldMap, walker.Position, cleared, out bool inward);
            if (portal == null)
            {
                portalArmed = true;
                return;
            }
            if (!portalArmed)
                return;
            portalArmed = false;
            passing = StartCoroutine(PassThrough(portal, inward));
        }

        private IEnumerator PassThrough(FieldPortal portal, bool inward)
        {
            walker.Stop();
            Sound.Play(SoundIds.FieldJailDoor);
            yield return Fade(0f, 1f);
            Vector2 at = FieldRules.ArrivalOf(portal, inward, out float facing);
            walker.Teleport(at, facing);
            Vector3 protagonist = ProtagonistLocal();
            cameraRig.Snap(protagonist);
            hero?.Place(protagonist, walker.Facing, 0f, 0f);
            world.Tick(10f, cameraRig.Position, protagonist);
            yield return Fade(1f, 0f);
            passing = null;
        }

        private IEnumerator Fade(float from, float to)
        {
            float t = 0f;
            while (t < FieldTuning.PortalFadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                hud.SetFade(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / FieldTuning.PortalFadeSeconds)));
                yield return null;
            }
            hud.SetFade(to);
        }

        // A way through cut short (the screen left, a chapter changed): the screen comes back.
        private void CancelPassing()
        {
            if (passing != null)
                StopCoroutine(passing);
            passing = null;
            portalArmed = false;
            if (hudRoot != null)
                hud?.SetFade(0f);
        }
    }
}
