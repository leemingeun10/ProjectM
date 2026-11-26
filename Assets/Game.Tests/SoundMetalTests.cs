using System.IO;
using Game.Client.Audio;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Game.Tests
{
    // No metal sounds in the game's bank (SoundMetalAudit): the first round's metallic clips stay
    // on disk as originals but sit in no slot, and the cut sounds of metal things stay empty.
    public class SoundMetalTests
    {
        private static SoundBank Bank()
        {
            var bank = Resources.Load<SoundBank>(SoundBank.ResourceName);
            Assert.IsNotNull(bank, "Assets/Audio/Resources/SoundBank.asset");
            return bank;
        }

        [Test]
        public void Bank_UsesNoClipMarkedMetal()
        {
            foreach (SoundBank.Entry e in Bank().Entries)
            {
                if (e.clip == null)
                    continue;
                string path = AssetDatabase.GetAssetPath(e.clip);
                CollectionAssert.DoesNotContain(SoundMetalAudit.MetalClips, path, $"{e.id} still plays a metallic clip");
            }
        }

        [Test]
        public void MetalSubjects_StayEmpty()
        {
            SoundBank bank = Bank();
            foreach (string id in SoundMetalAudit.MetalSubjectIds)
            {
                Assert.IsTrue(bank.TryGet(id, out SoundBank.Entry e), id);
                Assert.IsNull(e.clip, $"{id} names a metal thing and stays empty");
            }
        }

        [Test]
        public void MetalOriginals_AreKeptOnDisk()
        {
            foreach (string path in SoundMetalAudit.MetalClips)
                Assert.IsTrue(File.Exists(path), path);
        }
    }
}
