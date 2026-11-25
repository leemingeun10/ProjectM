using Game.Client.Story;
using UnityEngine;

namespace Game.Client.Field
{
    // What the walkable map puts on show besides the map itself: the protagonist's figure.
    public partial class StoryFieldController
    {
        private Transform figure;

        private void OnWorldBuilt()
        {
            // A stand-in until the protagonist's model walks here.
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Protagonist";
            Destroy(capsule.GetComponent<Collider>());
            capsule.transform.SetParent(world.Transform, false);
            capsule.transform.localScale = new Vector3(0.7f, 0.85f, 0.7f);
            capsule.GetComponent<Renderer>().sharedMaterial = world.LitMaterial;
            figure = capsule.transform;
        }

        private void OnWorldDisposing() => figure = null;

        private void OnEnteredField() => PlaceFigure(ProtagonistLocal());

        private void OnProgressSynced(bool instantly)
        {
        }

        private void OnStageDone(StoryRun run, bool firstClear, int clearedBefore)
        {
        }

        private void OnShownChanged(bool visible)
        {
        }

        private void OnFieldUpdate(float deltaTime, Vector3 protagonist) => PlaceFigure(protagonist);

        private void PlaceFigure(Vector3 protagonist)
        {
            if (figure == null)
                return;
            figure.localPosition = protagonist + Vector3.up * 0.85f;
            figure.localRotation = Quaternion.Euler(0f, walker.Facing, 0f);
        }
    }
}
