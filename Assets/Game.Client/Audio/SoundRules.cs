using System.Collections.Generic;
using Game.Client.Field;
using Game.Client.Flow;
using Game.Client.Story;
using Game.Sim.Battle;
using UnityEngine;

namespace Game.Client.Audio
{
    // Which sound goes with what. Pure, so it is tested.
    public static class SoundRules
    {
        // Music crossfade between screens, and how far music drops under a cut's lines.
        public const float CrossfadeSeconds = 0.75f;
        public const float DuckLevel = 0.35f;
        public const float DuckSeconds = 0.3f;
        // A second copy of the same effect sooner than this after the last is dropped.
        public const float SameSoundGap = 0.04f;
        // A stopped loop (the workshop's drawing) fades out this fast instead of cutting off.
        public const float LoopStopSeconds = 0.06f;

        // Boss and series battles: a 보스 stage, a stage tagged 중간 보스, or one of more than one
        // opponent fought back to back (연전). Part 1: 1-6, 2-5, 2-7, 3-2, 3-7.
        public static bool IsBossOrSeries(StoryStage stage)
        {
            if (stage == null)
                return false;
            if (stage.kind == "boss")
                return true;
            if (stage.tags != null)
            {
                foreach (string tag in stage.tags)
                {
                    if (tag == "중간 보스")
                        return true;
                }
            }
            return stage.battles != null && stage.battles.Length > 1;
        }

        public static string BattleMusicFor(StoryStage stage) => IsBossOrSeries(stage) ? SoundIds.MusicBattleBoss : SoundIds.MusicBattle;

        // The music a screen starts when it is entered. Null: the screen picks its own (the story
        // screen: the map's chapter, or the lobby music on the node map); Battle takes the music
        // the battle asked for (Sound.SetNextBattleMusic).
        public static string MusicForScreen(GameScreen screen)
        {
            switch (screen)
            {
                case GameScreen.Story:
                case GameScreen.Battle:
                    return null;
                default:
                    return SoundIds.MusicLobby;
            }
        }

        public static string FieldMusicFor(string chapterLabel)
        {
            switch (chapterLabel)
            {
                case "1장": return SoundIds.MusicField1;
                case "2장": return SoundIds.MusicField2;
                case "3장": return SoundIds.MusicField3;
                default: return SoundIds.MusicLobby;
            }
        }

        public static string FieldAmbienceFor(string chapterLabel, bool inJail)
        {
            if (inJail)
                return SoundIds.AmbJail;
            switch (chapterLabel)
            {
                case "1장": return SoundIds.AmbRiver;
                case "2장": return SoundIds.AmbValleyWind;
                case "3장": return SoundIds.AmbMountain;
                default: return null;
            }
        }

        // 흙 (earth, sand), 돌 (paving, rock, steps), 나무 (planks: the bridge).
        public static string FootstepFor(FieldGround ground)
        {
            switch (ground)
            {
                case FieldGround.Planks: return SoundIds.StepWood;
                case FieldGround.Paving:
                case FieldGround.Rock:
                case FieldGround.Steps: return SoundIds.StepStone;
                default: return SoundIds.StepEarth;
            }
        }

        // What sounds at a turn's impact: a landed counter, else each landed slash or thrust, else
        // a guard when the blades met and nobody was hurt. Nothing for a miss.
        public static List<string> ImpactSounds(BattleStepType typeA, BattleStepType typeB, int damageToA, int damageToB, TurnReason reason)
        {
            var ids = new List<string>();
            bool counterLanded = (typeA == BattleStepType.Counter && damageToB > 0) || (typeB == BattleStepType.Counter && damageToA > 0);
            if (counterLanded)
            {
                ids.Add(SoundIds.BattleCounter);
                return ids;
            }
            void Hit(BattleStepType attacker)
            {
                string id = attacker == BattleStepType.Thrust ? SoundIds.BattleHitThrust : SoundIds.BattleHitSlash;
                if (!ids.Contains(id))
                    ids.Add(id);
            }
            if (damageToB > 0)
                Hit(typeA);
            if (damageToA > 0)
                Hit(typeB);
            if (ids.Count == 0 && reason == TurnReason.CrossContact)
                ids.Add(SoundIds.BattleGuard);
            return ids;
        }

        public static List<string> ImpactSounds(TurnEvent e) => ImpactSounds(e.TypeA, e.TypeB, e.DamageToA, e.DamageToB, e.Reason);

        public static string OutcomeSound(BattleOutcome outcome) => outcome == BattleOutcome.WinA ? SoundIds.BattleWin : SoundIds.BattleLose;

        // Slider 0..1 -> mixer decibels (0 -> -80, silent).
        public static float ToDecibels(float volume) => volume <= 0.0001f ? -80f : Mathf.Log10(volume) * 20f;
    }
}
