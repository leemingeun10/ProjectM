using System.Collections.Generic;
using Game.Sim.Battle;
using Game.Sim.Pvp;
using Game.Sim.Technique;

namespace Game.Client.Pvp
{
    // Boundary between the PvP screen and wherever opponents and records come from. Today that
    // is LocalFakePvpBackend; a real server-backed implementation replaces it without touching
    // the UI. Outcomes are always from the local player's side (player = A).
    public interface IPvpBackend
    {
        // A full TurnsPerBattle-step technique belonging to some other player.
        IReadOnlyList<TechniqueStep> FetchRandomOpponent();

        // Applies one finished battle to the player's record and persists it.
        void ReportResult(BattleOutcome outcome);

        PvpRecord GetRecord();

        // Who FetchRandomOpponent last returned, for the opponent card (number and strength).
        PvpOpponentInfo LastOpponent { get; }
    }

    // What the 비무 screen shows of an opponent before the battle.
    public readonly struct PvpOpponentInfo
    {
        // 1-based place in the opponent pool; 0 = none fetched yet.
        public readonly int Number;
        public readonly string Strength;

        public PvpOpponentInfo(int number, string strength)
        {
            Number = number;
            Strength = strength;
        }
    }
}
