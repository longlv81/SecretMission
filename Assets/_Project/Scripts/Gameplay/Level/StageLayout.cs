using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SecretMission.Gameplay.Level
{
    /// <summary>
    /// Layout một stage dạng lưới ký tự (1 ký tự = 1 ô tile = 1 unit), đọc từ file text sinh bởi
    /// <c>Tools/LevelGen/*.py</c>. Công cụ Editor dựng Tilemap + entity từ đây; test kiểm tra thiết kế từ đây.
    /// <code>
    /// # chú thích
    /// @name Stage_01_CastleGate
    /// @origin 0 -8                 ← ô world của ký tự dưới-trái
    /// @act 1 Act1_OutsideCastle 0  ← số hồi, tên, x bắt đầu
    /// @backwall x0 y0 x1 y1        ← vách nền không va chạm (gồm hai đầu)
    /// @exit torii                  ← kiểu cổng ra (tùy chọn): passage (mật đạo, mặc định) | torii
    /// @background courtyard        ← bộ nền parallax (tùy chọn): edo (mặc định) | courtyard (sân chùa đêm — màn boss)
    /// @arena x0 x1                 ← cột đấu trường boss (gồm hai đầu, chỉ màn boss)
    /// @refuge x0 y0 x1 y1          ← chỗ trú Bão kiếm gió của boss (gồm hai đầu, chỉ màn boss)
    /// @scroll x y id               ← cuộn makimono (mục Codex id), chân tại ô world (x, y)
    /// @grid
    /// ...........                  ← hàng trên cùng trước
    /// </code>
    /// </summary>
    public sealed class StageLayout
    {
        // 1. Constants — ký hiệu ô (khớp Tools/LevelGen/stage_grid.py)
        public const char Empty = '.';
        public const char Earth = 'E';
        public const char Ishigaki = 'I';
        public const char Kawara = 'K';
        public const char Plank = '=';
        public const char PlayerSpawn = 'P';
        public const char Ashigaru = 'A';
        public const char Kumigashira = 'C';
        public const char Samurai = 'S';
        public const char Hokora = 'H';
        public const char Exit = 'T';

        // Bẫy (4.4) — đặt prefab Trap_*.
        public const char Makibishi = '^';

        /// <summary>Cửa sập tre: nằm ở HÀNG SÀN (mặt trên = đỉnh ô), mỗi cửa rộng <see cref="TrapdoorWidth"/> ô, bản lề trái.</summary>
        public const char Trapdoor = 'D';

        /// <summary>Khúc gỗ lắc: treo từ đáy ô trần ngay phía trên.</summary>
        public const char SwingingLog = 'L';

        // Vật phẩm (4.5) — đặt prefab Item_*.
        public const char Onigiri = 'o';
        public const char Sake = 's';
        public const char Koban = '$';

        // Đèn (5.3) — sprite + Light2D.
        /// <summary>Đèn lồng giấy chōchin: treo từ đáy ô trần ngay phía trên.</summary>
        public const char Chochin = 'c';

        /// <summary>Đèn đá tōrō: đứng trên mặt đất.</summary>
        public const char Toro = 't';

        // Boss (5.6).
        /// <summary>Boss Kagemusha: đứng trên mặt đất trong <see cref="Arena"/>.</summary>
        public const char Boss = 'B';

        /// <summary>Đèn lồng nguy hiểm của đấu trường boss: treo trên dây ở mép trên ô (không cần trần), rơi lửa phase 3.</summary>
        public const char HazardLantern = '!';

        public const int TrapdoorWidth = 2;

        public const string ExitStylePassage = "passage";
        public const string ExitStyleTorii = "torii";

        public const string BackgroundEdo = "edo";
        public const string BackgroundCourtyard = "courtyard";

        private const string ValidSymbols = ".EIK=PACSHT^DLos$ctB!";

        // 3. Private fields
        private readonly string[] _rows; // hàng trên cùng trước
        private readonly List<ActInfo> _acts;
        private readonly List<RectInt> _backwalls;
        private readonly List<RectInt> _refuges;
        private readonly List<ScrollInfo> _scrolls;

        private StageLayout(string name, Vector2Int origin, string[] rows, List<ActInfo> acts, List<RectInt> backwalls,
            string exitStyle, string background, RangeInt arena, List<RectInt> refuges, List<ScrollInfo> scrolls)
        {
            _scrolls = scrolls;
            Name = name;
            Origin = origin;
            ExitStyle = exitStyle;
            Background = background;
            Arena = arena;
            _rows = rows;
            _acts = acts;
            _backwalls = backwalls;
            _refuges = refuges;
        }

        // 4. Properties
        public string Name { get; }

        /// <summary>Kiểu cổng ra: <see cref="ExitStylePassage"/> (mật đạo, mặc định) hoặc <see cref="ExitStyleTorii"/>.</summary>
        public string ExitStyle { get; }

        /// <summary>Bộ nền parallax: <see cref="BackgroundEdo"/> (mặc định) hoặc <see cref="BackgroundCourtyard"/>.</summary>
        public string Background { get; }

        /// <summary>Cột đấu trường boss (<c>start</c> = x0, <c>length</c> = số cột); length 0 = màn không có boss.</summary>
        public RangeInt Arena { get; }

        public bool HasArena => Arena.length > 0;

        /// <summary>Ô world của ký tự dưới-trái lưới.</summary>
        public Vector2Int Origin { get; }

        public int Width => _rows[0].Length;
        public int Height => _rows.Length;

        /// <summary>Vùng ô world mà lưới phủ (dùng cho camera confiner, KillZone).</summary>
        public RectInt Bounds => new RectInt(Origin.x, Origin.y, Width, Height);

        public IReadOnlyList<ActInfo> Acts => _acts;
        public IReadOnlyList<RectInt> Backwalls => _backwalls;

        /// <summary>Chỗ trú Bão kiếm gió (Tempest) của boss (ô world; RectInt xMax/yMax là mép ngoài).</summary>
        public IReadOnlyList<RectInt> Refuges => _refuges;

        /// <summary>Cuộn makimono (Codex) theo thứ tự trong file.</summary>
        public IReadOnlyList<ScrollInfo> Scrolls => _scrolls;

        // 7. Public methods

        /// <summary>Ký hiệu tại ô world; ngoài lưới trả về <see cref="Empty"/>.</summary>
        public char GetCell(int x, int y)
        {
            int column = x - Origin.x;
            int row = Height - 1 - (y - Origin.y);
            if (column < 0 || column >= Width || row < 0 || row >= Height)
            {
                return Empty;
            }
            return _rows[row][column];
        }

        /// <summary>Mọi ô khác rỗng, kèm ô world của nó.</summary>
        public IEnumerable<(Vector2Int Cell, char Symbol)> NonEmptyCells()
        {
            for (int row = 0; row < Height; row++)
            {
                for (int column = 0; column < Width; column++)
                {
                    char symbol = _rows[row][column];
                    if (symbol != Empty)
                    {
                        yield return (new Vector2Int(Origin.x + column, Origin.y + Height - 1 - row), symbol);
                    }
                }
            }
        }

        /// <summary>Hồi chứa cột <paramref name="x"/> (hồi có StartX lớn nhất ≤ x).</summary>
        public ActInfo ActAt(int x)
        {
            ActInfo found = _acts.Count > 0 ? _acts[0] : default;
            foreach (ActInfo act in _acts)
            {
                if (act.StartX <= x && act.StartX >= found.StartX)
                {
                    found = act;
                }
            }
            return found;
        }

        public static bool IsSolid(char symbol) => symbol == Earth || symbol == Ishigaki || symbol == Kawara;

        public static bool IsStandable(char symbol) => IsSolid(symbol) || symbol == Plank;

        /// <summary>Nhân vật & mốc đứng trên mặt đất cần khoảng trống trên đầu (địch, spawn, hokora, cổng).</summary>
        public static bool IsEntity(char symbol) =>
            IsEnemy(symbol) || symbol == PlayerSpawn || symbol == Hokora || symbol == Exit || symbol == Boss;

        public static bool IsEnemy(char symbol) => symbol == Ashigaru || symbol == Kumigashira || symbol == Samurai;

        public static bool IsItem(char symbol) => symbol == Onigiri || symbol == Sake || symbol == Koban;

        public static bool IsTrap(char symbol) => symbol == Makibishi || symbol == Trapdoor || symbol == SwingingLog;

        public static bool IsLight(char symbol) => symbol == Chochin || symbol == Toro;

        /// <summary>Vật treo từ trần (gốc ở mép trên ô) thay vì đứng trên nền.</summary>
        public static bool IsHanging(char symbol) => symbol == SwingingLog || symbol == Chochin;

        /// <exception cref="FormatException">Header sai, lưới không đều hoặc có ký hiệu lạ (kèm số dòng).</exception>
        public static StageLayout Parse(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            string name = string.Empty;
            string exitStyle = ExitStylePassage;
            string background = BackgroundEdo;
            var arena = new RangeInt(0, 0);
            var refuges = new List<RectInt>();
            var scrolls = new List<ScrollInfo>();
            Vector2Int origin = Vector2Int.zero;
            var acts = new List<ActInfo>();
            var backwalls = new List<RectInt>();
            var rows = new List<string>();
            bool inGrid = false;

            string[] lines = text.Replace("\r", string.Empty).Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                int lineNumber = i + 1;
                if (inGrid)
                {
                    if (line.Length == 0)
                    {
                        continue;
                    }
                    if (rows.Count > 0 && line.Length != rows[0].Length)
                    {
                        throw new FormatException($"Dòng {lineNumber}: dài {line.Length}, cần {rows[0].Length}.");
                    }
                    int bad = IndexOfInvalidSymbol(line);
                    if (bad >= 0)
                    {
                        throw new FormatException($"Dòng {lineNumber}, cột {bad}: ký hiệu lạ '{line[bad]}'.");
                    }
                    rows.Add(line);
                    continue;
                }

                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }

                string[] parts = line.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                switch (parts[0])
                {
                    case "@name":
                        name = RequireArgs(parts, 1, lineNumber)[1];
                        break;
                    case "@origin":
                        RequireArgs(parts, 2, lineNumber);
                        origin = new Vector2Int(ParseInt(parts[1], lineNumber), ParseInt(parts[2], lineNumber));
                        break;
                    case "@act":
                        RequireArgs(parts, 3, lineNumber);
                        acts.Add(new ActInfo(ParseInt(parts[1], lineNumber), parts[2], ParseInt(parts[3], lineNumber)));
                        break;
                    case "@backwall":
                        backwalls.Add(ParseRect(parts, lineNumber));
                        break;
                    case "@refuge":
                        refuges.Add(ParseRect(parts, lineNumber));
                        break;
                    case "@scroll":
                        RequireArgs(parts, 3, lineNumber);
                        scrolls.Add(new ScrollInfo(
                            new Vector2Int(ParseInt(parts[1], lineNumber), ParseInt(parts[2], lineNumber)), parts[3]));
                        break;
                    case "@arena":
                        RequireArgs(parts, 2, lineNumber);
                        int arenaStart = ParseInt(parts[1], lineNumber);
                        int arenaEnd = ParseInt(parts[2], lineNumber);
                        arena = new RangeInt(Mathf.Min(arenaStart, arenaEnd), Mathf.Abs(arenaEnd - arenaStart) + 1);
                        break;
                    case "@background":
                        background = RequireArgs(parts, 1, lineNumber)[1];
                        if (background != BackgroundEdo && background != BackgroundCourtyard)
                        {
                            throw new FormatException($"Dòng {lineNumber}: bộ nền lạ '{background}'.");
                        }
                        break;
                    case "@exit":
                        exitStyle = RequireArgs(parts, 1, lineNumber)[1];
                        if (exitStyle != ExitStylePassage && exitStyle != ExitStyleTorii)
                        {
                            throw new FormatException($"Dòng {lineNumber}: kiểu cổng lạ '{exitStyle}'.");
                        }
                        break;
                    case "@grid":
                        inGrid = true;
                        break;
                    default:
                        throw new FormatException($"Dòng {lineNumber}: không hiểu '{parts[0]}'.");
                }
            }

            if (rows.Count == 0)
            {
                throw new FormatException("Layout không có lưới (@grid).");
            }
            return new StageLayout(name, origin, rows.ToArray(), acts, backwalls, exitStyle, background, arena, refuges,
                scrolls);
        }

        // 8. Private methods
        /// <summary>"@xxx x0 y0 x1 y1" → RectInt ô world gồm hai đầu.</summary>
        private static RectInt ParseRect(string[] parts, int lineNumber)
        {
            RequireArgs(parts, 4, lineNumber);
            int x0 = ParseInt(parts[1], lineNumber);
            int y0 = ParseInt(parts[2], lineNumber);
            int x1 = ParseInt(parts[3], lineNumber);
            int y1 = ParseInt(parts[4], lineNumber);
            return new RectInt(Mathf.Min(x0, x1), Mathf.Min(y0, y1), Mathf.Abs(x1 - x0) + 1, Mathf.Abs(y1 - y0) + 1);
        }

        private static int IndexOfInvalidSymbol(string line)
        {
            for (int i = 0; i < line.Length; i++)
            {
                if (ValidSymbols.IndexOf(line[i]) < 0)
                {
                    return i;
                }
            }
            return -1;
        }

        private static string[] RequireArgs(string[] parts, int count, int lineNumber)
        {
            if (parts.Length - 1 < count)
            {
                throw new FormatException($"Dòng {lineNumber}: {parts[0]} cần {count} tham số.");
            }
            return parts;
        }

        private static int ParseInt(string value, int lineNumber)
        {
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result))
            {
                throw new FormatException($"Dòng {lineNumber}: '{value}' không phải số nguyên.");
            }
            return result;
        }

        /// <summary>Một cuộn makimono: ô world dưới chân + id mục Codex.</summary>
        public readonly struct ScrollInfo
        {
            public ScrollInfo(Vector2Int cell, string entryId)
            {
                Cell = cell;
                EntryId = entryId;
            }

            public Vector2Int Cell { get; }
            public string EntryId { get; }
        }

        /// <summary>Một hồi (act) của stage: bắt đầu từ cột <see cref="StartX"/> tới hồi kế tiếp.</summary>
        public readonly struct ActInfo
        {
            public ActInfo(int number, string name, int startX)
            {
                Number = number;
                Name = name;
                StartX = startX;
            }

            public int Number { get; }
            public string Name { get; }
            public int StartX { get; }
        }
    }
}
