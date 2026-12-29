using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using Tactics.Runtime.Infrastructure.Audio;
using UnityEditor;
using UnityEngine;

namespace Tactics.Tests.EditMode.Audio
{
    public class AudioClipImportValidationTests
    {
        private const string AudioRoot = "Assets/Runtime/Content/Audio/";
        private AudioPlayerPrefsSnapshot prefs;

        [SetUp]
        public void SetUp()
        {
            this.prefs = AudioPlayerPrefsSnapshot.Capture();
        }

        [TearDown]
        public void TearDown()
        {
            this.prefs.Restore();
        }

        [Test]
        public void GivenTheImportedLibrary_WhenCounted_ThenFortyNineWavsSitInTheD3LayoutAndStoneFordIsAbsent()
        {
            // Given
            string[] wavs = Directory.GetFiles(AudioRoot, "*.wav", SearchOption.AllDirectories);

            // When
            HashSet<string> relative = new HashSet<string>();
            for (int i = 0; i < wavs.Length; i++)
            {
                relative.Add(wavs[i].Replace('\\', '/').Substring(AudioRoot.Length));
            }

            // Then
            Assert.AreEqual(49, wavs.Length);
            CollectionAssert.AreEquivalent(ExpectedRelativePaths(), relative);
            Assert.IsTrue(File.Exists(AudioRoot + "Combat/sfx_combat_miss_01.wav"));
            Assert.IsTrue(File.Exists(AudioRoot + "Combat/sfx_combat_miss_02.wav"));
            Assert.IsFalse(File.Exists(AudioRoot + "Combat/mus_combat_stone_ford_01.wav"));
            Assert.IsFalse(File.Exists(AudioRoot + "Combat/amb_combat_stone_ford_01.wav"));
            Assert.IsTrue(File.Exists(AudioRoot + "LICENSES.md"));
            Assert.IsTrue(File.Exists(AudioRoot + "MAPPING.md"));
        }

        [Test]
        public void GivenTheImportedWavs_WhenHashed_ThenEachFileMatchesTheSourceManifest()
        {
            // Given
            Dictionary<string, string> expected = ExpectedHashes();

            // When
            // Then
            Assert.AreEqual(49, expected.Count);
            foreach (KeyValuePair<string, string> pair in expected)
            {
                string path = AudioRoot + pair.Key;
                Assert.IsTrue(File.Exists(path), path);
                Assert.AreEqual(pair.Value, Sha256(path), path);
            }
        }

        [Test]
        public void GivenTheCommittedCatalog_WhenCuesAreInspected_ThenSourcedCuesReferenceTheirClipsAndMissStaysEmpty()
        {
            // Given
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(AudioRoot + "AudioCatalog.asset");
            Assert.IsNotNull(catalog);
            Dictionary<string, string[]> expected = ExpectedCueClips();

            // When
            // Then
            Assert.AreEqual(expected.Count, catalog.Cues.Length);
            for (int i = 0; i < catalog.Cues.Length; i++)
            {
                AudioCueDefinition cue = catalog.Cues[i];
                Assert.IsNotNull(cue);
                Assert.IsTrue(expected.ContainsKey(cue.CueId), cue.CueId);
                string[] clipPaths = expected[cue.CueId];
                if (clipPaths.Length == 0)
                {
                    Assert.AreEqual(0, cue.Clips.Length, cue.CueId);
                    continue;
                }

                Assert.AreEqual(clipPaths.Length, cue.Clips.Length, cue.CueId);
                for (int clipIndex = 0; clipIndex < clipPaths.Length; clipIndex++)
                {
                    AudioClip clip = cue.Clips[clipIndex];
                    Assert.IsNotNull(clip, cue.CueId + " clip " + clipIndex);
                    Assert.AreEqual(AudioRoot + clipPaths[clipIndex], AssetDatabase.GetAssetPath(clip).Replace('\\', '/'));
                }
            }

            AudioCueDefinition miss = catalog.Find("sfx_combat_miss");
            Assert.IsNotNull(miss);
            Assert.IsTrue(miss.IntentionallySilent);
            Assert.AreEqual(0, miss.Clips.Length);
            Assert.IsTrue(File.Exists(AudioRoot + "Combat/sfx_combat_miss_01.wav"));
            Assert.IsTrue(File.Exists(AudioRoot + "Combat/sfx_combat_miss_02.wav"));
            Assert.IsTrue(File.Exists(AudioRoot + "Combat/ui_combat_pause_02.wav"));
            Assert.IsTrue(File.Exists(AudioRoot + "Combat/sfx_combat_mana_number_02.wav"));
            Assert.IsTrue(File.Exists(AudioRoot + "Combat/ui_combat_confirm_02.wav"));
        }

