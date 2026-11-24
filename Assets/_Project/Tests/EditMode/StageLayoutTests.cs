using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecretMission.Gameplay.Level;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// <see cref="StageLayout"/>: đọc đúng định dạng, và layout Stage 01 / 02 giữ các quy tắc thiết kế
    /// (1 spawn, có cổng ra, lính có chỗ tuần tra, không ai kẹt trong tường, bẫy / đèn có chỗ bám).
    /// Fail ở nhóm Stage → sửa Tools/LevelGen/stage0X_*.py rồi chạy lại.
    /// </summary>
    public sealed class StageLayoutTests
    {
        private const string Stage01Path = "Assets/_Project/Data/Levels/Stage01_CastleGate_Layout.txt";
        private const string Stage02Path = "Assets/_Project/Data/Levels/Stage02_BambooForest_Layout.txt";

        /// <summary>Nửa quãng tuần tra tối thiểu (ô) — EnemyDataSO.PatrolDistance mặc định là 4.</summary>
        private const int MinPatrolHalfWidth = 3;

        /// <summary>Khoảng trống trên đầu (ô) — Player cao 1.875, Ashigaru cao 2.</summary>
        private const int Headroom = 2;

        private const string Sample =
            "# test\n" +
            "@name Test\n" +
            "@origin 10 -2\n" +
            "@act 1 First 10\n" +
            "@act 2 Second 13\n" +
            "@backwall 11 0 12 1\n" +
            "@grid\n" +
            "P..A\n" +
            "EE=I\n";

        [Test]
        public void Parse_ReadsHeaderAndMapsBottomLeftToOrigin()
        {
            StageLayout layout = StageLayout.Parse(Sample);

            Assert.AreEqual("Test", layout.Name);
            Assert.AreEqual(new Vector2Int(10, -2), layout.Origin);
            Assert.AreEqual(4, layout.Width);
            Assert.AreEqual(2, layout.Height);
            Assert.AreEqual(StageLayout.Earth, layout.GetCell(10, -2));
            Assert.AreEqual(StageLayout.Plank, layout.GetCell(12, -2));
            Assert.AreEqual(StageLayout.PlayerSpawn, layout.GetCell(10, -1));
            Assert.AreEqual(StageLayout.Ashigaru, layout.GetCell(13, -1));
            Assert.AreEqual(StageLayout.Empty, layout.GetCell(9, -2), "Ngoài lưới là ô rỗng.");
        }

        [Test]
        public void Parse_BackwallIsInclusiveRect()
        {
            RectInt wall = StageLayout.Parse(Sample).Backwalls.Single();

            Assert.AreEqual(new RectInt(11, 0, 2, 2), wall);
        }

        [Test]
        public void ActAt_ReturnsLastActStartingAtOrBeforeColumn()
        {
            StageLayout layout = StageLayout.Parse(Sample);

            Assert.AreEqual("First", layout.ActAt(12).Name);
            Assert.AreEqual("Second", layout.ActAt(13).Name);
        }

        [Test]
        public void NonEmptyCells_SkipsEmptyAndUsesWorldCoordinates()
        {
            var cells = StageLayout.Parse(Sample).NonEmptyCells().ToList();

            Assert.AreEqual(6, cells.Count);
            CollectionAssert.Contains(cells, (new Vector2Int(13, -1), StageLayout.Ashigaru));
        }

        [Test]
        public void Parse_RaggedRow_Throws()
        {
            Assert.Throws<FormatException>(() => StageLayout.Parse("@grid\nEE\nE\n"));
        }

        [Test]
        public void Parse_UnknownSymbol_Throws()
        {
            Assert.Throws<FormatException>(() => StageLayout.Parse("@grid\nEX\n"));
        }

        [Test]
        public void Parse_ExitStyle_DefaultsToPassageAndReadsTorii()
        {
            Assert.AreEqual(StageLayout.ExitStylePassage, StageLayout.Parse(Sample).ExitStyle);
            Assert.AreEqual(StageLayout.ExitStyleTorii, StageLayout.Parse("@exit torii\n@grid\nT\nE\n").ExitStyle);
            Assert.Throws<FormatException>(() => StageLayout.Parse("@exit gate\n@grid\nE\n"));
        }

        [Test]
        public void Parse_AcceptsTrapItemAndLightSymbols()
        {
            StageLayout layout = StageLayout.Parse("@grid\nc..L..\n^os$tS\nEEDDEE\n");

            Assert.AreEqual(StageLayout.Trapdoor, layout.GetCell(2, 0));
            Assert.IsTrue(StageLayout.IsItem(layout.GetCell(1, 1)));
            Assert.IsTrue(StageLayout.IsTrap(layout.GetCell(0, 1)));
            Assert.IsTrue(StageLayout.IsLight(layout.GetCell(4, 1)));
            Assert.IsTrue(StageLayout.IsEnemy(layout.GetCell(5, 1)));
            Assert.IsTrue(StageLayout.IsHanging(layout.GetCell(0, 2)));
            Assert.IsTrue(StageLayout.IsHanging(layout.GetCell(3, 2)));
        }

        // ───────────────────────────── Stage 01 / 02 ─────────────────────────────

        [Test]
        public void Stage01_HasOneSpawnAnExitAndThreeActs()
        {
            StageLayout layout = Load(Stage01Path);
            var symbols = layout.NonEmptyCells().Select(c => c.Symbol).ToList();

            Assert.AreEqual(1, symbols.Count(s => s == StageLayout.PlayerSpawn));
            Assert.GreaterOrEqual(symbols.Count(s => s == StageLayout.Exit), 1);
            Assert.AreEqual(3, layout.Acts.Count);
            Assert.Greater(symbols.Count(s => s == StageLayout.Hokora), layout.Acts.Count, "Mỗi hồi ít nhất 1 checkpoint.");
        }

        [Test]
        public void Stage02_IsPurgeArenaWithToriiExit()
        {
            StageLayout layout = Load(Stage02Path);
            var symbols = layout.NonEmptyCells().Select(c => c.Symbol).ToList();

            Assert.AreEqual(1, symbols.Count(s => s == StageLayout.PlayerSpawn));
            Assert.AreEqual(1, symbols.Count(s => s == StageLayout.Exit));
            Assert.AreEqual(StageLayout.ExitStyleTorii, layout.ExitStyle);
            Assert.GreaterOrEqual(symbols.Count(StageLayout.IsEnemy), 8, "Màn Purge cần đủ địch để thanh trừng.");
            Assert.GreaterOrEqual(symbols.Count(s => s == StageLayout.Samurai), 1, "Stage 02 giới thiệu Samurai.");
        }

        [TestCase(Stage01Path)]
        [TestCase(Stage02Path)]
        public void Stage_EveryEntityStandsOnGroundWithHeadroom(string path)
        {
            StageLayout layout = Load(path);
            foreach ((Vector2Int cell, char symbol) in layout.NonEmptyCells().Where(c => StageLayout.IsEntity(c.Symbol)))
            {
                Assert.IsTrue(StageLayout.IsStandable(layout.GetCell(cell.x, cell.y - 1)),
                    $"{symbol} tại {cell} không có nền dưới chân.");
                for (int dy = 0; dy < Headroom; dy++)
                {
                    Assert.IsFalse(StageLayout.IsSolid(layout.GetCell(cell.x, cell.y + dy)),
                        $"{symbol} tại {cell} bị kẹt trong địa hình.");
                }
            }
        }

        [TestCase(Stage01Path)]
        [TestCase(Stage02Path)]
        public void Stage_EveryEnemyHasRoomToPatrol(string path)
        {
            StageLayout layout = Load(path);
            foreach ((Vector2Int cell, char symbol) in layout.NonEmptyCells().Where(c => StageLayout.IsEnemy(c.Symbol)))
            {
                for (int dx = -MinPatrolHalfWidth; dx <= MinPatrolHalfWidth; dx++)
                {
                    Assert.IsTrue(StageLayout.IsStandable(layout.GetCell(cell.x + dx, cell.y - 1)),
                        $"{symbol} tại {cell}: thiếu nền ở x = {cell.x + dx}.");
                }
            }
        }

        [TestCase(Stage01Path)]
        [TestCase(Stage02Path)]
        public void Stage_PropsSitOnGroundOrHangFromCeiling(string path)
        {
            StageLayout layout = Load(path);
            foreach ((Vector2Int cell, char symbol) in layout.NonEmptyCells()
                         .Where(c => StageLayout.IsItem(c.Symbol) || StageLayout.IsLight(c.Symbol) ||
                                     c.Symbol == StageLayout.Makibishi || c.Symbol == StageLayout.SwingingLog))
            {
                int supportY = StageLayout.IsHanging(symbol) ? cell.y + 1 : cell.y - 1;
                Assert.IsTrue(StageLayout.IsStandable(layout.GetCell(cell.x, supportY)),
                    $"{symbol} tại {cell}: không có {(StageLayout.IsHanging(symbol) ? "trần để treo" : "nền")}.");
            }
        }

        [TestCase(Stage01Path)]
        [TestCase(Stage02Path)]
        public void Stage_TrapdoorsComeInPairsOverPits(string path)
        {
            StageLayout layout = Load(path);
            foreach ((Vector2Int cell, char _) in layout.NonEmptyCells().Where(c => c.Symbol == StageLayout.Trapdoor))
            {
                Assert.AreEqual(StageLayout.Empty, layout.GetCell(cell.x, cell.y - 1), $"Cửa sập tại {cell} không nằm trên hố.");
                if (layout.GetCell(cell.x - 1, cell.y) == StageLayout.Trapdoor)
                {
                    continue;
                }
                int run = 0;
                while (layout.GetCell(cell.x + run, cell.y) == StageLayout.Trapdoor)
                {
                    run++;
                }
                Assert.AreEqual(0, run % StageLayout.TrapdoorWidth, $"Dải cửa sập tại {cell} dài {run} ô.");
            }
        }

        private static StageLayout Load(string assetPath)
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, assetPath);
            return StageLayout.Parse(File.ReadAllText(path));
        }
    }
}
