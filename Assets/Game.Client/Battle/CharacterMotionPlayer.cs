using System.Collections;
using UnityEngine;

namespace Game.Client.Battle
{
    // Plays a sequence of action clips (see CombatClipSelector) on one character, then returns to Idle.
    // A new request mid-sequence restarts from the new sequence. The sword trail emits only while
    // an action sequence is playing.
    //
    // Wait time is accumulated as deltaTime * animator.speed, so PlaybackSpeed (including 0 for
    // pause) scales both the clip and the wait before returning to Idle.
    //
    // PlayTurn with a hidden technique id also streams that technique's qi off the sword tip
    // (SwordQiEffect) while the clip plays, fading it out as the character returns to Idle.
    //
    // Being hit (the battle replay, see TurnMotionPlan):
    //   PlayStance  takes the ready stance without swinging (no trail)
    //   PlayHit     the hit clip, light or heavy; a heavy one also shoves the fighter back
    //   PlayFlinch  a short lean back in the middle of the fighter's own attack
    //   PlayBounce  knocked back a little off a parry
    // The lean and the shove move the root transform in code (Apply Root Motion is off, so the
    // Animator never writes it); the hit clips themselves keep the hips and feet where the ready
    // stance has them.
    [RequireComponent(typeof(Animator))]
    public class CharacterMotionPlayer : MonoBehaviour
    {
        public const string IdleState = "Idle";
        public const string SlashState = "Slash";
        public const string GuardState = "Guard";
        // The stance a fighter waits in when it does not attack, and the hit clips that start
        // from it (baked per model by the character pipeline's HitReactionBaker).
        public const string ReadyState = "Battle_Ready";
        public const string HitLightState = "Hit_Light";
        public const string HitHeavyState = "Hit_Heavy";

        // Combat clips are cut from longer AI takes and neither start nor end in the Idle pose, so
        // every change of state blends over this long. Clip time still starts at 0 when Play is
        // called, so a clip's strike frame lands at the same moment it would with a hard cut.
        private const float CrossFadeSeconds = 0.12f;
        // Into a hit clip from the ready stance, which it starts in: short, so the body is already
        // going back as the strike lands. Out of an attack the feet are somewhere else entirely,
        // so that change takes the usual CrossFadeSeconds.
        private const float HitCrossFadeSeconds = 0.05f;

        [SerializeField] private TrailRenderer swordTrail;

        // Code-driven jolts of the root: lean back (degrees) and slide back (metres) over Out
        // seconds, stay for Hold, come back over Back.
        private readonly struct Jolt
        {
            public readonly float Lean, Push, Out, Hold, Back;
            public Jolt(float lean, float push, float outSeconds, float hold, float back)
            {
                Lean = lean; Push = push; Out = outSeconds; Hold = hold; Back = back;
            }
        }

        private static readonly Jolt FlinchJolt = new Jolt(5f, 0f, 0.15f, 0f, 0.15f);
        private static readonly Jolt BounceJolt = new Jolt(3f, 0.10f, 0.08f, 0f, 0.28f);
        private static readonly Jolt HeavyHitJolt = new Jolt(0f, 0.30f, 0.15f, 0.22f, 0.30f);

        private Animator animator;
        private SwordQiEffect qi;
        private Coroutine playRoutine;
        private Coroutine hitRoutine;
        // An attack clip (started by Play / PlayTurn) is still running.
        private bool swinging;
        private Quaternion baseRotation;
        private Vector3 basePosition;

        public float PlaybackSpeed
        {
            get => animator.speed;
            set => animator.speed = value;
        }

        public Vector3 SwordTipPosition => swordTrail != null ? swordTrail.transform.position : transform.position + Vector3.up;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            baseRotation = transform.localRotation;
            basePosition = transform.localPosition;
            if (swordTrail != null)
                qi = SwordQiEffect.Create(swordTrail.transform, swordTrail);
            SetTrail(false);
        }

        private void OnDisable()
        {
            playRoutine = null;
            hitRoutine = null;
            swinging = false;
            ResetRoot();
            SetTrail(false);
        }

        // A short lean back around the feet in the middle of the fighter's own attack.
        public void PlayFlinch() => StartJolt(FlinchJolt);

        // Knocked back a little, with a slight lean, as the blades meet.
        public void PlayBounce() => StartJolt(BounceJolt);

        // Takes the ready stance without swinging: no trail, no qi. Returns to Idle like any clip
        // unless a hit takes over first.
        public void PlayStance()
        {
            qi?.Stop();
            if (playRoutine != null)
                StopCoroutine(playRoutine);
            playRoutine = StartCoroutine(PlayThenIdle(new[] { ReadyState }, CrossFadeSeconds, false));
        }

