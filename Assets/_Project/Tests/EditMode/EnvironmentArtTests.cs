using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// Kiểm tra art môi trường Edo (sinh bởi <c>Tools/ArtGen/edo_environment.py</c>): sprite đã cắt đủ,
    /// rule auto-tile phủ kín mọi tổ hợp láng giềng, nền parallax nối liền được.
    /// Fail ở test RuleTile → chạy menu SecretMission ▸ Setup ▸ Build Edo Tiles + Palette (5.2).
    /// </summary>
    public sealed class EnvironmentArtTests
    {
        private const string EnvironmentFolder = "Assets/_Project/Art/Environment";
        private const string ManifestPath = EnvironmentFolder + "/Environment_Edo.json";
        private const string RuleTileFolder = EnvironmentFolder + "/Tilesets/Tiles";
        private const string TerrainKind = "Terrain";
        private const int This = 1;
        private const int NotThis = 2;
        private const int ParallaxWidthPixels = 480;

        /// <summary>Thứ tự láng giềng trong manifest: NW, N, NE, W, E, SW, S, SE.</summary>
        private const int NeighborCount = 8;

        [Test]
        public void Tilesets_EveryManifestSpriteIsSliced()
        {
            foreach (TilesetDto set in LoadManifest().tilesets)
            {
                string path = $"{EnvironmentFolder}/Tilesets/{set.sheet}";
                string[] sliced = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Select(s => s.name).ToArray();
                foreach (TileDto tile in set.tiles)
                {
                    CollectionAssert.Contains(sliced, tile.sprite, $"{path} thiếu sprite {tile.sprite}");
                }
            }
        }

        [Test]
        public void Terrain_EveryNeighborCombinationMatchesExactlyOneRule()
        {
            foreach (TilesetDto set in LoadManifest().tilesets.Where(s => s.kind == TerrainKind))
            {
                int[][] rules = DistinctRules(set);
                Assert.AreEqual(47, rules.Length, $"{set.name}: bộ blob phải có đúng 47 rule");

                // Mỗi bit = một láng giềng có cùng tile → 256 hình dạng có thể gặp khi vẽ.
                for (int mask = 0; mask < 1 << NeighborCount; mask++)
                {
                    int matches = rules.Count(rule => Matches(rule, mask));
                    Assert.AreEqual(1, matches, $"{set.name}: tổ hợp láng giềng {Convert.ToString(mask, 2)} khớp {matches} rule");
                }
            }
        }

        [Test]
        public void OneWayPlatform_EveryLeftRightCombinationMatchesExactlyOneRule()
        {
            foreach (TilesetDto set in LoadManifest().tilesets.Where(s => s.kind != TerrainKind))
            {
                int[][] rules = DistinctRules(set);
                const int west = 1 << 3;
                const int east = 1 << 4;
                foreach (int mask in new[] { 0, west, east, west | east })
                {
                    Assert.AreEqual(1, rules.Count(rule => Matches(rule, mask)), $"{set.name}: mask {mask}");
                }
            }
        }

        [Test]
        public void RuleTiles_ExistWithOneRulePerNeighborCombination()
        {
            foreach (TilesetDto set in LoadManifest().tilesets)
            {
                string path = $"{RuleTileFolder}/RuleTile_{set.name}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                Assert.IsNotNull(tile, $"Chưa có {path}");

                SerializedProperty rules = new SerializedObject(tile).FindProperty("m_TilingRules");
                Assert.AreEqual(DistinctRules(set).Length, rules.arraySize, $"{path} lệch với manifest");
            }
        }

        [Test]
        public void Backgrounds_AreScreenWideSpritesForSeamlessTiling()
        {
            foreach (BackgroundDto layer in LoadManifest().backgrounds)
            {
                string path = $"{EnvironmentFolder}/Backgrounds/{layer.sprite}";
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.IsNotNull(sprite, $"Thiếu sprite {path}");
                Assert.AreEqual(ParallaxWidthPixels, Mathf.RoundToInt(sprite.rect.width), path);
                Assert.That(layer.horizontalFactor, Is.InRange(0f, 1f), path);
                Assert.That(layer.verticalFactor, Is.InRange(0f, 1f), path);
            }
        }

        private static bool Matches(int[] rule, int mask)
        {
            for (int i = 0; i < NeighborCount; i++)
            {
                bool same = (mask & (1 << i)) != 0;
                if (rule[i] == This && !same || rule[i] == NotThis && same)
                {
                    return false;
                }
            }
            return true;
        }

        private static int[][] DistinctRules(TilesetDto set) =>
            set.tiles
                .GroupBy(t => string.Join(",", t.neighbors))
                .Select(g => g.First().neighbors)
                .ToArray();

        private static ManifestDto LoadManifest()
        {
            var json = AssetDatabase.LoadAssetAtPath<TextAsset>(ManifestPath);
            Assert.IsNotNull(json, $"Thiếu {ManifestPath} — chạy python3 Tools/ArtGen/edo_environment.py");
            return JsonUtility.FromJson<ManifestDto>(json.text);
        }

#pragma warning disable 0649
        [Serializable]
        private sealed class ManifestDto
        {
            public TilesetDto[] tilesets;
            public BackgroundDto[] backgrounds;
        }

        [Serializable]
        private sealed class TilesetDto
        {
            public string name;
            public string sheet;
            public string kind;
            public TileDto[] tiles;
        }

        [Serializable]
        private sealed class TileDto
        {
            public string sprite;
            public int[] neighbors;
        }

        [Serializable]
        private sealed class BackgroundDto
        {
            public string sprite;
            public float horizontalFactor;
            public float verticalFactor;
        }
#pragma warning restore 0649
    }
}