        [Test]
        public void GivenMeaningDistinctCues_WhenTheCommittedCatalogIsRead_ThenEachHasOneClipOrRandomPickOff()
        {
            // Given
            AudioCatalog catalog = AssetDatabase.LoadAssetAtPath<AudioCatalog>(AudioRoot + "AudioCatalog.asset");
            Assert.IsNotNull(catalog);
            string[] meaningDistinctCueIds =
            {
                "ui_combat_pause",
                "sfx_combat_mana_number",
                "ui_combat_confirm"
            };

            // When
            // Then
            for (int i = 0; i < meaningDistinctCueIds.Length; i++)
            {
                AudioCueDefinition cue = catalog.Find(meaningDistinctCueIds[i]);
                Assert.IsNotNull(cue, meaningDistinctCueIds[i]);
                Assert.IsNotNull(cue.Clips, meaningDistinctCueIds[i]);
                Assert.IsTrue(
                    cue.Clips.Length == 1 || !cue.RandomClipPick,
                    meaningDistinctCueIds[i] + " has meaning-distinct clips and must keep one clip or turn random pick off.");
            }
        }

        [Test]
        public void GivenImportedClips_WhenImporterSettingsAreRead_ThenMusicAndAmbienceStreamAndSfxAndUiStayInMemory()
        {
            // Given
            string[] wavs = Directory.GetFiles(AudioRoot, "*.wav", SearchOption.AllDirectories);

            // When
            // Then
            Assert.AreEqual(49, wavs.Length);
            for (int i = 0; i < wavs.Length; i++)
            {
                string path = wavs[i].Replace('\\', '/');
                AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
                Assert.IsNotNull(importer, path);
                AudioImporterSampleSettings settings = importer.defaultSampleSettings;
                string fileName = Path.GetFileNameWithoutExtension(path);
                if (fileName.StartsWith("mus_") || fileName.StartsWith("amb_"))
                {
                    Assert.AreEqual(AudioClipLoadType.Streaming, settings.loadType, path);
                }
                else
                {
                    Assert.IsTrue(
                        settings.loadType == AudioClipLoadType.DecompressOnLoad
                        || settings.loadType == AudioClipLoadType.CompressedInMemory,
                        path + " load type " + settings.loadType);
                }

                SerializedObject serializedImporter = new SerializedObject(importer);
                SerializedProperty normalize = serializedImporter.FindProperty("m_Normalize");
                Assert.IsNotNull(normalize, path);
                Assert.IsFalse(normalize.boolValue, path);
            }
        }