        // The hit clip, replacing whatever was playing; a heavy hit also shoves the fighter back.
        public void PlayHit(bool heavy)
        {
            qi?.End();
            if (playRoutine != null)
                StopCoroutine(playRoutine);
            SetTrail(false);
            float fade = swinging ? CrossFadeSeconds : HitCrossFadeSeconds;
            playRoutine = StartCoroutine(PlayThenIdle(new[] { heavy ? HitHeavyState : HitLightState }, fade, false));
            if (heavy)
                StartJolt(HeavyHitJolt);
        }

        private void StartJolt(Jolt jolt)
        {
            if (hitRoutine != null)
                StopCoroutine(hitRoutine);
            hitRoutine = StartCoroutine(RunJolt(jolt));
        }

        // Moves the whole character around its feet. Relies on Apply Root Motion being off so the
        // Animator never writes the root transform. Time follows the animator's speed, so it
        // pauses and doubles with the clips.
        private IEnumerator RunJolt(Jolt jolt)
        {
            float total = jolt.Out + jolt.Hold + jolt.Back;
            float elapsed = 0f;
            while (elapsed < total)
            {
                float amount = elapsed < jolt.Out ? EaseOut(elapsed / jolt.Out)
                    : elapsed < jolt.Out + jolt.Hold ? 1f
                    : 1f - Mathf.SmoothStep(0f, 1f, (elapsed - jolt.Out - jolt.Hold) / jolt.Back);
                ApplyRoot(jolt.Lean * amount, jolt.Push * amount);
                yield return null;
                elapsed += Time.deltaTime * animator.speed;
            }

            ResetRoot();
            hitRoutine = null;
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);

        private void ApplyRoot(float leanDegrees, float pushMetres)
        {
            transform.localRotation = baseRotation * Quaternion.Euler(-leanDegrees, 0f, 0f);
            transform.localPosition = basePosition + baseRotation * Vector3.back * pushMetres;
        }

        private void ResetRoot()
        {
            transform.localRotation = baseRotation;
            transform.localPosition = basePosition;
        }

        public void Play(params string[] states)
        {
            qi?.Stop();
            if (playRoutine != null)
                StopCoroutine(playRoutine);
            playRoutine = StartCoroutine(PlayThenIdle(states, CrossFadeSeconds, true));
        }

        // One turn's clip; hiddenTechniqueId (null for an ordinary turn) adds that technique's qi.
        public void PlayTurn(string state, string hiddenTechniqueId)
        {
            Play(state);
            if (qi != null && HiddenTechniqueQiColors.TryGet(hiddenTechniqueId, out Color color))
                qi.Begin(color);
        }

        public void StopToIdle()
        {
            if (playRoutine != null)
            {
                StopCoroutine(playRoutine);
                playRoutine = null;
            }

            animator.Play(IdleState, 0, 0f);
            SetTrail(false);
            swinging = false;
            qi?.Stop();

            if (hitRoutine != null)
            {
                StopCoroutine(hitRoutine);
                hitRoutine = null;
            }

            ResetRoot();
        }

        // Drives another model's Animator from now on (CharacterModelSwitcher), keeping the
        // playback speed. Whatever was playing stops; the new model starts in Idle.
        public void UseAnimator(Animator next)
        {
            if (animator == null)
                animator = GetComponent<Animator>();
            if (next == null || next == animator)
                return;

            float speed = animator.speed;
            if (playRoutine != null)
            {
                StopCoroutine(playRoutine);
                playRoutine = null;
            }
            if (hitRoutine != null)
            {
                StopCoroutine(hitRoutine);
                hitRoutine = null;
            }
            ResetRoot();
            SetTrail(false);
            swinging = false;
            qi?.Stop();

            animator = next;
            animator.speed = speed;
            animator.Play(IdleState, 0, 0f);
        }

        private IEnumerator PlayThenIdle(string[] states, float fadeIn, bool trail)
        {
            SetTrail(trail);
            swinging = trail;
            foreach (string state in states)
            {
                animator.CrossFadeInFixedTime(state, fadeIn, 0, 0f);
                float length = GetClipLength(state);
                float elapsed = 0f;
                while (elapsed < length)
                {
                    yield return null;
                    elapsed += Time.deltaTime * animator.speed;
                }
            }

            animator.CrossFadeInFixedTime(IdleState, CrossFadeSeconds, 0, 0f);
            SetTrail(false);
            swinging = false;
            qi?.End();
            playRoutine = null;
        }

        private void SetTrail(bool on)
        {
            if (swordTrail == null)
                return;

            // Clear on start so the new swing doesn't connect to where the blade was last time.
            if (on && !swordTrail.emitting)
                swordTrail.Clear();
            swordTrail.emitting = on;
        }

        private float GetClipLength(string clipName)
        {
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
            {
                if (clip.name == clipName)
                    return clip.length;
            }

            Debug.LogWarning($"[CharacterMotionPlayer] Clip '{clipName}' not found on {animator.name}'s controller.");
            return 0f;
        }
    }
}
