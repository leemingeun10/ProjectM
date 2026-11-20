using Game.Client.Battle;
using Game.Client.Character;
using Game.Sim.Battle;
using Game.Sim.Cultivation;
using NUnit.Framework;

namespace Game.Tests
{
    // The numbers the character screen shows: battle stats, combat power, maximum HP, damage %.
    public class CharacterInfoNumbersTests
    {
        // CultivationStats(external, internal, date)
        private static CharacterInfoNumbers Of(int external, int @internal)
            => CharacterInfoNumbers.From(new CultivationStats(external, @internal, 0));

        [Test]
        public void Untrained_IsOneHundredEach_PowerOne()
        {
            CharacterInfoNumbers n = CharacterInfoNumbers.From(default);
            Assert.AreEqual(100, n.InternalPower);
            Assert.AreEqual(100, n.ExternalPower);
            Assert.AreEqual(0, n.TrainedInternal);
            Assert.AreEqual(0, n.TrainedExternal);
            Assert.AreEqual(1000, n.PowerPermille);
            Assert.AreEqual(100, n.MaxHp);
            Assert.AreEqual(100, n.DamagePercent);
        }

        // external, internal -> battle 외공, battle 내공, power permille
        [TestCase(40, 70, 140, 170, 2380)]
        [TestCase(110, 110, 210, 210, 4410)]
        [TestCase(10, 0, 110, 100, 1100)]
        [TestCase(0, 10, 100, 110, 1100)]
        [TestCase(100, 0, 200, 100, 2000)]
        public void BattleStats_AreOneHundredPlusTraining(int external, int @internal, int battleExternal, int battleInternal, int powerPermille)
        {
            CharacterInfoNumbers n = Of(external, @internal);
            Assert.AreEqual(battleExternal, n.ExternalPower);
            Assert.AreEqual(battleInternal, n.InternalPower);
            Assert.AreEqual(external, n.TrainedExternal);
            Assert.AreEqual(@internal, n.TrainedInternal);
            Assert.AreEqual(powerPermille, n.PowerPermille);
        }

        // 내공 decides the maximum HP, 외공 the damage: 210 -> HP 210, damage 210%.
        [Test]
        public void InternalPowerIsMaxHp_ExternalPowerIsDamagePercent()
        {
            CharacterInfoNumbers n = Of(110, 110);
            Assert.AreEqual(210, n.MaxHp);
            Assert.AreEqual(210, n.DamagePercent);

            CharacterInfoNumbers uneven = Of(40, 70);
            Assert.AreEqual(170, uneven.MaxHp);
            Assert.AreEqual(140, uneven.DamagePercent);
        }

        [Test]
        public void NumbersMatchTheBattleRules()
        {
            for (int external = 0; external <= 300; external += 10)
            {
                for (int @internal = 0; @internal <= 300; @internal += 30)
                {
                    CharacterInfoNumbers n = Of(external, @internal);
                    CombatStats combat = CombatPowerRules.FromCultivation(new CultivationStats(external, @internal, 0));
                    Assert.AreEqual(CombatPowerRules.PowerPermille(combat), n.PowerPermille);
                    Assert.AreEqual(CombatPowerRules.MaxHp(combat), n.MaxHp);
                    // What a 100-damage hit deals in battle, i.e. the percentage of the base damage.
                    Assert.AreEqual(CombatPowerRules.Damage(100, 100, combat.ExternalPower), n.DamagePercent);
                    // With the damage multiplier at x1 that is the 외공 itself.
                    Assert.AreEqual(combat.ExternalPower * CombatPowerRules.DamageScalePermille / 1000, n.DamagePercent);
                }
            }
        }

        // One day's training moves exactly one of the two, and the power with it.
        [Test]
        public void ADaysTraining_RaisesOneStatAndThePower()
        {
            var before = new CultivationStats(40, 70, 20261119);
            CharacterInfoNumbers b = CharacterInfoNumbers.From(before);

            CharacterInfoNumbers afterInternal = CharacterInfoNumbers.From(CultivationRules.AddInternalPower(before, 20261120));
            Assert.AreEqual(b.InternalPower + CultivationRules.DailyGain, afterInternal.InternalPower);
            Assert.AreEqual(b.MaxHp + CultivationRules.DailyGain, afterInternal.MaxHp);
            Assert.AreEqual(b.DamagePercent, afterInternal.DamagePercent);
            Assert.Greater(afterInternal.PowerPermille, b.PowerPermille);

            CharacterInfoNumbers afterExternal = CharacterInfoNumbers.From(CultivationRules.AddExternalPower(before, 20261120));
            Assert.AreEqual(b.ExternalPower + CultivationRules.DailyGain, afterExternal.ExternalPower);
            Assert.AreEqual(b.DamagePercent + CultivationRules.DailyGain, afterExternal.DamagePercent);
            Assert.AreEqual(b.MaxHp, afterExternal.MaxHp);
            Assert.Greater(afterExternal.PowerPermille, b.PowerPermille);
        }

        [Test]
        public void PowerText_IsWhatTheScreenShows()
        {
            Assert.AreEqual("1.0", CombatPowerText.Format(CharacterInfoNumbers.From(default).PowerPermille));
            Assert.AreEqual("2.38", CombatPowerText.Format(Of(40, 70).PowerPermille));
            Assert.AreEqual("4.41", CombatPowerText.Format(Of(110, 110).PowerPermille));
        }
    }
}
