using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Client.Online;

namespace Game.Tests.Online
{
    // In-memory Cloud Save, one store per player (Player says who is signed in); counts calls.
    internal sealed class FakeCloudSaveBackend : ICloudSaveBackend
    {
        private readonly Dictionary<string, Dictionary<string, string>> byPlayer = new Dictionary<string, Dictionary<string, string>>();
        public Func<string> Player = () => "player";
        public int Loads;
        public int Saves;
        public readonly List<List<string>> SavedKeys = new List<List<string>>();

        // The signed-in player's data.
        public Dictionary<string, string> Data => For(Player() ?? "?");

        public Dictionary<string, string> For(string player)
        {
            if (!byPlayer.TryGetValue(player, out Dictionary<string, string> data))
                byPlayer[player] = data = new Dictionary<string, string>();
            return data;
        }

        public Task<Dictionary<string, string>> LoadAsync(ICollection<string> keys)
        {
            Loads++;
            var result = new Dictionary<string, string>();
            Dictionary<string, string> data = Data;
            foreach (string key in keys)
            {
                if (data.TryGetValue(key, out string value))
                    result[key] = value;
            }
            return Task.FromResult(result);
        }

        public Task SaveAsync(IDictionary<string, string> values)
        {
            Saves++;
            SavedKeys.Add(new List<string>(values.Keys));
            Dictionary<string, string> data = Data;
            foreach (KeyValuePair<string, string> pair in values)
                data[pair.Key] = pair.Value;
            return Task.CompletedTask;
        }
    }
}
