using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using SecretMission.Core.Codex;
using SecretMission.Core.Save;
using SecretMission.Gameplay.Level;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// Codex "Edo Scrolls": nội dung <c>CodexLibrary_Edo.asset</c> (ASCII cho font pixel, id duy nhất), mỗi mục có đúng
    /// một cuộn <c>@scroll</c> trong layout và đúng stage ghi ở <c>FoundIn</c>, luật chữ hiển thị, lưu qua save và
    /// New Game giữ Codex.
    /// </summary>
    public sealed class CodexTests
    {
        private const string LibraryPath = "Assets/_Project/Data/Codex/CodexLibrary_Edo.asset";
        private const int MaxBodyLength = 480;   // vừa khung đọc 290×184 px tham chiếu ở cỡ chữ 8

        private static readonly (string Path, string StageName)[] Layouts =
        {
            ("Assets/_Project/Data/Levels/Stage01_CastleGate_Layout.txt", "Castle Gate"),
            ("Assets/_Project/Data/Levels/Stage02_BambooForest_Layout.txt", "Bamboo Forest"),
            ("Assets/_Project/Data/Levels/Stage03_KagemushaCourtyard_Layout.txt", "Kagemusha Courtyard"),
        };

        private string _directory;

        [SetUp]
        public void SetUp() =>
            _directory = Path.Combine(Path.GetTempPath(), "SecretMissionCodexTests_" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_directory))
            {
                Directory.Delete(_directory, true);
            }
        }

        [Test]
        public void Library_LoadsWithUniqueAsciiEntries()
        {
            CodexLibrarySO library = LoadLibrary();
            Assert.GreaterOrEqual(library.Count, 10);
            var ids = new HashSet<string>();
            foreach (CodexEntry entry in library.Entries)
            {
                Assert.IsFalse(string.IsNullOrEmpty(entry.Id), "Mục Codex thiếu id.");
                Assert.IsTrue(ids.Add(entry.Id), $"Id trùng: {entry.Id}");
                foreach (string text in new[] { entry.Title, entry.Subtitle, entry.FoundIn, entry.Body })
                {
                    Assert.IsFalse(string.IsNullOrEmpty(text), $"{entry.Id}: thiếu chữ.");
                    foreach (char c in text)
                    {
                        Assert.IsTrue(c == '\n' || (c >= 32 && c < 127),
                            $"{entry.Id}: ký tự '{c}' ngoài ASCII 32–126 (font Edo Pixel không có).");
                    }
                }
                Assert.LessOrEqual(entry.Body.Length, MaxBodyLength, $"{entry.Id}: thân bài quá dài cho khung Codex.");
            }
        }

        [Test]
        public void EveryEntry_HasExactlyOneScroll_InTheStageItNames()
        {
            CodexLibrarySO library = LoadLibrary();
            var placedIn = new Dictionary<string, string>();
            foreach ((string path, string stageName) in Layouts)
            {
                StageLayout layout = StageLayout.Parse(File.ReadAllText(FullPath(path)));
                foreach (StageLayout.ScrollInfo scroll in layout.Scrolls)
                {
                    Assert.IsNotNull(library.Find(scroll.EntryId), $"{path}: @scroll '{scroll.EntryId}' không có trong Codex.");
                    Assert.IsFalse(placedIn.ContainsKey(scroll.EntryId), $"Cuộn '{scroll.EntryId}' đặt hơn một lần.");
                    placedIn[scroll.EntryId] = stageName;
                    Assert.AreEqual(StageLayout.Empty, layout.GetCell(scroll.Cell.x, scroll.Cell.y),
                        $"Cuộn '{scroll.EntryId}' đè lên ô khác.");
                    Assert.IsTrue(StageLayout.IsStandable(layout.GetCell(scroll.Cell.x, scroll.Cell.y - 1)),
                        $"Cuộn '{scroll.EntryId}' không có nền.");
                }
            }
            foreach (CodexEntry entry in library.Entries)
            {
                Assert.IsTrue(placedIn.TryGetValue(entry.Id, out string stageName), $"Mục '{entry.Id}' chưa có cuộn trong stage nào.");
                StringAssert.Contains(stageName, entry.FoundIn, $"Mục '{entry.Id}': FoundIn không khớp stage có cuộn.");
            }
        }

        [Test]
        public void Parse_ReadsScrollHeader()
        {
            StageLayout layout = StageLayout.Parse("@name Test\n@origin 0 0\n@scroll 3 1 torii\n@grid\n.....\nEEEEE\n");

            Assert.AreEqual(1, layout.Scrolls.Count);
            Assert.AreEqual(new Vector2Int(3, 1), layout.Scrolls[0].Cell);
            Assert.AreEqual("torii", layout.Scrolls[0].EntryId);
        }

        [Test]
        public void Parse_ScrollHeaderWithoutId_Throws() =>
            Assert.Throws<FormatException>(() => StageLayout.Parse("@scroll 3 1\n@grid\n...\n"));

        [Test]
        public void Rules_FormatLabelsAndProgress()
        {
            Assert.AreEqual("3. Ashigaru", CodexRules.EntryLabel(2, "Ashigaru", true));
            Assert.AreEqual("3. " + CodexRules.LockedTitle, CodexRules.EntryLabel(2, "Ashigaru", false));
            Assert.AreEqual("5 / 13 scrolls", CodexRules.ProgressText(5, 13));
            StringAssert.Contains("Bamboo Forest", CodexRules.LockedBody("Stage 02 - Bamboo Forest"));
        }

        [Test]
        public void Progress_CountsOnlyCodexUnlocks()
        {
            var data = new SaveData();
            data.Unlock(CodexProgress.UnlockId("torii"));
            data.Unlock("stage.Stage02_BambooForest");
            var entries = new[]
            {
                new CodexEntry("torii", "Torii", "", "", ""),
                new CodexEntry("hokora", "Hokora", "", "", ""),
            };

            Assert.IsTrue(CodexProgress.IsCollected(data, "torii"));
            Assert.IsFalse(CodexProgress.IsCollected(data, "hokora"));
            Assert.AreEqual(1, CodexProgress.CountCollected(data, entries));
            Assert.IsTrue(CodexProgress.IsCodexUnlock("codex.torii"));
            Assert.IsFalse(CodexProgress.IsCodexUnlock("stage.Stage02_BambooForest"));
        }

        [Test]
        public void NewGame_KeepsCodex_ButErasesOtherProgress()
        {
            var storage = new FileSaveStorage(_directory, "save.json");
            var service = new SaveService(storage);
            service.Load();
            service.Data.SetCheckpoint("Stage01_CastleGate", "Checkpoint_Hokora_02");
            service.Data.MarkStageCleared("Stage01_CastleGate");
            service.Data.Unlock(CodexProgress.UnlockId("ishigaki"));
            service.Data.SetCoins(40);
            service.Save();

            service.DeleteSave(CodexProgress.IsCodexUnlock);
            var reader = new SaveService(storage);
            reader.Load();

            Assert.IsTrue(CodexProgress.IsCollected(reader.Data, "ishigaki"), "Codex phải còn sau New Game.");
            Assert.IsFalse(reader.Data.HasCheckpoint);
            Assert.AreEqual(0, reader.Data.ClearedStages.Count);
            Assert.AreEqual(0, reader.Data.Coins);
        }

        private static CodexLibrarySO LoadLibrary()
        {
            var library = AssetDatabase.LoadAssetAtPath<CodexLibrarySO>(LibraryPath);
            Assert.IsNotNull(library, $"{LibraryPath} không load được thành CodexLibrarySO — kiểm tra m_Script GUID.");
            return library;
        }

        private static string FullPath(string assetPath) =>
            Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? string.Empty, assetPath);
    }
}