        private static string Sha256(string path)
        {
            using (SHA256 sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
            {
                byte[] hash = sha.ComputeHash(stream);
                System.Text.StringBuilder builder = new System.Text.StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                {
                    builder.Append(hash[i].ToString("x2"));
                }

                return builder.ToString();
            }
        }

        private static string[] ExpectedRelativePaths()
        {
            return new[]
            {
                "Adventure/amb_adventure_doors_01.wav",
                "Adventure/mus_adventure_loop_01.wav",
                "Adventure/ui_adventure_close_01.wav",
                "Adventure/ui_adventure_continue_01.wav",
                "Campsite/amb_campsite_loop_01.wav",
                "Campsite/mus_campsite_loop_01.wav",
                "Combat/amb_combat_loop_01.wav",
                "Combat/mus_combat_loop_01.wav",
                "Combat/sfx_combat_defeat_01.wav",
                "Combat/sfx_combat_footstep_01.wav",
                "Combat/sfx_combat_footstep_02.wav",
                "Combat/sfx_combat_footstep_03.wav",
                "Combat/sfx_combat_heal_number_01.wav",
                "Combat/sfx_combat_health_potion_01.wav",
                "Combat/sfx_combat_hit_01.wav",
                "Combat/sfx_combat_hit_02.wav",
                "Combat/sfx_combat_hit_03.wav",
                "Combat/sfx_combat_hit_heavy_01.wav",
                "Combat/sfx_combat_hit_heavy_02.wav",
                "Combat/sfx_combat_killed_01.wav",
                "Combat/sfx_combat_killed_02.wav",
                "Combat/sfx_combat_mana_number_01.wav",
                "Combat/sfx_combat_mana_number_02.wav",
                "Combat/sfx_combat_mana_potion_01.wav",
                "Combat/sfx_combat_miss_01.wav",
                "Combat/sfx_combat_miss_02.wav",
                "Combat/sfx_combat_rejected_01.wav",
                "Combat/sfx_combat_start_01.wav",
                "Combat/sfx_combat_telegraph_01.wav",
                "Combat/sfx_combat_teleport_arrive_01.wav",
                "Combat/sfx_combat_turn_enemy_01.wav",
                "Combat/sfx_combat_turn_party_01.wav",
                "Combat/sfx_combat_victory_01.wav",
                "Combat/ui_combat_confirm_01.wav",
                "Combat/ui_combat_confirm_02.wav",
                "Combat/ui_combat_pause_01.wav",
                "Combat/ui_combat_pause_02.wav",
                "Combat/ui_combat_select_01.wav",
                "Common/ui_common_cancel_01.wav",
                "Doors/ui_doors_confirm_01.wav",
                "Items/ui_item_move_01.wav",
                "Items/ui_item_move_02.wav",
                "Prepare/ui_prepare_embark_confirm_01.wav",
                "Reward/sfx_reward_show_01.wav",
                "Stash/ui_stash_take_01.wav",
                "Stash/ui_stash_take_02.wav",
                "Town/amb_town_loop_01.wav",
                "Town/mus_town_loop_01.wav",
                "Town/ui_town_recruit_confirm_01.wav"
            };
        }

        private static Dictionary<string, string[]> ExpectedCueClips()
        {
            Dictionary<string, string[]> map = new Dictionary<string, string[]>();
            map.Add("sfx_combat_start", new[] { "Combat/sfx_combat_start_01.wav" });
            map.Add("sfx_combat_turn_party", new[] { "Combat/sfx_combat_turn_party_01.wav" });
            map.Add("sfx_combat_turn_enemy", new[] { "Combat/sfx_combat_turn_enemy_01.wav" });
            map.Add("sfx_combat_telegraph", new[] { "Combat/sfx_combat_telegraph_01.wav" });
            map.Add("ui_combat_select", new[] { "Combat/ui_combat_select_01.wav" });
            map.Add("ui_combat_confirm", new[] { "Combat/ui_combat_confirm_01.wav" });
            map.Add("sfx_combat_rejected", new[] { "Combat/sfx_combat_rejected_01.wav" });
            map.Add("sfx_combat_footstep", new[] { "Combat/sfx_combat_footstep_01.wav", "Combat/sfx_combat_footstep_02.wav", "Combat/sfx_combat_footstep_03.wav" });
            map.Add("sfx_combat_teleport_arrive", new[] { "Combat/sfx_combat_teleport_arrive_01.wav" });
            map.Add("sfx_combat_hit", new[] { "Combat/sfx_combat_hit_01.wav", "Combat/sfx_combat_hit_02.wav", "Combat/sfx_combat_hit_03.wav" });
            map.Add("sfx_combat_hit_heavy", new[] { "Combat/sfx_combat_hit_heavy_01.wav", "Combat/sfx_combat_hit_heavy_02.wav" });
            map.Add("sfx_combat_miss", new string[0]);
            map.Add("sfx_combat_killed", new[] { "Combat/sfx_combat_killed_01.wav", "Combat/sfx_combat_killed_02.wav" });
            map.Add("sfx_combat_health_potion", new[] { "Combat/sfx_combat_health_potion_01.wav" });
            map.Add("sfx_combat_mana_potion", new[] { "Combat/sfx_combat_mana_potion_01.wav" });
            map.Add("sfx_combat_heal_number", new[] { "Combat/sfx_combat_heal_number_01.wav" });
            map.Add("sfx_combat_mana_number", new[] { "Combat/sfx_combat_mana_number_01.wav" });
            map.Add("sfx_combat_victory", new[] { "Combat/sfx_combat_victory_01.wav" });
            map.Add("sfx_combat_defeat", new[] { "Combat/sfx_combat_defeat_01.wav" });
            map.Add("ui_combat_pause", new[] { "Combat/ui_combat_pause_01.wav" });
            map.Add("sfx_reward_show", new[] { "Reward/sfx_reward_show_01.wav" });
            map.Add("ui_adventure_close", new[] { "Adventure/ui_adventure_close_01.wav" });
            map.Add("ui_adventure_continue", new[] { "Adventure/ui_adventure_continue_01.wav" });
            map.Add("ui_doors_confirm", new[] { "Doors/ui_doors_confirm_01.wav" });
            map.Add("ui_stash_take", new[] { "Stash/ui_stash_take_01.wav", "Stash/ui_stash_take_02.wav" });
            map.Add("ui_item_move", new[] { "Items/ui_item_move_01.wav", "Items/ui_item_move_02.wav" });
            map.Add("ui_town_recruit_confirm", new[] { "Town/ui_town_recruit_confirm_01.wav" });
            map.Add("ui_prepare_embark_confirm", new[] { "Prepare/ui_prepare_embark_confirm_01.wav" });
            map.Add("ui_common_cancel", new[] { "Common/ui_common_cancel_01.wav" });
            map.Add("mus_town_loop", new[] { "Town/mus_town_loop_01.wav" });
            map.Add("amb_town_loop", new[] { "Town/amb_town_loop_01.wav" });
            map.Add("mus_adventure_loop", new[] { "Adventure/mus_adventure_loop_01.wav" });
            map.Add("amb_adventure_doors", new[] { "Adventure/amb_adventure_doors_01.wav" });
            map.Add("mus_combat_loop", new[] { "Combat/mus_combat_loop_01.wav" });
            map.Add("amb_combat_loop", new[] { "Combat/amb_combat_loop_01.wav" });
            map.Add("mus_campsite_loop", new[] { "Campsite/mus_campsite_loop_01.wav" });
            map.Add("amb_campsite_loop", new[] { "Campsite/amb_campsite_loop_01.wav" });
            return map;
        }

        private static Dictionary<string, string> ExpectedHashes()
        {
            Dictionary<string, string> hashes = new Dictionary<string, string>();
            hashes.Add("Adventure/amb_adventure_doors_01.wav", "15629162e8bbbeb2a8c91334cf653048a7382a56cee9214b8112a2ce7927610c");
            hashes.Add("Campsite/amb_campsite_loop_01.wav", "1eea4f50b4b32d68704ff7c307134da515c22aa3bc8876da45877fb061b11f29");
            hashes.Add("Combat/amb_combat_loop_01.wav", "4ef1d5b8d6ca01deb12bca5a9f3b24af33317d10344f985f6aafd1df66928980");
            hashes.Add("Town/amb_town_loop_01.wav", "5feabfcd3246f2ecdbaec09ff09e613f1fd9916f650b8db704a44d10cf281cef");
            hashes.Add("Adventure/mus_adventure_loop_01.wav", "84d89deed72689f78758e929da00891732336c659472fe35ca7c1d8237e1f711");
            hashes.Add("Campsite/mus_campsite_loop_01.wav", "076c50a324709aa6aea2e2e6e688fba92c2c725791619d3dc488ab827e6f85ee");
            hashes.Add("Combat/mus_combat_loop_01.wav", "a36c5ef161fe587f6caa24028c8130fb2128b2742f660cc1fb98f0010167ce7a");
            hashes.Add("Town/mus_town_loop_01.wav", "e300b9eceedda41a6614e971afc374abb823f5bb47ea7cf0c2b40e6da7a74bc4");
            hashes.Add("Combat/sfx_combat_defeat_01.wav", "c48d82bf4001e7fc676ee66abe4d86741618a931010ee227215a57bbbe3fd8aa");
            hashes.Add("Combat/sfx_combat_footstep_01.wav", "0d4e7761c7bc8759ed73755427bf0f4cab31afbee8fb3289ba90492b192ddc88");
            hashes.Add("Combat/sfx_combat_footstep_02.wav", "d3c436f81ee99a8b04561ecc6deab96c6337728ad8995964b05eee167e8eaac5");
            hashes.Add("Combat/sfx_combat_footstep_03.wav", "28605cf72076016b509b1df846e826c80aaec9115c36e12b8f85f23d6bf52a17");
            hashes.Add("Combat/sfx_combat_heal_number_01.wav", "a4086ab3cd0cc3bce2bed798cbc14b09cc6f5d27a4ff8ed9385325e9ee31d708");
            hashes.Add("Combat/sfx_combat_health_potion_01.wav", "c7cc4946dc9353a235dfa264a32ce37a06128fdd8f0a2e4b5c396f61cd7ff09e");
            hashes.Add("Combat/sfx_combat_hit_01.wav", "cd1a61b9962cdcfb811b8b7cd97802fd98e7a37f011d849f22d6b20cd083cd04");
            hashes.Add("Combat/sfx_combat_hit_02.wav", "b74cccffa357fab167c6c4601954f7b38f206d766f9b93085e183835046efda4");
            hashes.Add("Combat/sfx_combat_hit_03.wav", "bb9fa2c8a38a6f631386340b61d82d812f4fe4958be2b7e6b4c9bf3a1d0e2063");
            hashes.Add("Combat/sfx_combat_hit_heavy_01.wav", "8e0bdb3ee95f967a85e46043444a00891a961cf053daf6e981c1be4926e4380c");
            hashes.Add("Combat/sfx_combat_hit_heavy_02.wav", "b4bb49301edc8c9a89e61306cd0c7f9a76049c98efebd5162d40a9e22690426d");
            hashes.Add("Combat/sfx_combat_killed_01.wav", "c53dcdde15b0972b321fcd2b0ccda8f74d4a2b25ddc0b334e961aa602103c722");
            hashes.Add("Combat/sfx_combat_killed_02.wav", "84e6e8fc52972266826b330d9aa7181933522c82924c40c860c7cb33de6f885a");
            hashes.Add("Combat/sfx_combat_mana_number_01.wav", "19bc6133d70fc735a921578fa6417e6e8ab1cdbab6e21b8511d9f7b4aa335e6a");
            hashes.Add("Combat/sfx_combat_mana_number_02.wav", "b4b0ec11d036d87f4b88516b256ead0fff98edbf37507fc2b9db2d579d10f3ce");
            hashes.Add("Combat/sfx_combat_mana_potion_01.wav", "11df4d1e7f8f2e14c0cb5bc27e24aba12b8acff1268d7b8f0e09cda10a2b4a37");
            hashes.Add("Combat/sfx_combat_miss_01.wav", "08c8715a446c45a0fa818f4845740b2e9dd88765f6b1c4f5afb8f44b9880c308");
            hashes.Add("Combat/sfx_combat_miss_02.wav", "5919e809df53184264b078fb3cf87a587682c10775303f10fb6212611a5239de");
            hashes.Add("Combat/sfx_combat_rejected_01.wav", "9087fbfa3567d18668bbcc2f32520d9be69c1d2522679161453116b5709af88b");
            hashes.Add("Combat/sfx_combat_start_01.wav", "1284a27cc60defc52c5ce497310e00d66e9b4036e17168606cd509ada5dc85b9");
            hashes.Add("Combat/sfx_combat_telegraph_01.wav", "4aae454193a9e7da95517278436d98667b1b34a8236c68ae7000ef769d7aa977");
            hashes.Add("Combat/sfx_combat_teleport_arrive_01.wav", "f82cc510544d9f20577fdb8947d7aacec4db6ad432a796f974ae1d292c107642");
            hashes.Add("Combat/sfx_combat_turn_enemy_01.wav", "dc8be1da64d962f6b8f5314c2a3f58113a9b12ebd12a5ebac132a6ac8943eed0");
            hashes.Add("Combat/sfx_combat_turn_party_01.wav", "c56f6509fde627242b3be5098a921c978e28ad6b81eec05b580924fd691f8ced");
            hashes.Add("Combat/sfx_combat_victory_01.wav", "6557cd91db8c2eb694b7ca6685fe7090c7c4e0624ddd9f7ff8d2a2768f10ad5c");
            hashes.Add("Reward/sfx_reward_show_01.wav", "a7b62959201bae016172954e622fe6eceba00fb3aaa5af6af3332c6f309d8afb");
            hashes.Add("Combat/ui_combat_pause_01.wav", "f386fbc1f24e097dcbbc3a41909c79e88bc5253793364691f55676a2b2fdc2af");
            hashes.Add("Combat/ui_combat_pause_02.wav", "4fd354f2a326f21be9093f10657580067943fb1fbade2972a62b1e4fbe3468b5");
            hashes.Add("Combat/ui_combat_select_01.wav", "5c8cee3232ef73f9fa9f25140f0fe1f3a538a7bd0dcf6f1ef81ebf2c97825cca");
            hashes.Add("Adventure/ui_adventure_close_01.wav", "1dbf57290d6ecd355d30efd64b5af964467575354040646e3cdf6c5e4b98d7bc");
            hashes.Add("Adventure/ui_adventure_continue_01.wav", "acf71f9fed9a40bd2e54670c006215d6fa8b5438a882dca9069429f90ee099b4");
            hashes.Add("Combat/ui_combat_confirm_01.wav", "3aad9c6674c31b637147c7e11d181e69f37f499b513aaba844bff13f1265013a");
            hashes.Add("Combat/ui_combat_confirm_02.wav", "78a90bc7f7f5f108de3631ec404b93f4655d361d78a04a576e947194c87408ab");
            hashes.Add("Common/ui_common_cancel_01.wav", "77d1cdc6b872744ad5e3cd5383fe5f0afb6315d9fcb8b7bae7073c002fdd297c");
            hashes.Add("Doors/ui_doors_confirm_01.wav", "c8ac74432919cd0e746bcfc3e1a3a7ca8a1a0f2e58a3432e85dffd3b562c7ed9");
            hashes.Add("Items/ui_item_move_01.wav", "558072aa2e88fabf2c95ccc8bd38ba5defc92d2077cf8f5695e71a39c23e2571");
            hashes.Add("Items/ui_item_move_02.wav", "f4340ae5a33b09f0328c909bbcf2f12f5616049dda6d369c413aa5bcedb3d563");
            hashes.Add("Prepare/ui_prepare_embark_confirm_01.wav", "f555fcc9330623eb696013e168255b70c1cadd1f0b5dee462d3e09cb3b57742a");
            hashes.Add("Stash/ui_stash_take_01.wav", "9066c4ef61e5cb9e231ce00e8b3aefd2a47e4a3cdc7103691f1b5335e3adf11d");
            hashes.Add("Stash/ui_stash_take_02.wav", "c16a97df4598549ee2d3a58b893371a2128677f4f1e729ae4a740512beac46cb");
            hashes.Add("Town/ui_town_recruit_confirm_01.wav", "248b79584668ba539e01dc399261a43936c58ab8add88dc8ffed7bcd5f7ea70c");
            return hashes;
        }
    }
}
