using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using SecretMission.Gameplay.Level;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// <see cref="StageLayout"/>: đọc đúng định dạng, và layout Stage 01 giữ các quy tắc thiết kế
    /// (1 spawn, có cổng ra, lính có chỗ tuần tra, không ai kẹt trong tường).
    /// Fail ở nhóm Stage01 → sửa Tools/LevelGen/stage01_castle.py rồi chạy lại.
    /// </summary>
    public sealed class StageLayoutTests
    {
        private const string Stage01Path = "Assets/_Project/Data/Levels/Stage01_CastleGate_Layout.txt";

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

        // ───────────────────────────── Stage 01 ─────────────────────────────

        [Test]
        public void Stage01_HasOneSpawnAnExitAndThreeActs()
        {
            StageLayout layout = LoadStage01();
            var symbols = layout.NonEmptyCells().Select(c => c.Symbol).ToList();

            Assert.AreEqual(1, symbols.Count(s => s == StageLayout.PlayerSpawn));
            Assert.GreaterOrEqual(symbols.Count(s => s == StageLayout.Exit), 1);
            Assert.AreEqual(3, layout.Acts.Count);
            Assert.Greater(symbols.Count(s => s == StageLayout.Hokora), layout.Acts.Count, "Mỗi hồi ít nhất 1 checkpoint.");
        }

        [Test]
        public void Stage01_EveryEntityStandsOnGroundWithHeadroom()
        {
            StageLayout layout = LoadStage01();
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

        [Test]
        public void Stage01_EveryAshigaruHasRoomToPatrol()
        {
            StageLayout layout = LoadStage01();
            foreach ((Vector2Int cell, char _) in layout.NonEmptyCells().Where(c => c.Symbol == StageLayout.Ashigaru))
            {
                for (int dx = -MinPatrolHalfWidth; dx <= MinPatrolHalfWidth; dx++)
                {
                    Assert.IsTrue(StageLayout.IsStandable(layout.GetCell(cell.x + dx, cell.y - 1)),
                        $"Ashigaru tại {cell}: thiếu nền ở x = {cell.x + dx}.");
                }
            }
        }

        private static StageLayout LoadStage01()
        {
            string path = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, Stage01Path);
            return StageLayout.Parse(File.ReadAllText(path));
        }
    }
}
