using System.Collections.Generic;
using System.Threading.Tasks;
using Game.Client.Online;

namespace Game.Tests.Online
{
    // In-memory Cloud Save for one player; counts the calls.
    internal sealed class FakeCloudSaveBackend : ICloudSaveBackend
    {
        public readonly Dictionary<string, string> Data = new Dictionary<string, string>();
        public int Loads;
        public int Saves;
        public readonly List<List<string>> SavedKeys = new List<List<string>>();

        public Task<Dictionary<string, string>> LoadAsync(ICollection<string> keys)
        {
            Loads++;
            var result = new Dictionary<string, string>();
            foreach (string key in keys)
            {
                if (Data.TryGetValue(key, out string value))
                    result[key] = value;
            }
            return Task.FromResult(result);
        }

        public Task SaveAsync(IDictionary<string, string> values)
        {
            Saves++;
            SavedKeys.Add(new List<string>(values.Keys));
            foreach (KeyValuePair<string, string> pair in values)
                Data[pair.Key] = pair.Value;
            return Task.CompletedTask;
        }
    }
}
