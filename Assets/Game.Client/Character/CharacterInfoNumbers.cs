using Game.Sim.Battle;
using Game.Sim.Cultivation;

namespace Game.Client.Character
{
    // The numbers the character screen shows, all taken from the battle rules (CombatPowerRules)
    // so the screen cannot drift from what a battle actually uses. No Unity types.
    public readonly struct CharacterInfoNumbers
    {
        // An ordinary hit of 100 base damage; what it deals is the damage percentage.
        private const int ReferenceDamage = 100;
        private const int NoHiddenBonusPercent = 100;

        // The stats used in battle: 100 + trained.
        public readonly int InternalPower;
        public readonly int ExternalPower;
        public readonly int TrainedInternal;
        public readonly int TrainedExternal;
        // 1000 = combat power 1.
        public readonly int PowerPermille;
        public readonly int MaxHp;
        // Damage dealt relative to an untrained character, in percent (외공 210 -> 210).
        public readonly int DamagePercent;

        private CharacterInfoNumbers(CultivationStats trained, CombatStats combat)
        {
            InternalPower = combat.InternalPower;
            ExternalPower = combat.ExternalPower;
            TrainedInternal = trained.InternalPower;
            TrainedExternal = trained.ExternalPower;
            PowerPermille = CombatPowerRules.PowerPermille(combat);
            MaxHp = CombatPowerRules.MaxHp(combat);
            DamagePercent = CombatPowerRules.Damage(ReferenceDamage, NoHiddenBonusPercent, combat.ExternalPower);
        }

        public static CharacterInfoNumbers From(CultivationStats trained)
            => new CharacterInfoNumbers(trained, CombatPowerRules.FromCultivation(trained));
    }
}
