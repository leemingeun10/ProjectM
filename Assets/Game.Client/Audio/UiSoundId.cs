using UnityEngine;

namespace Game.Client.Audio
{
    // The sound a button makes when touched, instead of ui.button (InkPressFeedback reads it).
    [DisallowMultipleComponent]
    public sealed class UiSoundId : MonoBehaviour
    {
        public string Id = SoundIds.UiButton;
    }
}
