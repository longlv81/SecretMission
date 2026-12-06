using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using SecretMission.Core.Codex;
using SecretMission.Core.Localization;
using SecretMission.Core.Settings;
using SecretMission.Data;
using SecretMission.UI.Menus;
using UnityEditor;
using UnityEngine;

namespace SecretMission.Tests.EditMode
{
    /// <summary>
    /// <see cref="Localizer"/> + bảng <c>Strings_vi.json</c>: chọn ngôn ngữ, tra bản dịch, và mọi chữ hiển thị của dữ liệu
    /// (Codex, tên stage) đều có bản tiếng Việt. Font có đủ glyph: <c>Tools/ArtGen/tests/test_edo_font.py</c>.
    /// </summary>
    public sealed class LocalizationTests
    {
        private const string CodexLibraryPath = "Assets/_Project/Data/Codex/CodexLibrary_Edo.asset";
        private const string TestPrefix = "SecretMission.Tests.Localization.";

        [SetUp]
        public void SetUp()
        {
            Localizer.ClearCache();
            Localizer.SetLanguage(Localizer.English);
        }

        [TearDown]
        public void TearDown()
        {
            Localizer.SetLanguage(Localizer.English);
            new SettingsStore(TestPrefix).Reset();
        }

        [Test]
        public void Resolve_PrefersSavedThenSystemLanguage()
        {
            Assert.AreEqual(Localizer.Vietnamese, Localizer.Resolve("vi", SystemLanguage.English));
            Assert.AreEqual(Localizer.English, Localizer.Resolve("en", SystemLanguage.Vietnamese));
            Assert.AreEqual(Localizer.Vietnamese, Localizer.Resolve(string.Empty, SystemLanguage.Vietnamese));
            Assert.AreEqual(Localizer.English, Localizer.Resolve(string.Empty, SystemLanguage.Japanese));
            Assert.AreEqual(Localizer.English, Localizer.Resolve("xx", SystemLanguage.French));
        }

        [Test]
        public void Next_CyclesThroughAllLanguages()
        {
            Assert.AreEqual(Localizer.Vietnamese, Localizer.Next(Localizer.English));
            Assert.AreEqual(Localizer.English, Localizer.Next(Localizer.Vietnamese));
            Assert.AreEqual("Tiếng Việt", Localizer.NativeName(Localizer.Vietnamese));
        }

        [Test]
        public void SetLanguage_RaisesChangedOnlyWhenDifferent_UnknownFallsBackToEnglish()
        {
            int raised = 0;
            void OnChanged() => raised++;
            Localizer.LanguageChanged += OnChanged;
            try
            {
                Localizer.SetLanguage(Localizer.English);
                Localizer.SetLanguage(Localizer.Vietnamese);
                Localizer.SetLanguage(Localizer.Vietnamese);
                Localizer.SetLanguage("klingon");
            }
            finally
            {
                Localizer.LanguageChanged -= OnChanged;
            }
            Assert.AreEqual(2, raised);
            Assert.AreEqual(Localizer.English, Localizer.Current);
        }

        [Test]
        public void Tr_TranslatesKnownText_KeepsUnknownText()
        {
            Assert.AreEqual("Continue", Localizer.Tr("Continue"));
            Localizer.SetLanguage(Localizer.Vietnamese);
            Assert.AreEqual("Tiếp tục", Localizer.Tr("Continue"));
            Assert.AreEqual("KAGEMUSHA", Localizer.Tr("KAGEMUSHA"));
            Assert.AreEqual(string.Empty, Localizer.Tr(null));
        }

        [Test]
        public void Rules_UseCurrentLanguage()
        {
            Localizer.SetLanguage(Localizer.Vietnamese);
            Assert.AreEqual("5 / 13 cuộn", CodexRules.ProgressText(5, 13));
            Assert.AreEqual("2. Rừng tre  (đã qua)", MenuRules.StageLabel(1, Localizer.Tr("Bamboo Forest"), true, true));
            StringAssert.Contains("Rừng tre", CodexRules.LockedBody("Stage 02 - Bamboo Forest"));
        }

        [Test]
        public void StringTable_NormalizesToPrecomposedLetters()
        {
            // "ế" gõ bằng dấu rời (e + ◌̂ + ◌́) → một ký tự dựng sẵn, vì font pixel chỉ có dạng dựng sẵn.
            StringTable table = StringTable.FromJson("vi", "{\"entries\":[{\"en\":\"Next\",\"text\":\"Tiếp\"}]}");
            Assert.IsTrue(table.TryGet("Next", out string text));
            Assert.AreEqual("Tiếp", text);
            Assert.AreEqual(4, text.Length);
        }

        [Test]
        public void VietnameseTable_IsPrecomposedAndKeepsPlaceholders()
        {
            StringTable table = LoadVietnamese();
            Assert.Greater(table.Count, 0, "Strings_vi.json trống hoặc không đọc được");
            foreach (string source in table.Sources)
            {
                table.TryGet(source, out string text);
                Assert.IsTrue(text.IsNormalized(NormalizationForm.FormC), $"Chưa chuẩn NFC: {text}");
                CollectionAssert.AreEquivalent(Placeholders(source), Placeholders(text), $"Sai {{n}} trong bản dịch của: {source}");
            }
        }

        [Test]
        public void EveryCodexText_HasVietnameseTranslation()
        {
            var library = AssetDatabase.LoadAssetAtPath<CodexLibrarySO>(CodexLibraryPath);
            Assert.IsNotNull(library, CodexLibraryPath);
            StringTable table = LoadVietnamese();
            var missing = new List<string>();
            foreach (CodexEntry entry in library.Entries)
            {
                foreach (string text in new[] { entry.Title, entry.Subtitle, entry.FoundIn, entry.Body })
                {
                    if (!string.IsNullOrEmpty(text) && !table.Contains(text))
                    {
                        missing.Add($"{entry.Id}: {text}");
                    }
                }
            }
            CollectionAssert.IsEmpty(missing, "Sửa chữ Codex thì cập nhật khóa trong Strings_vi.json");
        }

        [Test]
        public void EveryStageName_HasVietnameseTranslation()
        {
            StringTable table = LoadVietnamese();
            foreach (string guid in AssetDatabase.FindAssets("t:LevelDataSO"))
            {
                var level = AssetDatabase.LoadAssetAtPath<LevelDataSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (level != null && !string.IsNullOrEmpty(level.DisplayName))
                {
                    Assert.IsTrue(table.Contains(level.DisplayName), $"Thiếu bản dịch tên stage '{level.DisplayName}'");
                }
            }
        }

        [Test]
        public void LanguageCode_SavesInSettings()
        {
            var store = new SettingsStore(TestPrefix);
            store.Reset();
            Assert.AreEqual(string.Empty, store.Load().LanguageCode);

            GameSettings settings = store.Load();
            settings.LanguageCode = Localizer.Vietnamese;
            store.Save(settings);

            Assert.AreEqual(Localizer.Vietnamese, store.Load().LanguageCode);
        }

        private static StringTable LoadVietnamese()
        {
            var asset = Resources.Load<TextAsset>($"{Localizer.ResourceFolder}/Strings_{Localizer.Vietnamese}");
            Assert.IsNotNull(asset, "Thiếu Resources/Localization/Strings_vi.json");
            return StringTable.FromJson(Localizer.Vietnamese, asset.text);
        }

        private static List<string> Placeholders(string text)
        {
            var result = new List<string>();
            foreach (Match match in Regex.Matches(text, @"\{\d+\}"))
            {
                result.Add(match.Value);
            }
            return result;
        }
    }
}
