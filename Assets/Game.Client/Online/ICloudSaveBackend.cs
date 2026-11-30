using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;

namespace Game.Client.Online
{
    // The signed-in player's Cloud Save data, as string values per key. Each method is one server
    // call. Faked in tests.
    public interface ICloudSaveBackend
    {
        // Missing keys are left out of the result.
        Task<Dictionary<string, string>> LoadAsync(ICollection<string> keys);

        Task SaveAsync(IDictionary<string, string> values);
    }

    public sealed class UgsCloudSaveBackend : ICloudSaveBackend
    {
        public async Task<Dictionary<string, string>> LoadAsync(ICollection<string> keys)
        {
            Dictionary<string, Item> items = await CloudSaveService.Instance.Data.Player.LoadAsync(new HashSet<string>(keys));
            var result = new Dictionary<string, string>();
            foreach (KeyValuePair<string, Item> pair in items)
                result[pair.Key] = pair.Value.Value.GetAs<string>();
            return result;
        }

        public async Task SaveAsync(IDictionary<string, string> values)
        {
            var data = new Dictionary<string, object>();
            foreach (KeyValuePair<string, string> pair in values)
                data[pair.Key] = pair.Value;
            await CloudSaveService.Instance.Data.Player.SaveAsync(data);
        }
    }
}
