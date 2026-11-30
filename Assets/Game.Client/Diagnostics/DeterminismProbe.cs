#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;
using Game.Sim.Ai;
using Game.Sim.Battle;
using Game.Sim.Technique;

namespace Game.Client.Diagnostics
{
    // Development builds only: the same 100 seeded battles the backend survey compared between
    // the Unity editor and .NET (Docs/Backend/Survey.md, "100판 비교"), so a phone (IL2CPP, ARM64)
    // can be checked against the editor. One line per battle: difficulties, stats, outcome, final
    // HP, every turn's verdict, the FNV-1a hash of side A's technique JSON and whether the JSON
    // round trip fights the same battle. The SHA-256 of the whole text is compared with
    // ExpectedSha256, worked out in the editor before the build.
    public static class DeterminismProbe
    {
        // SHA-256 of Run() in the Unity editor (Mono), 2026-11-30.
        public const string ExpectedSha256 = "6ed4983470d45c48145486b8e3bc234395a7654f79e3d9ca9e7ed4ed45ae2627";

        public static string Run()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < 100; i++)
            {
                ulong seedA = 0x5EED0000UL + (ulong)(2 * i);
                ulong seedB = seedA + 1;
                var dA = (AiDifficulty)(i % 3);
                var dB = (AiDifficulty)((i / 3) % 3);
                List<TechniqueStep> a = AiTechniqueGenerator.Generate(dA, seedA);
                List<TechniqueStep> b = AiTechniqueGenerator.Generate(dB, seedB);
                var statsA = new CombatStats(100 + (i * 37) % 400, 100 + (i * 53) % 400);
                var statsB = new CombatStats(100 + (i * 71) % 400, 100 + (i * 29) % 400);

                var builder = new TechniqueBuilder();
                builder.InternalPower = 1000000;
                int added = 0;
                foreach (TechniqueStep s in a)
                {
                    if (builder.TryAddStep(s.IsCounter, s.Stroke, s.RawPoints, s.HiddenTechniqueId, s.HiddenMove) == TechniqueAddResult.Success)
                        added++;
                }
                string json = TechniqueJsonSerializer.Serialize(builder);
                List<TechniqueStep> a2 = TechniqueJsonSerializer.Deserialize(json).steps;

                BattleResult r = BattleSimulator.Simulate(a, b, statsA, statsB);
                string line = Describe(r);
                bool same = a2.Count == a.Count && Describe(BattleSimulator.Simulate(a2, b, statsA, statsB)) == line;

                sb.Append(i).Append('|').Append(dA).Append('/').Append(dB)
                  .Append("|A ").Append(statsA.InternalPower).Append(',').Append(statsA.ExternalPower)
                  .Append(" B ").Append(statsB.InternalPower).Append(',').Append(statsB.ExternalPower)
                  .Append('|').Append(line)
                  .Append("|json ").Append(Fnv(json).ToString("x16")).Append(" len ").Append(json.Length)
                  .Append(" added ").Append(added).Append(" roundtrip ").Append(same ? "same" : "DIFF")
                  .Append('\n');
            }
            return sb.ToString();
        }

        public static string Sha256(string text)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(text));
                var sb = new StringBuilder(hash.Length * 2);
                foreach (byte b in hash)
                    sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        public static (string sha, int lines, int turns, bool matches) Check()
        {
            string text = Run();
            int lines = 0, turns = 0;
            foreach (string l in text.Split('\n'))
            {
                if (l.Length == 0)
                    continue;
                lines++;
                int colon = l.IndexOf(" :", System.StringComparison.Ordinal);
                if (colon >= 0)
                {
                    string events = l.Substring(colon + 2, l.IndexOf("|json", System.StringComparison.Ordinal) - colon - 2);
                    turns += events.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
                }
            }
            string sha = Sha256(text);
            return (sha, lines, turns, sha == ExpectedSha256);
        }

        private static string Describe(BattleResult r)
        {
            var sb = new StringBuilder();
            sb.Append(r.Outcome).Append(' ').Append(r.FinalHpA).Append('/').Append(r.MaxHpA)
              .Append(' ').Append(r.FinalHpB).Append('/').Append(r.MaxHpB).Append(" :");
            foreach (TurnEvent e in r.Events)
            {
                sb.Append(' ').Append(e.TurnIndex).Append(':').Append(e.TypeA).Append('-').Append(e.TypeB)
                  .Append(',').Append(e.DamageToA).Append(',').Append(e.DamageToB).Append(',').Append(e.Reason)
                  .Append(',').Append(e.HpAAfter).Append(',').Append(e.HpBAfter);
            }
            return sb.ToString();
        }

        private static ulong Fnv(string s)
        {
            ulong h = 14695981039346656037UL;
            foreach (char c in s)
            {
                h ^= c;
                h *= 1099511628211UL;
            }
            return h;
        }
    }
}
#endif
