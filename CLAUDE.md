# CLAUDE.md — SecretMission

> **Kim chỉ nam kỹ thuật (Technical Specification) cho dự án SecretMission.**
> Mọi thành viên (và AI hỗ trợ) phải đọc file này trước khi viết code, tạo asset hay mở Pull Request.
> Khi có quyết định kiến trúc mới, cập nhật file này **trong cùng PR** với thay đổi đó.

---

## 📌 Mục lục

0. [Thông tin kỹ thuật nhanh](#0-thông-tin-kỹ-thuật-nhanh)
1. [Project Overview](#1-project-overview)
2. [Git & Workflow Guidelines](#2-git--workflow-guidelines)
3. [Architecture & Design Patterns](#3-architecture--design-patterns)
4. [Naming Conventions & Code Style (C#)](#4-naming-conventions--code-style-c)
5. [GameObject & Asset Structure](#5-gameobject--asset-structure)
6. [Development Roadmap](#6-development-roadmap)
7. [Quy tắc dành cho Claude (AI Assistant)](#7-quy-tắc-dành-cho-claude-ai-assistant)

---

## 0. Thông tin kỹ thuật nhanh

| Hạng mục | Giá trị |
|---|---|
| Engine | **Unity 6** — `6000.6.0f1` |
| Render Pipeline | **URP** `17.6.0` (cần chuyển sang **2D Renderer** — xem Phase 0) |
| Input | **Input System** `1.20.0` (file `Assets/InputSystem_Actions.inputactions`) — **không dùng** `UnityEngine.Input` cũ |
| Ngôn ngữ | C# (Assembly-CSharp → sẽ tách Assembly Definitions) |
| Physics | **Physics 2D** (`Rigidbody2D`, `Collider2D`) — không dùng Physics 3D |
| Đồ họa | 2D Pixel Art, **PPU = 16** (đề xuất, chốt ở Phase 0), Filter Mode = `Point`, Compression = `None` |
| Camera | Pixel Perfect Camera (URP) + Cinemachine (2D follow) |
| Version Control | **GitHub**, mô hình **Git Flow** |
| IDE | Visual Studio / JetBrains Rider |
| Test | Unity Test Framework `1.8.0` (EditMode + PlayMode) |

> ⚠️ Thư mục gốc đang có `.plastic/` và `ignore.conf` (Unity Version Control). Dự án dùng **GitHub** làm nguồn chính — không commit song song lên Plastic để tránh lệch lịch sử.

---

## 1. Project Overview

### 1.1. Tóm tắt

**SecretMission** là game **2D Platformer kết hợp Hack & Slash** lấy bối cảnh **Nhật Bản thời kỳ Edo (1603–1868)**, đồ họa **Pixel Art cổ điển, huyền bí**. Người chơi vào vai một nhẫn giả đơn độc, vượt qua các **Màn chơi (Stages)** đầy cạm bẫy và kẻ thù để hoàn thành nhiệm vụ bí mật.

### 1.2. Nhân vật chính — "Ninja tóc trắng"

- **Ngoại hình:** Mái tóc trắng vuốt ngược ra sau đầy cá tính, trang phục nhẫn giả (shinobi shōzoku) màu chàm đêm, khăn đỏ thẫm che mặt với 2 đuôi khăn bay theo chuyển động. **Katana đeo bên hông** (saya sơn mài đen, tsuba vàng), cùng đồ nghề nhẫn giả: shuriken trên obi, kunai giắt đùi, cuộn mật lệnh makimono sau lưng, giáp tay tekko. Chi tiết: `Docs/Characters/Player_Ninja.md`.
- **Phong cách chuyển động:** Nhanh, gọn, "thoắt ẩn thoắt hiện" — mọi animation phải có cảm giác **snappy** (ít frame anticipation, nhiều frame follow-through, có afterimage/vệt mờ khi Dash).
- **Bộ kỹ năng:**

| Hành động | Mô tả | Ghi chú thiết kế |
|---|---|---|
| Move | Trái/phải | Có acceleration/deceleration, không trượt "băng" |
| Jump | Nhảy | Variable jump height (nhả nút sớm → nhảy thấp) |
| Double Jump | Nhảy lần 2 trên không | Reset khi chạm đất/bám tường (nếu có) |
| Dash / Roll | Lướt né | Có **i-frames** (bất tử ngắn), cooldown, tiêu Stamina |
| Katana Combo | Rút kiếm (Draw) rồi chém **3 đòn**: Yoko-giri ↔ · Kiri-age ↗ · **Sandan-giri** (3 nhát, nhát cuối làm ngã khuỵu) → tra kiếm | Input buffer + combo window; số liệu từng đòn trong `PlayerStatsSO` ▸ Combo Steps + Combo Finisher; các đòn không lướt tới |
| Nhẫn thuật (Ninjutsu) | Kết ấn bằng phím hướng: **Gama no Jutsu** (↓↑↓ — triệu hồi cóc khổng lồ đè xuống) · **Kuji-kiri** (↑↓←→ — lưới 9 nhát bay tới, phá thế thủ) | Phím **I** bật/tắt thế kết ấn (giữ thế tới khi bấm lại hoặc thi triển). Gama tiêu 1/2, Kuji 2/3 thanh **Ki** (đầy đầu màn, +1/10 mỗi nhát trúng địch, hồi liên tục gần đền hokora); số liệu `PlayerStatsSO` ▸ Ki & Ninjutsu. Chi tiết: `Docs/Characters/Player_Ninja.md` |

**Game feel bắt buộc:** Coyote Time (~0.1s), Jump Buffer (~0.1s), Hit-Stop (khựng hình 0.05–0.1s khi chém trúng), Camera Shake nhẹ.

### 1.3. Hai loại màn chơi (Win Conditions)

| Loại | Tên | Điều kiện thắng | Ví dụ điểm kết thúc |
|---|---|---|---|
| **Loại 1** | **Màn hành trình** (`Journey`) | Đi từ điểm xuất phát **A** đến cổng thoát **B** | Cổng **Torii**, **Mật đạo** lâu đài |
| **Loại 2** | **Màn thanh trừng** (`Purge`) | Tiêu diệt **toàn bộ** kẻ địch trong màn → cổng mở khóa | Cửa trượt **shōji** / cổng gỗ bị niêm phong mở ra |
| Màn boss | **Màn boss** (`Boss`) | Hạ boss của màn → bùa niêm phong trên cổng cháy, bước qua cổng | Cổng **Torii** sau sân chùa (Stage 03 — Kagemusha) |

> Mỗi màn khai báo loại win condition qua `LevelData` (ScriptableObject), **không hard-code** trong scene.

### 1.4. Quy tắc thẩm mỹ Edo (BẮT BUỘC)

Mọi GameObject/Asset phải thuộc chủ đề Edo. Bảng tham chiếu khi đặt tên & thiết kế:

| Khái niệm game chung | Phiên bản Edo trong SecretMission |
|---|---|
| Tường / nền | Lâu đài gỗ, tường đá thành (ishigaki), mái ngói kawara |
| Đuốc / nguồn sáng | Đèn lồng giấy **chōchin**, đèn đá **tōrō** |
| Hồi máu | Bình rượu **sake**, cơm nắm **onigiri** |
| Hồi stamina | Trà xanh, bánh **dango** |
| Tiền / điểm | Đồng xu **mon**, thỏi vàng **koban** |
| Bẫy gai | Chông sắt **makibishi** |
| Bẫy sập | Cửa sập bằng tre, sàn gỗ "nightingale floor" |
| Checkpoint | Đền thờ nhỏ (**hokora**), bàn thờ **jizō** |
| Cổng kết thúc | Cổng **Torii**, mật đạo |
| Kẻ địch | Ashigaru (lính bộ), Samurai, Ronin, Ninja đối thủ, Yōkai (boss/huyền bí) |
| UI | Họa tiết giấy washi, cuộn giấy makimono, mực sumi-e |

❌ **Cấm:** vật thể hiện đại/phương Tây (súng hiện đại, bình máu đỏ kiểu RPG, rương kho báu châu Âu, đuốc kiểu trung cổ...).

---

## 2. Git & Workflow Guidelines

### 2.1. Mô hình nhánh (Git Flow)

```
main ────●─────────────────●──────────── (release, luôn build được)
          \               / \
release/   \       ●─────●   \
            \     /           \
develop ─────●───●───●───●─────●──────── (tích hợp phát triển)
              \     /   \   /
feature/       ●───●     ●─●
```

| Nhánh | Mục đích | Tách từ | Merge vào |
|---|---|---|---|
| `main` | Bản phát hành ổn định, gắn tag version | — | — |
| `develop` | Nhánh tích hợp chính | `main` | `release/*` |
| `feature/<tên>` | Mỗi tính năng | `develop` | `develop` |
| `bugfix/<tên>` | Sửa lỗi trên develop | `develop` | `develop` |
| `release/<vX.Y.Z>` | Chuẩn bị phát hành, chỉ fix nhỏ | `develop` | `main` + `develop` |
| `hotfix/<tên>` | Sửa gấp lỗi trên bản release | `main` | `main` + `develop` |

> 🔀 **Nhánh phát triển mặc định là `develop`.** Mọi Pull Request (feature, bugfix, docs, chore...) đều mở với **base = `develop`** — kể cả khi GitHub/công cụ tạo PR tự điền sẵn `main`. `main` **chỉ** nhận merge từ `release/*` hoặc `hotfix/*`. `develop` là nhánh lâu dài, **không bao giờ xóa** (bật branch protection; tắt "Automatically delete head branches" hoặc bảo vệ `develop`). Bắt đầu việc mới luôn từ `develop` mới nhất: `git checkout develop && git pull`.

**Quy tắc đặt tên nhánh:** `kebab-case`, tiếng Anh, ngắn gọn, mô tả đúng việc.

```
feature/player-controller
feature/katana-combo-system
feature/enemy-ashigaru-ai
feature/level-purge-win-condition
bugfix/double-jump-not-reset
bugfix/dash-ignores-iframes
hotfix/crash-on-load-stage-02
release/v0.3.0
```

### 2.2. Commit Message

**Định dạng:**

```
[type] scope: mô tả ngắn ở thể mệnh lệnh (≤ 72 ký tự)

(Tùy chọn) Thân commit: giải thích TẠI SAO, không chỉ CÁI GÌ.

(Tùy chọn) Refs: #<issue-number>
```

| Type | Khi nào dùng |
|---|---|
| `[feat]` | Tính năng mới |
| `[fix]` | Sửa lỗi |
| `[refactor]` | Cấu trúc lại code, không đổi hành vi |
| `[docs]` | Tài liệu (bao gồm CLAUDE.md) |
| `[art]` | Thêm/sửa sprite, animation, tileset |
| `[audio]` | Thêm/sửa âm thanh, nhạc |
| `[level]` | Thiết kế/chỉnh sửa màn chơi (scene, tilemap) |
| `[perf]` | Tối ưu hiệu năng |
| `[test]` | Thêm/sửa test |
| `[chore]` | Cấu hình, package, `.gitignore`, build settings |

**Ví dụ:**

```
[feat] player: add 3-hit katana combo with input buffer
[fix] player: reset double jump when landing on one-way platform
[refactor] enemy: move ashigaru logic into state classes
[level] stage02: add makibishi traps near castle gate
[docs] claude: update roadmap phase 2 status
```

### 2.3. Quy trình làm việc

1. `git checkout develop && git pull`
2. `git checkout -b feature/<tên>`
3. Commit nhỏ, thường xuyên; mỗi commit **phải compile được**.
4. Push và mở **Pull Request vào `develop`**.
5. PR checklist:
   - [ ] Không có lỗi/warning mới trong Console
   - [ ] Không commit `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `*.csproj`, `*.sln*`
   - [ ] Mọi asset mới đều có file `.meta` đi kèm
   - [ ] Asset tuân thủ chủ đề Edo (Mục 1.4)
   - [ ] Đã test trong Play Mode
6. Squash & Merge, xóa nhánh feature.

### 2.4. Lưu ý Git riêng cho Unity

- **Asset Serialization = Force Text**, **Version Control Mode = Visible Meta Files** (Project Settings → Editor).
- Dùng **Git LFS** cho file nhị phân lớn: `*.png`, `*.psd`, `*.aseprite`, `*.wav`, `*.ogg`, `*.mp3`, `*.ttf`.
- **Tránh 2 người cùng sửa 1 scene.** Chia nhỏ nội dung thành Prefab; nếu bắt buộc, báo trước trên kênh team.
- Cấu hình **UnityYAMLMerge** (Smart Merge) cho `.unity`, `.prefab`, `.asset`.
- **Sau khi clone, mỗi máy chạy 1 lần** để bật LFS + đăng ký merge driver `unityyamlmerge` (cấu hình cục bộ, không commit được):
  ```
  powershell -ExecutionPolicy Bypass -File Tools/setup-git.ps1
  ```
  Nếu Unity cài ở đường dẫn khác, thêm `-EditorPath "<...>\Hub\Editor\6000.6.0f1\Editor"`.

---

## 3. Architecture & Design Patterns

### 3.1. Sơ đồ kiến trúc tổng thể

```
┌─────────────────────────── Core / Services (Persistent) ───────────────────────────┐
│ GameManager  SceneLoader  AudioManager  SaveManager  InputReader(SO)  PoolManager  │
└─────────────────────────────────────────────────────────────────────────────────────┘
          │ (Events / Event Channels)                 ▲
          ▼                                           │
┌──── Gameplay ────┐   ┌──── Level ─────┐   ┌──── UI ──────┐
│ Player (FSM)     │   │ LevelManager   │   │ HUD (HP/STA) │
│ Enemy  (FSM)     │◄─►│ WinCondition   │──►│ Pause/Menu   │
│ Combat (Hit/Hurt)│   │ Spawner/Gate   │   │ Stage Result │
└──────────────────┘   └────────────────┘   └──────────────┘
          ▲                    ▲
          └──── Data (ScriptableObjects): PlayerStats, EnemyData, LevelData, ItemData
```

**Nguyên tắc vàng:**
- **Gameplay không tham chiếu trực tiếp UI.** UI lắng nghe sự kiện.
- **Dữ liệu cân bằng (máu, sát thương, tốc độ) nằm trong ScriptableObject**, không hard-code.
- **Composition over Inheritance:** ưu tiên ghép Component nhỏ (`Health`, `Hurtbox`, `Hitbox`, `Mover2D`) thay vì cây kế thừa sâu.

### 3.2. Singleton — Manager toàn cục

Dùng cho: `GameManager`, `AudioManager`, `SceneLoader`, `SaveManager`, `PoolManager`.

```csharp
public abstract class Singleton<T> : MonoBehaviour where T : MonoBehaviour
{
    public static T Instance { get; private set; }

    protected virtual void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this as T;
        DontDestroyOnLoad(gameObject);
    }
}

public sealed class AudioManager : Singleton<AudioManager> { /* ... */ }
```

> Bản thật: `Scripts/Core/Singleton/Singleton.cs` — thêm `HasInstance`, tự tách khỏi parent trước `DontDestroyOnLoad`, và reset `Instance` trong `OnDestroy` (tránh tham chiếu object đã hủy khi thoát Play Mode / test).

**Giới hạn:** Chỉ Manager hệ thống mới là Singleton. **Không** biến `Player`, `LevelManager`, `Enemy` thành Singleton. Các Manager được khởi tạo từ scene `Bootstrap` (xem Mục 5).

### 3.3. State Pattern — FSM cho Player & Enemy

```csharp
public interface IState
{
    void Enter();
    void Tick(float deltaTime);       // Update
    void FixedTick(float deltaTime);  // FixedUpdate (physics)
    void Exit();
}

public sealed class StateMachine
{
    public IState CurrentState { get; private set; }

    public void ChangeState(IState newState)
    {
        if (newState == CurrentState) return;
        CurrentState?.Exit();
        CurrentState = newState;
        CurrentState.Enter();
    }

    public void Tick(float dt) => CurrentState?.Tick(dt);
    public void FixedTick(float dt) => CurrentState?.FixedTick(dt);
}
```

> Bản thật: `Scripts/Core/StateMachine/` — thêm `PreviousState`, event `StateChanged(previous, current)`, và ném `ArgumentNullException` khi đổi sang `null`.

**Player states:**

```
Idle ⇄ Run ─► Jump ─► Fall ─► (Land) ─► Idle
  │     │      │  └─► DoubleJump ─► Fall
  │     └──────┴──► Dash (i-frames, biến mất) ─► DashBrake/Fall
  ├─► (Draw) ─► Attack1 ─► Attack2 ─► Attack3   (combo window + input buffer)
  │               └── hết combo window ─► Sheathe ─► ReturnIdle ─► Idle
  └─► HandSealEnter ⇄ HandSealHold ⇄ HandSealInput ─► GamaCast | KujiDraw ─► KujiSlash ─► Idle
                         └── hủy / ấn sai ─► HandSealExit ─► Idle
Any ─► Hurt (knockback) ─► Idle/Fall
Any ─► Dead
```

**Enemy states (ví dụ Ashigaru):** `Patrol → Chase → Telegraph (báo hiệu đòn) → Attack → Cooldown → Chase`, `Hurt`, `Dead`.

> Animator **chỉ phát animation**; logic chuyển trạng thái nằm trong code FSM. Không dùng transition logic phức tạp trong Animator Controller.

### 3.4. Observer Pattern — UI ↔ Health ↔ Stamina

Hai lớp sự kiện:

**(a) C# event cục bộ** — giữa các component trên cùng đối tượng:

```csharp
public sealed class Health : MonoBehaviour, IDamageable
{
    [SerializeField] private int _maxHealth = 5;
    private int _currentHealth;

    public event Action<int, int> HealthChanged; // (current, max)
    public event Action Died;

    public void TakeDamage(DamageInfo info)
    {
        if (_currentHealth <= 0) return;
        _currentHealth = Mathf.Max(0, _currentHealth - info.Amount);
        HealthChanged?.Invoke(_currentHealth, _maxHealth);
        if (_currentHealth == 0) Died?.Invoke();
    }
}
```

**(b) ScriptableObject Event Channel** — giao tiếp xuyên hệ thống (Player → HUD, Enemy → LevelManager):

```csharp
[CreateAssetMenu(menuName = "SecretMission/Events/Int Int Event Channel")]
public sealed class IntIntEventChannelSO : ScriptableObject
{
    public event Action<int, int> Raised;
    public void Raise(int a, int b) => Raised?.Invoke(a, b);
}
```

Ví dụ kênh: `OnPlayerHealthChanged`, `OnPlayerStaminaChanged`, `OnEnemyKilled`, `OnLevelCompleted`, `OnPlayerDied`.

**Quy tắc:** Luôn **đăng ký trong `OnEnable`** và **hủy trong `OnDisable`** để tránh memory leak / null reference.

### 3.5. Các pattern bổ trợ

| Pattern | Áp dụng cho | Lý do |
|---|---|---|
| **Strategy** | `IWinCondition` → `ReachExitCondition`, `KillAllEnemiesCondition` | Thêm loại màn mới mà không sửa `LevelManager` |
| **Object Pool** | Hiệu ứng chém, shuriken, hạt máu/bụi, số sát thương | Tránh `Instantiate/Destroy` gây GC spike |
| **Command / Input Buffer** | Combo Katana, Jump Buffer | Ghi nhận input trước vài frame cho game feel mượt |
| **ScriptableObject Data** | `PlayerStatsSO`, `EnemyDataSO`, `LevelDataSO`, `ItemDataSO` | Designer chỉnh số liệu mà không động vào code |
| **Factory** | `EnemySpawner` tạo kẻ địch theo `EnemyDataSO` | Tách việc tạo đối tượng khỏi logic màn |
| **Service Locator** (tùy chọn) | Thay Singleton khi cần mock trong test | Dễ viết Unit Test |

**Win Condition (Strategy) mẫu:**

```csharp
public interface IWinCondition
{
    event Action Completed;
    void Initialize(LevelContext context);
    void Dispose();
}

// Loại 1: Journey — Player chạm trigger ExitGate (Torii)
public sealed class ReachExitCondition : IWinCondition { /* ... */ }

// Loại 2: Purge — đếm OnEnemyKilled, mở khóa ExitGate khi = 0
public sealed class KillAllEnemiesCondition : IWinCondition { /* ... */ }
```

### 3.6. Hệ thống chiến đấu (Hitbox / Hurtbox)

- `Hitbox` (Collider2D, `isTrigger`) — bật/tắt theo **Animation Event** trong frame chém.
- `Hurtbox` — nhận va chạm, chuyển tới `IDamageable`.
- `DamageInfo` struct: `Amount`, `KnockbackDirection`, `KnockbackForce`, `Source`.
- Mỗi lần vung kiếm chỉ gây sát thương **1 lần / mục tiêu** (danh sách mục tiêu reset khi bắt đầu đòn).
- Bản thật (2.1): `Hitbox` không dùng collider trigger con mà quét `Physics2D.OverlapBox` mỗi FixedUpdate trong lúc mở — mỗi đòn có vùng chém riêng (`AttackData.HitboxOffset/Size`, lật theo hướng nhìn). `DamageInfo` có thêm `PoiseDamage`, `IsHeavy`.
- **Physics Layers:** `Player`, `Enemy`, `PlayerHitbox`, `EnemyHitbox`, `Ground`, `OneWayPlatform`, `Trap`, `Interactable`. Cấu hình Layer Collision Matrix để `PlayerHitbox` chỉ chạm `Enemy`, v.v.
- **Layer Collision Matrix 2D (chốt ở Phase 0.5)** — chỉ các cặp sau va chạm, mọi cặp khác có layer dự án đều tắt:

| Layer | Va chạm với |
|---|---|
| `Player` (6) | `Default`, `Ground`, `OneWayPlatform`, `Trap`, `Interactable`, `EnemyHitbox` |
| `Enemy` (7) | `Default`, `Ground`, `OneWayPlatform`, `PlayerHitbox` |
| `PlayerHitbox` (8) | `Enemy` |
| `EnemyHitbox` (9) | `Player` |
| `Ground` (10) / `OneWayPlatform` (11) | `Default`, `Player`, `Enemy` |
| `Trap` (12) / `Interactable` (13) | `Player` |

  `Player ↔ Enemy` và `Enemy ↔ Enemy` **không** va chạm thân (tránh đẩy/kẹt nhau); sát thương chạm do `EnemyHitbox` xử lý. `Physics2D.queriesStartInColliders = false` để Raycast ground check không trúng chính collider của Player.

### 3.7. Assembly Definitions

```
SecretMission.Core              → InputSystem (Singleton, Events, Input, Pool) Scripts/Core/
SecretMission.Gameplay          → Core, InputSystem, Cinemachine, URP    Scripts/Gameplay/ + Scripts/Data/ (asmref)
SecretMission.UI                → Core, UGUI, TextMeshPro, InputSystem   Scripts/UI/
SecretMission.Editor            → Core, Gameplay, URP (Editor only)      Scripts/Editor/
SecretMission.Tests.EditMode    → Core, Gameplay, UI, InputSystem(+TestFramework) (Editor only) Tests/EditMode/
SecretMission.Tests.PlayMode    → Core, Gameplay, UI                     Tests/PlayMode/
```

Giảm thời gian compile và ngăn phụ thuộc vòng (UI không được tham chiếu ngược Gameplay chi tiết — chỉ qua Event Channel).

- `Scripts/Data/` (class ScriptableObject) **không có asmdef riêng** — gộp vào `SecretMission.Gameplay` qua `SecretMission.Gameplay.Data.asmref`.
- Test tách 2 assembly vì EditMode phải giới hạn platform Editor còn PlayMode thì không. Cả hai có `defineConstraints: UNITY_INCLUDE_TESTS` nên không lọt vào build.
- Mỗi assembly runtime có `AssemblyInfo.cs` với `InternalsVisibleTo` cho 2 assembly test.
- Khi script mới cần package khác (vd. `Unity.2D.Animation`), thêm reference vào asmdef tương ứng **trong cùng PR**.

---

### 3.8. Lưu trữ dữ liệu (Save / Settings / Data)

Không dùng database (SQLite...). Mỗi loại dữ liệu có đúng một chỗ:

| Dữ liệu | Lưu ở đâu | Code |
|---|---|---|
| Dữ liệu tĩnh designer chỉnh (máu địch, loại màn, phần thưởng) | **ScriptableObject** (`Data/`) | `EnemyDataSO`, `LevelDataSO`, `PlayerStatsSO` |
| Tiến trình: hokora gần nhất, màn đã qua, mở khóa | **1 file JSON** `save.json` trong `Application.persistentDataPath` | `Scripts/Core/Save/` — `SaveManager` (Singleton, Bootstrap) → `SaveService` → `FileSaveStorage` |
| Cài đặt máy: âm lượng, phím đã đổi, ngôn ngữ | **PlayerPrefs** | `Scripts/Core/Settings/` — `SettingsStore`, `GameSettings` |

- File save chỉ chứa **id dạng chuỗi** (`LevelDataSO.StageId`, `Checkpoint.Id`) — không chứa số liệu cân bằng. **Không đổi** `StageId` / tên hokora sau khi phát hành.
- Ghi ngay khi tiến trình đổi (chạm hokora, qua màn), không chờ thoát game. Ghi an toàn: `.tmp` → thay file chính, bản cũ giữ làm `.bak`; file chính hỏng → tự đọc `.bak`.
- Đổi cấu trúc `SaveData` → tăng `SaveData.CurrentVersion` và thêm bước nâng cấp trong `SaveSerializer.Migrate`. Field trong `SaveData` là khóa JSON — đổi tên = mất save cũ.
- Mỗi stage có `StageProgress` (dưới `--- SYSTEMS ---`): khôi phục hokora khi vào màn, ghi save khi chạm hokora mới, `CompleteStage()` khi qua màn.
- Chưa có Unity Cloud Save; thêm sau bằng một `ISaveStorage` mới.

---

## 4. Naming Conventions & Code Style (C#)

### 4.1. Bảng quy tắc đặt tên

| Thành phần | Quy tắc | Ví dụ |
|---|---|---|
| Namespace | `PascalCase`, gốc `SecretMission` | `SecretMission.Gameplay.Player` |
| Class / Struct | `PascalCase` (danh từ) | `PlayerController`, `DamageInfo` |
| Interface | `I` + `PascalCase` | `IDamageable`, `IState`, `IWinCondition` |
| Enum | `PascalCase` (số ít), giá trị `PascalCase` | `LevelType.Journey`, `LevelType.Purge` |
| Method | `PascalCase` (động từ) | `TakeDamage()`, `PerformDash()` |
| Property | `PascalCase` | `IsGrounded`, `CurrentHealth` |
| Event / Action | `PascalCase`, thì quá khứ hoặc `On...` cho kênh SO | `HealthChanged`, `Died`, `OnEnemyKilled` |
| Field private / protected | **`_camelCase`** | `_moveSpeed`, `_rigidbody` |
| Field `[SerializeField] private` | **`_camelCase`** | `[SerializeField] private float _jumpForce;` |
| Field public (hạn chế dùng) | `PascalCase` | `MaxCombo` |
| Hằng số `const` | `PascalCase` | `const int MaxComboCount = 3;` |
| `static readonly` | `PascalCase` | `static readonly int SpeedHash = Animator.StringToHash("Speed");` |
| Biến cục bộ / tham số | `camelCase` | `moveInput`, `deltaTime` |
| Boolean | Tiền tố `is/has/can/should` | `_isDashing`, `CanDoubleJump` |
| ScriptableObject class | Hậu tố `SO` | `PlayerStatsSO`, `LevelDataSO` |

> **Quyết định của dự án:** dùng tiền tố **`_`** (gạch dưới) cho mọi field private — **không dùng `m_`**. Giữ thống nhất toàn bộ codebase.

### 4.2. Đặt tên file & asset

| Loại | Quy tắc | Ví dụ |
|---|---|---|
| Script | Trùng tên class, 1 class public / file | `PlayerController.cs` |
| Prefab | `PascalCase` | `Player.prefab`, `Enemy_Ashigaru.prefab` |
| Sprite / Sheet | `Category_Name_Action` | `Player_Ninja_Run.png`, `Prop_Chochin.png` |
| Animation Clip | `Entity_Action` | `Player_Attack1.anim`, `Ashigaru_Walk.anim` |
| Animator Controller | `Entity_AC` | `Player_AC.controller` |
| ScriptableObject asset | `Type_Name` | `EnemyData_Ashigaru.asset`, `Level_Stage01.asset` |
| Scene | `Stage_XX_TênNgắn` | `Stage_01_CastleGate.unity` |
| Audio | `SFX_` / `BGM_` / `AMB_` | `SFX_Katana_Swing01.wav`, `BGM_Stage01_Shamisen.ogg` |
| Tilemap Palette | `Palette_Theme` | `Palette_EdoCastle` |

### 4.3. Thứ tự thành phần trong class

```csharp
namespace SecretMission.Gameplay.Player
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class PlayerController : MonoBehaviour
    {
        // 1. Constants & static readonly
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        // 2. Serialized fields (nhóm bằng [Header])
        [Header("Data")]
        [SerializeField] private PlayerStatsSO _stats;

        [Header("References")]
        [SerializeField] private InputReaderSO _input;

        // 3. Private fields
        private Rigidbody2D _rigidbody;
        private StateMachine _stateMachine;

        // 4. Properties
        public bool IsGrounded { get; private set; }

        // 5. Events
        public event Action Landed;

        // 6. Unity lifecycle (Awake → OnEnable → Start → Update → FixedUpdate → OnDisable → OnDestroy)
        private void Awake() => _rigidbody = GetComponent<Rigidbody2D>();

        // 7. Public methods
        // 8. Private methods
    }
}
```

### 4.4. Quy tắc code style

- **Indent 4 spaces**, dấu ngoặc `{` xuống dòng (Allman style). Thêm `.editorconfig` ở Phase 0.
- Luôn ghi rõ access modifier (`private`, `public`...).
- Dùng `[SerializeField] private` thay vì `public` field để hiển thị trong Inspector.
- Đánh dấu `sealed` cho class không cần kế thừa.
- **Cache** mọi `GetComponent`, `Camera.main`, `Animator.StringToHash` trong `Awake`.
- Không gọi `GetComponent`, `Find`, `FindObjectOfType`, LINQ, cấp phát `new` trong `Update`.
- Vật lý trong `FixedUpdate`; đọc input & animation trong `Update`.
- Dùng `CompareTag()` thay vì `tag ==`.
- Không dùng magic number — đưa vào `ScriptableObject` hoặc `const`.
- Comment giải thích **tại sao**; dùng `/// <summary>` cho API public.
- Code (tên biến, class) viết **tiếng Anh**; comment có thể tiếng Việt.
- Debug log bọc trong `#if UNITY_EDITOR` hoặc dùng wrapper `GameLog` có thể tắt khi build.

---

## 5. GameObject & Asset Structure

### 5.1. Cấu trúc thư mục `Assets/`

```
Assets/
├── _Project/                       # Toàn bộ nội dung của SecretMission (dấu _ để nổi lên đầu)
│   ├── Art/
│   │   ├── Characters/
│   │   │   ├── Player/             # Ninja tóc trắng: sprite sheet, animation
│   │   │   └── Enemies/            # Ashigaru, Samurai, Ronin, Yokai...
│   │   ├── Environment/
│   │   │   ├── Tilesets/           # EdoCastle, BambooForest, Village, Shrine
│   │   │   ├── Props/              # Chochin, Toro, Torii, thùng sake...
│   │   │   └── Backgrounds/        # Parallax: núi Fuji, mây, trăng, rừng tre
│   │   ├── VFX/                    # Vệt chém, bụi, máu, lá rơi, hoa anh đào
│   │   └── UI/                     # Khung giấy washi, icon, font pixel
│   ├── Animations/
│   │   ├── Player/
│   │   └── Enemies/
│   ├── Audio/
│   │   ├── BGM/                    # Shamisen, shakuhachi, taiko
│   │   ├── SFX/
│   │   ├── Ambience/
│   │   └── Mixers/
│   ├── Data/                       # ScriptableObject assets
│   │   ├── Player/
│   │   ├── Enemies/
│   │   ├── Items/
│   │   ├── Levels/
│   │   └── Events/                 # Event Channel assets
│   ├── Input/                      # InputSystem_Actions (di chuyển vào đây)
│   ├── Materials/
│   ├── Prefabs/
│   │   ├── Player/
│   │   ├── Enemies/
│   │   ├── Environment/            # Gates, Platforms, Breakables
│   │   ├── Traps/                  # Makibishi, BambooTrapdoor, SwingingLog
│   │   ├── Items/                  # Sake, Onigiri, Koban
│   │   ├── VFX/
│   │   ├── UI/
│   │   └── Systems/                # Managers, LevelRoot template
│   ├── Scenes/
│   │   ├── Bootstrap.unity         # Scene khởi tạo Managers (build index 0)
│   │   ├── MainMenu.unity
│   │   ├── Stages/                 # Stage_01_..., Stage_02_...
│   │   └── _Sandbox/               # Scene thử nghiệm cá nhân (không đưa vào build)
│   ├── Scripts/
│   │   ├── Core/                   # Singleton, Events, StateMachine, Pool, Utils
│   │   ├── Gameplay/
│   │   │   ├── Player/
│   │   │   │   └── States/
│   │   │   ├── Enemies/
│   │   │   │   └── States/
│   │   │   ├── Combat/             # Health, Hitbox, Hurtbox, DamageInfo
│   │   │   ├── Items/
│   │   │   ├── Traps/
│   │   │   └── Level/              # LevelManager, WinConditions, ExitGate, Checkpoint
│   │   ├── UI/
│   │   ├── Data/                   # Định nghĩa class ScriptableObject
│   │   └── Editor/
│   ├── Settings/                   # URP 2D Renderer, Volume Profiles
│   └── Tests/
│       ├── EditMode/
│       └── PlayMode/
├── Plugins/                        # Thư viện bên thứ 3
└── ThirdParty/                     # Asset Store packs (giữ nguyên, không sửa trực tiếp)
```

> Thư mục mẫu `Assets/TutorialInfo/`, `Assets/Readme.asset`, `Assets/Scenes/SampleScene.unity` sẽ được **xóa** ở Phase 0.

### 5.2. Hierarchy chuẩn của một Stage (Edo)

Dùng GameObject rỗng làm **separator** (`--- TÊN ---`, Transform reset về 0, không có component).

```
Stage_01_CastleGate
├── --- SYSTEMS ---
│   ├── LevelManager            (LevelDataSO: Type = Journey/Purge)
│   ├── CameraRig
│   │   ├── Main Camera         (Pixel Perfect Camera, CinemachineBrain)
│   │   └── CM_FollowPlayer     (Cinemachine + Confiner2D)
│   ├── EventSystem
│   └── GlobalLight2D
├── --- ENVIRONMENT ---
│   ├── Grid
│   │   ├── Tilemap_Background      (Sorting: Background)
│   │   ├── Tilemap_Ground          (Collider: TilemapCollider2D + Composite)
│   │   ├── Tilemap_OneWayPlatform  (Platform Effector 2D)
│   │   └── Tilemap_Foreground      (Sorting: Foreground)
│   ├── Parallax
│   │   ├── BG_Sky_Moon
│   │   ├── BG_Mountains
│   │   └── BG_CastleSilhouette
│   ├── Props
│   │   ├── Chochin_01 (Light2D)
│   │   └── Toro_01
│   └── Bounds                  (CameraConfiner, KillZone)
├── --- ENTITIES ---
│   ├── PlayerSpawn             (điểm A)
│   ├── Player                  (Prefab, spawn tại PlayerSpawn)
│   ├── Enemies
│   │   ├── Enemy_Ashigaru_01
│   │   └── Enemy_Samurai_01
│   ├── Traps
│   │   ├── Trap_Makibishi_01
│   │   └── Trap_BambooTrapdoor_01
│   ├── Items
│   │   ├── Item_Onigiri_01
│   │   └── Item_Sake_01
│   ├── Checkpoints
│   │   └── Checkpoint_Hokora_01
│   └── ExitGate_Torii          (điểm B; khóa ở màn Purge)
├── --- UI ---
│   ├── HUD_Canvas              (HP, Stamina, Combo)
│   ├── PauseMenu_Canvas
│   └── StageResult_Canvas
└── --- AUDIO ---
    ├── BGM_Source
    └── Ambience_Source         (gió, côn trùng, tiếng chuông đền)
```

### 5.3. Sorting Layers (từ sau ra trước)

`Background` → `Midground` → `Props` → `Enemies` → `Player` → `VFX` → `Foreground` → `UI`

### 5.4. Tiêu chuẩn Pixel Art

| Thiết lập | Giá trị |
|---|---|
| Pixels Per Unit | **16** cho Player/tileset hiện tại; **48** cho Ashigaru chi tiết (ngoại lệ giữ tỷ lệ world) |
| Filter Mode | `Point (no filter)` |
| Compression | `None` |
| Sprite Mode | `Multiple` cho sprite sheet |
| Pivot | `Bottom Center` cho nhân vật, đối tượng đứng |
| Reference Resolution | `480 × 270` (đề xuất, scale ×4 lên 1920×1080) |
| Sprite Atlas | Gộp theo nhóm: `Atlas_Player`, `Atlas_Enemies`, `Atlas_EdoCastle`, `Atlas_UI` |

---

## 6. Development Roadmap

Ký hiệu trạng thái: ⬜ Chưa làm · 🟨 Đang làm · ✅ Hoàn thành

### Phase 0 — Project Setup & Foundation *(~1 tuần)*

| # | Nhiệm vụ | Branch gợi ý | Trạng thái |
|---|---|---|---|
| 0.1 | Thiết lập Git Flow (`main`, `develop`), `.gitignore`, `.gitattributes`, Git LFS | `chore/git-setup` | ✅ |
| 0.2 | Xóa template mẫu (TutorialInfo, SampleScene), dựng cấu trúc `Assets/_Project/` | `chore/folder-structure` | ✅ |
| 0.3 | Cài package 2D: `2d.sprite`, `2d.animation`, `2d.tilemap.extras`, `2d.aseprite` (nếu dùng), `cinemachine` | `chore/2d-packages` | ✅ |
| 0.4 | Chuyển URP sang **2D Renderer**, cấu hình Pixel Perfect Camera, PPU = 16 | `chore/urp-2d-renderer` | ✅ |
| 0.5 | Thiết lập Physics Layers, Sorting Layers, Layer Collision Matrix | `chore/layers` | ✅ |
| 0.6 | Tạo Assembly Definitions, `.editorconfig` | `chore/asmdef` | ✅ |
| 0.7 | Core: `Singleton<T>`, `StateMachine`, Event Channel SO, scene `Bootstrap` | `feature/core-framework` | ✅ |

> 🛠 **Công cụ 0.2 + 0.4:** menu **SecretMission ▸ Setup ▸ Run Phase 0 (0.2 + 0.4)** (`Assets/_Project/Scripts/Editor/Setup/Phase0ProjectSetup.cs`). Texture trong `Assets/_Project/Art/` tự áp chuẩn pixel art khi import lần đầu (`Scripts/Editor/Import/PixelArtTextureImporter.cs`).
>
> 🛠 **Công cụ 0.3:** menu **SecretMission ▸ Setup ▸ Install 2D Packages (0.3)** (`Assets/_Project/Scripts/Editor/Setup/Phase0PackageInstaller.cs`) — cài `2d.sprite`, `2d.animation`, `2d.tilemap`, `2d.tilemap.extras`, `2d.aseprite`, `cinemachine` qua Package Manager API (không sửa tay `manifest.json`).
>
> 🛠 **Công cụ 0.5:** menu **SecretMission ▸ Setup ▸ Setup Layers (0.5)** (`Assets/_Project/Scripts/Editor/Setup/Phase0LayerSetup.cs`). Tên & index layer nằm trong `Assets/_Project/Scripts/Core/GameLayers.cs` — code gameplay dùng `GameLayers.*` thay vì chuỗi/số cứng.
>
> 🧪 **Test 0.5 + 0.6:** `Tests/EditMode/GameLayersTests.cs` (tên/index layer, thứ tự sorting) và `Tests/PlayMode/CollisionMatrixTests.cs` (Layer Collision Matrix). Chạy qua **Window ▸ General ▸ Test Runner**. Quy ước code được ép bằng `.editorconfig` ở thư mục gốc.
>
> 🛠 **Công cụ 0.7:** menu **SecretMission ▸ Setup ▸ Setup Bootstrap (0.7)** (`Assets/_Project/Scripts/Editor/Setup/Phase0CoreSetup.cs`) — tạo `Scenes/Bootstrap.unity` (BootstrapLoader → load `MainMenu`) và `Scenes/MainMenu.unity` (placeholder), đặt Build Settings = [0] Bootstrap, [1] MainMenu. Manager Singleton sau này đặt dưới `--- SYSTEMS ---` của Bootstrap. Log dùng `GameLog` (`Scripts/Core/Logging/`) thay cho `Debug.Log`. **Bấm Play ở bất kỳ scene nào cũng bắt đầu từ Bootstrap → MainMenu** (`Scripts/Editor/Setup/FirstScreenSetup.cs`, đặt `playModeStartScene`); muốn chơi thử thẳng scene đang mở thì bỏ tick **SecretMission ▸ Play From Main Menu**. Build Profiles luôn giữ [0] Bootstrap, [1] MainMenu ở đầu.

**✔ Definition of Done:** Mở project không lỗi, `Bootstrap` → load scene trống thành công.

### Phase 1 — Core Mechanics: Player *(~2 tuần)*

| # | Nhiệm vụ | Branch gợi ý | Trạng thái |
|---|---|---|---|
| 1.1 | Input Reader (Input System → `InputReaderSO`) | `feature/input-reader` | ✅ |
| 1.2 | Di chuyển trái/phải + ground check | `feature/player-controller` | ✅ |
| 1.3 | Jump, Double Jump, Coyote Time, Jump Buffer, variable height | `feature/player-jump` | ✅ |
| 1.4 | Dash/Roll với i-frames, cooldown | `feature/player-dash` | ✅ |
| 1.5 | Player FSM hoàn chỉnh + Animator (sprite placeholder) | `feature/player-fsm` | ⬜ |
| 1.6 | Camera follow (Cinemachine) + Confiner | `feature/camera-follow` | 🟨 |
| 1.7 | Greybox test level | `level/greybox-movement` | ⬜ |
| 1.8 | Bám mép đá (Ledge Grab / Hang / Climb) + animation | `feature/player-ledge-grab` | 🟨 |
| 1.9 | Xuống + Nhảy thả xuyên ván một chiều | `feature/player-drop-through` | 🟨 |

> 🎮 **Input (1.1):** `Assets/_Project/Input/InputReader_Main.asset` (`Scripts/Core/Input/InputReaderSO.cs`) là điểm đọc input **duy nhất** — Player/UI tham chiếu asset này và đăng ký event (`JumpPressed`, `DashPressed`...), không đọc `InputAction` trực tiếp. Gọi `EnableGameplayInput()` / `EnableUIInput()` để chuyển map (chỉ một map bật tại một thời điểm).
>
> | Action | Bàn phím | Gamepad |
> |---|---|---|
> | Move | WASD / Mũi tên | Left Stick / D-pad |
> | Jump | Space | South (A) |
> | Attack | J / Chuột trái | West (X) |
> | Dash | Left Shift / L | East (B) / RB |
> | Interact (giữ) | F | North (Y) |
> | Ninjutsu (kết ấn / hủy) | I | LB |
> | Pause | Esc | Start |
> | UI Cancel | Esc | East (B) |
>
> 🏃 **Di chuyển (1.2):** `Scripts/Gameplay/Player/PlayerController.cs` (trên root `Player.prefab`) — đọc `InputReaderSO.Move` trong Update, đặt `Rigidbody2D.linearVelocity.x` trong FixedUpdate qua `HorizontalMotion` (gia tốc / giảm tốc / quay đầu riêng cho mặt đất & trên không). Ground check = `BoxCast` xuống dưới collider trên `GameLayers.GroundMask`, bắn event `Landed`. Mọi số liệu ở `Data/Player/PlayerStats_Ninja.asset` (`PlayerStatsSO`); collider dùng `Materials/PhysicsMaterial2D_NoFriction` để không dính tường. Gắn/nối lại bằng menu **SecretMission ▸ Setup ▸ Setup Player Controller (1.2)**. Animation Idle/Run/Jump/Fall tạm chọn trong controller — sẽ chuyển sang FSM ở 1.5.
>
> 🦘 **Nhảy (1.3):** cũng trong `PlayerController` — `JumpPressed` chỉ ghi buffer, FixedUpdate quyết định nhảy qua `JumpTracker` (Coyote Time, Jump Buffer, số lượt nhảy trên không) rồi đặt `linearVelocity.y`. Designer chỉnh **độ cao + thời gian lên đỉnh** trong `PlayerStatsSO`; `JumpPhysics` quy ra trọng lực (g = 2h/t²) và áp qua `Rigidbody2D.gravityScale` mỗi bước (nên `gravityScale` trên prefab bị ghi đè lúc chạy). Nhả nút sớm khi đang lên → nhân trọng lực `JumpCutGravityMultiplier`; khi rơi → `FallGravityMultiplier`, chặn ở `MaxFallSpeed`. Event `Jumped(JumpKind)` cho SFX/VFX.
>
> 💨 **Dash (1.4):** cũng trong `PlayerController` — `DashPressed` chỉ ghi buffer, FixedUpdate hỏi `DashTracker` (thời gian lướt, i-frames, cooldown, Dash Buffer, số lượt Dash trên không — hồi khi chạm đất). Trong pha lướt: vận tốc ngang cố định `DashSpeed`, `gravityScale = 0`, `vy = 0`; không bấm hướng thì lướt theo hướng đang quay mặt. Hết pha lướt → kẹp vận tốc ngang về `MaxRunSpeed × DashExitSpeedRatio`, cooldown bắt đầu đếm. **Nhảy hủy Dash** (dash-jump), i-frames vẫn chạy hết `DashInvulnerabilityTime` (đếm từ lúc bắt đầu lướt, độc lập với thời gian lướt). `PlayerController.IsInvulnerable` là cờ i-frames — Hurtbox ở 2.1 phải kiểm tra cờ này; event `DashStarted` / `DashEnded` cho SFX, afterimage và trừ Stamina ở 2.4.
>
> 🧗 **Bám mép (1.8):** cũng trong `PlayerController` — đang rơi + giữ hướng vào tường, nếu trước mặt là tường **địa hình rắn** (`GameLayers.SolidGroundMask`, ván một chiều không bám được) có mặt trên ngang tầm tay (± `LedgeGrabWindow`) và chỗ treo còn trống thì chộp mép: tắt trọng lực, đặt collider sát tường (`LedgeGeometry.HangPosition`), phát `LedgeGrab` → `LedgeHang`. Khi treo: **Lên** = leo (`LedgeClimb`, hết clip mới dời collider lên mặt mép — `LedgeGeometry.ClimbPosition`; chỉ leo khi trên mép đủ chỗ đứng), **Nhảy** = bật lên như nhảy từ đất, **Xuống** hoặc **hướng ra xa tường** = buông (chờ `LedgeRegrabCooldown` mới bám lại). Treo được tính như đứng đất: hồi Double Jump & Dash trên không; Dash/Attack bị bỏ qua. Số pixel tay bám (125 px trên chân, đo trên LedgeHang redesign) và chỗ đứng sau khi leo (54 px qua điểm bám) nằm trong `LedgeGeometry` (43 PPU) — vẽ lại art / đổi PPU thì đổi cả ở đó. Event `LedgeGrabbed` / `LedgeClimbed`. Nếu `Player_AC` thiếu state (quên chạy menu 5.1 sau khi thêm animation), `PlayerAnimator` cảnh báo một lần lúc Awake và coi clip đó là đã xong, nên logic chờ clip (leo mép, combo) không bị kẹt.
>
> 🪵 **Thả xuyên ván (1.9):** đứng trên ván một chiều (layer `OneWayPlatform`, `PlatformEffector2D`) mà bấm **Xuống + Nhảy** thì không nhảy — `Physics2D.IgnoreCollision` với ván, đẩy rơi `DropThroughSpeed`, ground check bỏ qua ván đó. Bật lại va chạm khi đã qua `DropThroughTime` **và** thân không còn chồng lên ván. Lần bấm Jump bị tiêu (không nhảy Coyote), Double Jump vẫn còn. Đứng chồng cả sàn rắn lẫn ván thì là nhảy thường. Event `DroppedThrough`.

**✔ DoD:** Di chuyển "đã tay" trên level greybox; mọi thông số chỉnh qua `PlayerStatsSO`.

### Phase 2 — Combat System *(~2 tuần)*

| # | Nhiệm vụ | Branch gợi ý | Trạng thái |
|---|---|---|---|
| 2.1 | `Health`, `IDamageable`, `Hitbox`/`Hurtbox`, `DamageInfo` | `feature/combat-core` | ✅ |
| 2.2 | Katana Combo 5 đòn + input buffer + combo window (animation + Animation Event + lướt/i-frames đòn 5 + Hitbox 2.1) | `feature/katana-combo-system` | ✅ |
| 2.3 | Hit-Stop, Knockback, Camera Shake, flash trắng khi trúng đòn + bù nhìn rơm tập kiếm | `feature/combat-feel` | ✅ |
| 2.4 | Stamina (tiêu hao khi Dash) | `feature/player-stamina` | ✅ |
| 2.5 | Player Hurt / Death / Respawn tại Checkpoint | `feature/player-death-respawn` | ✅ |

> ⚔️ **Combo (2.2):** `Scripts/Gameplay/Player/ComboTracker.cs` (thuần C#, test ở `Tests/EditMode/ComboTrackerTests.cs`) + `PlayerController`. Chuỗi **3 đòn** `Attack1 → Attack3` (art redesign; kiếm trong vỏ thì phát `Draw` trước đòn 1, dừng combo thì `Sheathe → ReturnIdle`); số liệu từng đòn ở `PlayerStats_Ninja.asset` ▸ *Combo Steps* (`KatanaAttackStep`: `ComboWindow`, `LungeSpeed`, `IsInvulnerableDuringLunge` — art mới không có root motion nên `LungeSpeed` = 0; bớt phần tử = combo ngắn hơn), nhát quét cuối của đòn 3 (`HitboxOpen(4)`) dùng *Combo Finisher*. **Combo 5 đòn "Gekka" cũ đã bỏ** — mất luôn cú nhảy tăng tốc từ đoạn lướt đòn 5. Bấm Attack khi đang chém → nối đòn kế ngay khi clip phát event `ComboWindowOpen` (hoặc khi clip xong); hết clip còn `ComboWindow` (s) của đòn đó để nối (đứng yên thì giữ thế chūdan), quá hạn ⇒ `Sheathe` ⇒ `Idle`; xong đòn cuối thì bỏ input bấm dồn. Event `LungeStart → LungeEnd` (nếu clip có) lướt tới với `LungeSpeed` rồi **dừng hẳn** vận tốc ngang. Trên mặt đất mỗi đòn còn bước tới `AttackStepSpeed` và khóa input ngang. Nhảy / Dash cắt ngang combo. Chưa có Hitbox/sát thương (chờ 2.1).

> 🌀 **Nhẫn thuật + Ki (5.1):** `PlayerController.Ninjutsu.cs` (partial) + `HandSealTracker` / `SealResolver` / `KiGauge` (thuần C#, `Tests/EditMode/NinjutsuTests.cs`). Phím **Ninjutsu** (I / LB, action `Ninjutsu` — Interact ở F) khi đứng đất → thế kết ấn (khóa di chuyển; kiếm đang trên tay thì chỉ chờ `Sheathe`, bỏ `ReturnIdle`), **giữ thế** tới khi bấm lại Ninjutsu hoặc thi triển; mỗi lần bấm hướng = một ấn (FIFO). Khớp chuỗi `PlayerStatsSO` ▸ *Gama* (↓↑↓, 1/2 thanh Ki) / *Kuji* (↑↓←→, 2/3 thanh) → thi triển; ấn sai hoặc thiếu Ki → chuỗi xóa về đầu, vẫn giữ thế. Ki chỉ bị trừ ở event `NinjutsuRelease` (bị ngắt trước đó thì không mất). Gama: `SpriteSequence` (`Jutsu_Gama`) cue lúc cóc chạm đất → `Hitbox.Strike` một lần. Kuji: `KujiCutWave` (`Gameplay/Combat/`, `Jutsu_Kuji`) bay xuyên địa hình, trúng mỗi địch một lần, `AttackData.BreaksGuard` → `CombatVitals` bỏ qua thế thủ và đánh ngã. Ki đầy đầu màn, +1/10 trần (`KiPerHitRatio`) mỗi nhát Katana trúng, hồi liên tục gần hokora (`ShrineKiRegenRatio` / `ShrineKiRegenRadius`, `Checkpoint.AnyWithin`). Kênh HUD `OnPlayerKiChanged` (IntInt), `OnPlayerSealsChanged` (String: `"v ^"`, `"+"` = đang ở thế chưa có ấn, rỗng = ẩn). Chưa có art Utsusemi nên không làm.
>
> ⚔️ **Combat (2.1):** `Scripts/Gameplay/Combat/` — `Health` (bọc `CombatVitals`: máu + **thanh tỉnh táo / poise** + i-frames sau khi bị đánh), `Hurtbox` (trên collider thân), `Hitbox` (quét `OverlapBox` theo `AttackData` của đòn trong lúc HitboxOpen → HitboxClose, mỗi mục tiêu trúng 1 lần / lần mở). Chỉ số: `CombatStats` trong `PlayerStatsSO.Combat` / `EnemyDataSO.Combat`, đòn trong `KatanaAttackStep.Hit`, `PlayerStatsSO.ComboFinisher`, `EnemyDataSO.Attack`; giá trị gốc ở `Data/CombatDefaults.cs` (Ninja **100 HP, poise 0**; địch thường 60 HP, poise 30).
>
> **Luật poise:** đòn trúng luôn trừ máu. Còn poise → đối tượng làm tiếp động tác (`HitReaction.Absorbed`). Poise cạn → ngắt động tác: `Staggered` (Hurt/HurtLight) hoặc `Knockdown` nếu đòn `IsHeavy` (HurtHeavy), có đẩy lùi, poise hồi đầy. Poise 0 = đòn nào cũng ngắt (Ninja — bù bằng `HurtInvulnerabilityTime`). Controller tự gắn `Health`/`Hurtbox`/`Hitbox` nếu prefab thiếu; menu **SecretMission ▸ Setup ▸ Setup Combat (2.1)** lưu chúng vào prefab.
>
> 💥 **Cảm giác đòn (2.3):** số liệu ở `PlayerStats_Ninja.asset` ▸ *Hit Feel*.
> - **Hit-Stop:** `HitStopManager` (`Scripts/Core/Timing/`, Singleton — bấm Play thẳng từ Stage thì `GetOrCreate()` tự tạo) hạ `Time.timeScale` vài chục ms rồi trả lại; nhiều yêu cầu chồng nhau lấy **thời gian dài nhất**, không cộng dồn (`HitStopTimer`, test EditMode). Mọi nguồn khựng phải đi qua manager này — **không** tự gán `Time.timeScale` ở chỗ khác (Pause Menu sau này gọi `HitStopManager.Cancel()` trước khi dừng game).
> - **Rung camera:** `PlayerCombatFeedback` (root Player) phát `CinemachineImpulseSource` khi Katana trúng (`Hitbox.Hit`: thường / ngã khuỵu / kết liễu mạnh dần, rung theo hướng chém) và khi Ninja bị đánh (`Health.Damaged`). `CM_FollowPlayer` cần `CinemachineImpulseListener` — menu 1.6 gắn, scene cũ thiếu thì tự gắn lúc chạy. Rung bỏ qua timeScale nên vẫn chạy trong lúc Hit-Stop.
> - **Flash trắng:** `HitFlash` (root Player / Enemy, tự gắn nếu thiếu) đổi SpriteRenderer sang shader `SecretMission/Sprite Hit Flash` (`Materials/Shaders/Sprite_HitFlash.shader` — vẽ bóng sprite một màu, có lật flipX) trong `_flashTime` giây thời gian thật, mỗi lần nhận đòn kể cả khi poise "nuốt" đòn. Chạy lại **Setup Combat (2.1)** để prefab giữ tham chiếu shader — nếu không, shader có thể bị loại khỏi bản build.
> - **Knockback:** đã có từ 2.1 (`DamageInfo.KnockbackVelocity`).
> - **Bù nhìn rơm (wara-ningyō):** menu **SecretMission ▸ Setup ▸ Add Training Dummy To Scene (2.3)** đặt `TrainingDummy_WaraNingyo` cách `PlayerSpawn` 5 unit (layer Enemy, `TrainingDummy` + Health/Hurtbox/HitFlash). Không bao giờ ngã (hết máu hồi đầy), lắc quanh chân cọc khi trúng, in sát thương từng nhát ra Console (`_logHits`). Sprite `Art/Environment/Props/Prop_WaraNingyo.png` (24×40, pivot chân) sinh bởi `python3 Tools/ArtGen/edo_props.py`.
>
> 🍵 **Stamina (2.4):** `StaminaMeter` (thuần C#, test EditMode) trong `PlayerController`; số liệu `PlayerStatsSO` ▸ *Stamina* (`MaxStamina`, `DashStaminaCost`, `StaminaRegenDelay`, `StaminaRegenRate`). Dash chỉ bắt đầu khi đủ thể lực (`DashTracker.TryStart(..., canAfford)`) — thiếu thì lần bấm vẫn nằm trong Dash Buffer, hồi kịp thì vẫn lướt. HUD nghe event `PlayerController.StaminaChanged` hoặc gán kênh `OnPlayerStaminaChanged` (`IntIntEventChannelSO`) vào field *Stamina Changed Channel*. Trà xanh / dango (4.5) gọi `PlayerController.RestoreStamina()`.
>
> ⛩ **Tử trận & hồi sinh (2.5):** Ninja hết máu → `Died` → `StageRespawner` chờ `PlayerStatsSO.RespawnDelay` (thời gian thật) → dời về hokora gần nhất (hoặc `PlayerSpawn`) → `PlayerController.Revive()`: đầy máu + thể lực, xóa trạng thái, bất tử `RespawnInvulnerabilityTime`. `StageRespawner.Respawn()` tự báo Cinemachine (`OnTargetObjectWarped`) nên camera nhảy thẳng tới chỗ mới — dùng chung cho rơi hố (`KillZone`) và khôi phục save (`StageProgress`). Field `_player` của `StageRespawner` do menu Build Stage 01 gán; để trống thì tự tìm `PlayerController` trong scene. Kẻ địch **chưa** reset khi hồi sinh (để Phase 4 quyết). Số mạng + Game Over: xem 6.3.

**✔ DoD:** Có thể chém hình nộm (training dummy — bù nhìn rơm Edo) với cảm giác lực rõ ràng. *(Đủ code + menu đặt bù nhìn; chờ chơi thử trong Unity để chỉnh số Hit Feel.)*

### Phase 3 — Enemies & AI *(~2–3 tuần)*

| # | Nhiệm vụ | Branch gợi ý | Trạng thái |
|---|---|---|---|
| 3.1 | Enemy base + FSM + `EnemyDataSO` | `feature/enemy-base` | ✅ |
| 3.2 | **Ashigaru** (lính giáo — tuần tra, đâm thẳng) | `feature/enemy-ashigaru-ai` | ✅ |
| 3.3 | **Samurai** (đỡ đòn, chém mạnh có báo hiệu) | `feature/enemy-samurai-ai` | 🟨 |
| 3.4 | **Ninja đối thủ** (ném shuriken tầm xa) + Object Pool | `feature/enemy-ninja-ranged` | 🟨 |
| 3.5 | Spawner + Factory | `feature/enemy-spawner` | ✅ |

**✔ DoD:** 3 loại địch có hành vi khác biệt, đọc được ý đồ (telegraph rõ ràng).

> 👁 **Enemy AI chung (3.1) — dùng cho Ashigaru (3.2):** `Scripts/Gameplay/Enemies/EnemyController.cs` (root prefab) + `EnemyAnimator` / `EnemyAnimationEvents` (con `Visual`) + state `Enemies/States/Enemy*State.cs`. Script **không gắn tên loại địch**: loại cận chiến mới = prefab mới + `EnemyData_<Tên>.asset` + Animator Controller có đủ state của `EnemyAnimation` (Idle, Walk, Chase, Turn, Telegraph, **Attack**, Recover, HurtLight, HurtHeavy, Death). Clip art có thể đặt tên riêng (Ashigaru: `Thrust` → state `Attack`, map trong `AshigaruArtSetup`). Đòn nhiều nhịp: `HitboxOpen(id)` lấy số liệu qua `EnemyDataSO.GetAttack(id)` (1 = `Attack`, 2+ = *Extra Attacks*). FSM: **Patrol** (Walk qua lại ±`PatrolDistance` quanh điểm đặt, nghỉ Idle ở hai đầu) → **Turn** (lật hướng sau khi clip Turn xong) → **Chase** (thấy Ninja) → **Attack** (Telegraph → Attack → Recover; `HitboxOpen` mở `Hitbox` 2.1 nên đòn gây sát thương thật). Tầm nhìn = nón từ mắt (`VisionCone`, `EyeOffset` tự lật theo hướng) + Linecast chỉ bị layer `Ground` che; khi đã báo động thì cảnh giác 360° trong tầm nhìn. Dừng ở tường / mép vực, bỏ cuộc khi mất dấu `LoseSightTime` giây; tới giới hạn `MaxChaseDistance` thì đứng canh ở mép (vẫn ra đòn nếu người chơi vào tầm), mất dấu ở phía ngoài giới hạn mới về tuần tra. Chỉ số trong `Data/Enemies/Yari/EnemyData_Ashigaru.asset` (`EnemyDataSO`). Nón nhìn vẽ bằng Gizmo (vàng = tuần tra, đỏ = truy đuổi). Bị đánh: poise cạn → **Hurt** (HurtLight / HurtHeavy, đẩy lùi), hết máu → **Death** (event `Died`).

> 🛡 **Samurai — thủ thế (3.3):** bật bằng số liệu, không có script riêng: `EnemyDataSO` ▸ *Guard (Samurai)* `_canGuard = true`. Trong Chase, nếu Ninja ở phía trước trong `GuardRange` và **đang vung kiếm** (`PlayerController.IsAttacking`) hoặc mình đang chờ hồi đòn → state **Guard** (`EnemyGuardState`, phát clip Telegraph làm thế thủ — chưa có clip Guard riêng), giữ tối đa `GuardHoldTime`, rời thế thì nghỉ `GuardCooldown`. Đòn vào **mặt trước** lúc thủ → `HitReaction.Blocked` (`Health.SetGuard` → `CombatVitals` với `GuardModifier`): sát thương × `GuardDamageMultiplier`, poise × `GuardPoiseMultiplier`, không flash trắng, Ninja bật lùi `PlayerStatsSO.BlockedRecoilSpeed`. Đỡ đủ `CounterAfterBlocks` đòn → **phản đòn** ngay (vào thẳng Attack, bỏ Telegraph). Đỡ tới cạn poise → vỡ thế, luôn **Knockdown**. Đòn nặng dễ đọc: `TelegraphHoldTime` giữ thế báo hiệu thêm trước khi chém (dùng được cho mọi loại địch). `EnemyData_Samurai.asset` đã bật `_canGuard` (Phase 5). Test: `Tests/EditMode/GuardTests.cs`.
>
> 🌟 **Ninja đối thủ — shuriken (3.4):** `EnemyDataSO` ▸ *Ranged*: gán `_projectilePrefab` là bật đòn tầm xa (`HasRangedAttack`). Chase: Ninja ở phía trước trong [`RangedMinRange`, `RangedMaxRange`] và hết hồi đòn → Attack ở **chế độ ném**: event `HitboxOpen` của clip Attack bắn đạn thay vì mở Hitbox (clip thiếu event thì ném lúc hết clip); khi đuổi thì đứng lại ở `RangedPreferredDistance`, Ninja áp sát thì vẫn đánh cận chiến bằng `Attack`. Đạn: `Gameplay/Combat/Projectile.cs` (không Rigidbody — CircleCast mỗi bước vật lý, trúng địa hình rắn thì mất, xoay theo nấc 45°, **Dash i-frames bay xuyên**) sinh qua `ProjectileLauncher` (Object Pool `UnityEngine.Pool`, tự gắn khi có prefab đạn). Prefab: menu **SecretMission ▸ Setup ▸ Build Shuriken Projectile (3.4)** → `Prefabs/Projectiles/Projectile_Shuriken.prefab` (layer EnemyHitbox), sprite 12×12 `Art/VFX/Projectile_Shuriken.png` sinh bởi `python3 Tools/ArtGen/edo_projectiles.py`. Còn thiếu: sprite + animation thân Ninja đối thủ.
>
> 🏯 **Spawner + Factory (3.5):** `Gameplay/Enemies/Spawning/` — `EnemyFactory.Create(EnemyDataSO, vị trí, hướng, cha)` sinh từ `EnemyDataSO.Prefab` (mục *Spawning* — **phải gán** cho mỗi loại địch muốn spawn). `EnemySpawner`: danh sách đợt (`SpawnWave` = các `SpawnEntry` loại địch × số lượng + `DelayBefore`), điểm sinh xoay vòng, sinh cách nhau `_spawnInterval`; hạ hết đợt này mới sang đợt sau. Kích hoạt `OnStart` / `OnPlayerEnter` (collider isTrigger trên spawner, layer `Interactable`) / `Manual` (`Activate()`). `_alertOnSpawn` → địch sinh ra truy đuổi ngay (`EnemyController.AlertTo`). Event `WaveStarted`, `EnemySpawned`, `EnemyKilled`, `Cleared` + kênh SO tùy chọn `_enemyKilledChannel` / `_clearedChannel` (cho màn Purge 4.3). Đếm tiến trình: `WaveProgress` (thuần C#, `Tests/EditMode/WaveProgressTests.cs`).
>
> ⚠️ Code Phase 3.3–3.5 **chưa compile / chơi thử trong Unity** — cần mở Editor kiểm tra (xem PR).

### Phase 4 — Level Systems & Win Conditions *(~2 tuần)*

| # | Nhiệm vụ | Branch gợi ý | Trạng thái |
|---|---|---|---|
| 4.1 | `LevelManager` + `LevelDataSO` + `IWinCondition` | `feature/level-manager` | ✅ |
| 4.2 | **Loại 1 — Journey:** `ReachExitCondition` + Cổng Torii | `feature/level-journey-win-condition` | ✅ |
| 4.3 | **Loại 2 — Purge:** `KillAllEnemiesCondition` + cổng khóa/mở | `feature/level-purge-win-condition` | ✅ |
| 4.4 | Bẫy: Makibishi, cửa sập tre, khúc gỗ lắc | `feature/traps` | ✅ |
| 4.5 | Vật phẩm: Onigiri, Sake, Koban | `feature/items-pickups` | ✅ |
| 4.6 | Checkpoint (Hokora), Scene Loader + màn hình chuyển cảnh | `feature/checkpoint-scene-loader` | 🟨 |

**✔ DoD:** Chơi trọn vẹn 1 màn Journey + 1 màn Purge từ đầu đến khi qua màn.

> 🏁 **LevelManager + điều kiện thắng (4.1–4.3):** `Scripts/Gameplay/Level/LevelManager.cs` (dưới `--- SYSTEMS ---`, **không** Singleton) đọc `LevelDataSO.LevelType` → `WinConditionFactory` tạo `IWinCondition` (`Level/WinConditions/`) với `LevelContext` (cổng ra + mọi `EnemyController` + `EnemySpawner` trong scene, gom ở `Start`). **Journey** — `ReachExitCondition`: cổng mở sẵn, **đứng trong cổng bấm Lên** (W / mũi tên Lên / cần analog / D-pad — action Move; phải là lần bấm mới) là qua màn. **Purge** — `KillAllEnemiesCondition`: khóa cổng (hiện bùa niêm phong), đếm địch đặt sẵn + địch spawner sinh ra (`PurgeTally`, test EditMode; spawner chưa xong đợt cuối vẫn tính là còn địch) → sạch địch thì mở cổng → đứng trong cổng bấm Lên là qua màn; tiến độ (còn lại, tổng) qua `LevelManager.ObjectiveProgressChanged` / kênh `IntIntEventChannelSO` cho HUD 6.1. Qua màn: chuyển input sang map UI, `StageProgress.CompleteStage()` (ghi save), event `LevelCompleted` + kênh `VoidEventChannelSO`, rồi nếu `LevelDataSO.NextLevel` có scene thì tải sau `_nextLevelDelay` giây (thời gian thật). Cổng: `ExitGate` (trigger layer Interactable, `Lock()` / `Unlock()`, con `Seal` = `Art/Environment/Props/Prop_GateSeal.png`; đọc `InputReaderSO.Move.y` — builder gán `_input`, scene cũ thì `LevelManager` gán giúp). Builder ép `TilemapCollider2D` + `CompositeCollider2D` dựng hình va chạm trước khi lưu scene (scene mới lưu composite rỗng → rơi xuyên đất). Menu **Build Stage 01** tự gắn `ExitGate` vào `ExitGate_SecretPassage` và tạo `LevelManager`. Test: `Tests/EditMode/LevelRulesTests.cs`. Màn Purge đầu tiên: Stage 02 (`Level_Stage02.asset`, 5.5); `Build Stage 02` đặt cổng `ExitGate_Torii`.
>
> 🪤 **Bẫy (4.4):** `Scripts/Gameplay/Traps/`, số liệu `TrapDataSO` (`Data/Traps/TrapData_<Tên>.asset`). Sát thương bẫy đi qua `TrapDamage.TryHitPlayer` → `Hurtbox` của Ninja (Hurt i-frames chặn trúng liên tục, **Dash i-frames lướt qua an toàn**). **Makibishi** (`MakibishiTrap`, trigger layer Trap) — chạm là bị đâm, hất lên + lùi ra xa. **Cửa sập tre** (`BambooTrapdoor`, sàn rắn layer Ground) — Ninja/địch đứng lên → rung `TrapdoorShakeTime` → sập (tắt collider, ván quay quanh bản lề) → đóng lại sau `TrapdoorOpenTime` khi ô cửa trống; logic `TrapdoorCycle` (test EditMode); tự nó không gây sát thương, đặt trên hố chông / hào. **Khúc gỗ lắc** (`SwingingLog`, Rigidbody2D kinematic ở điểm treo, collider gỗ trigger layer Trap) — con lắc `PendulumMotion` (`SwingAmplitude`, `SwingPeriod`, lệch pha `_phase`), hất Ninja theo hướng đang lắc. Test: `Tests/EditMode/TrapLogicTests.cs`.
>
> 🍙 **Vật phẩm (4.5):** `Scripts/Gameplay/Items/Pickup.cs` (trigger layer Interactable) + `ItemDataSO` (`Data/Items/ItemData_<Tên>.asset`: `HealAmount`, `StaminaAmount`, `CoinValue`, `SkipWhenFull`). Onigiri +25 máu, Sake +50 máu, Koban +10 mon. Đồ hồi phục nằm lại nếu Ninja đang đầy. Tiền vào `CoinPurse` (root Player; event `CoinsChanged` / kênh `OnCoinsChanged`; **lưu trong `save.json`** — `SaveData.Coins`, v2 — mang qua mọi stage, không mất khi tử trận). Trà xanh / dango = `ItemDataSO` mới với `StaminaAmount` (chưa có art).
>
> 🛠 **Prefab bẫy + vật phẩm:** `python3 Tools/ArtGen/edo_level_objects.py` sinh sprite (`Art/Items/Item_*.png`, `Art/Environment/Props/Trap_*.png`, `Prop_GateSeal.png`, preview `Docs/Environment/img/LevelObjects_Preview.png`); menu **SecretMission ▸ Setup ▸ Build Traps + Items (4.4, 4.5)** (`Scripts/Editor/Setup/LevelObjectsSetup.cs`) tạo `ItemData_*` / `TrapData_*` (**chỉ khi chưa có**) và dựng `Prefabs/Items/Item_*.prefab`, `Prefabs/Traps/Trap_*.prefab`. Stage dựng từ layout đặt bẫy / vật phẩm bằng ký hiệu (`^ D L o s $`, xem 5.5) — builder tự chạy menu này nếu thiếu prefab.
>
> ⚠️ Code Phase 4 **chưa compile / chơi thử trong Unity** (xem PR).

### Phase 5 — Art Integration & Level Production *(~3–4 tuần)*

| # | Nhiệm vụ | Trạng thái |
|---|---|---|
| 5.1 | Ninja: art redesign (39 clip / 231 frame) đã nối gameplay — combo 3 đòn, rút / tra kiếm, dash biến mất, kết ấn + Gama / Kuji + thanh Ki; còn art LedgeGrab, đo lại `LedgeGeometry` và chơi thử Unity | 🟨 |
| 5.2 | Tileset Edo: Lâu đài gỗ, Rừng tre, Làng, Đền thần đạo + Rule Tiles | 🟨 |
| 5.3 | Parallax background, Light2D cho chōchin/tōrō | ✅ |
| 5.4 | Sprite & animation kẻ địch — Ashigaru chi tiết: 10 clip / 50 frame, 320×192 PPU 48 + manifest/events/prefab; chờ kiểm tra Unity | 🟨 |
| 5.5 | Sản xuất Stage 01 → Stage 05 (xen kẽ Journey/Purge) — Stage 01 Journey + Stage 02 Purge + Stage 03 Boss (Kagemusha) xong, còn 04–05 | 🟨 |
| 5.6 | Boss Kagemusha sau Stage 02 — 39 clip/168 frame-slot + 5 clip đấu trường riêng, moveset 3 phase + preview; AI 3 phase + đấu trường Stage 03 + thanh máu boss + Tempest v6 (3 nhát + kiếm gió + vùng cảnh báo đỏ) đã nối gameplay; chờ chơi thử Unity (Docs/Characters/Kagemusha_Moveset.md) | 🟨 |

> 🥷 **Ninja redesign — gói art để tích hợp:** `Assets/_Project/Art/Characters/Player/Redesign/` chứa sprite/timing đã duyệt, `.meta` cắt sẵn ở **43 PPU** (nhân vật cao ~111 px ≈ 2.6 u — hơi thấp hơn Kagemusha phase 1–2 ≈ 2.9 u; art đề xuất 52 PPU nhưng Long muốn Ninja to hơn), Point, không nén; đây là ngoại lệ riêng cho bộ art chi tiết, không đổi import mặc định 16 PPU. PPU nằm ở `package_player_moveset.PPU` + `player_redesign_gameplay.PPU` + `LedgeGeometry.PixelsPerUnit`; collider Player 0.9 × 2.27 u (`PlayerArtSetup.BodySize`); đổi PPU thì đổi cả ba chỗ, vùng chém trong `PlayerStatsSO` và collider. Tài liệu/preview: `Docs/Characters/PlayerNinjaRedesign/README.md`. Đã nối gameplay qua manifest `Art/Characters/Player/Player_Ninja_Redesign_Gameplay.json` (sinh bởi `python3 Tools/ArtGen/player_redesign_gameplay.py`, `--check` kiểm tra còn khớp art; test `Tools/ArtGen/tests/test_player_redesign_gameplay.py`) — map clip art → `PlayerAnimation`, event, VFX, Gama, Kuji. Chưa có art LedgeGrab (tạm dùng LedgeHang). Kiểm tra gói: `python3 Tools/ArtGen/package_player_moveset.py --check`. Bản ledge mới dùng tay chụm tại một điểm, thân nghiêng ngang và 11 frame leo; `unityPivot` đổi từ điểm bám sang gốc chân collider (rộng 0.9 u, khe tường 0.01 u). Sau import phải chạy lại menu Build Player Animations (5.1).

> 🖌 **Vẽ tay — Sumi Pixel:** mở `Tools/PixelEditor/SumiPixel.html` bằng Chrome/Edge (một file, chạy offline, không cần cài). Có bút, tẩy, đổ màu, hút màu, đường/chữ nhật/elip, vẽ đối xứng, bảng màu Edo, layer, frame + onion skin + preview animation, import PNG/sprite sheet. **Export** xuất `<Tên>.png` (dải ngang hoặc lưới) + `.png.meta` đã cắt frame (`<Tên>_0…n`, PPU, pivot, Point, không nén) + tùy chọn `.frames.json` (ms từng frame). Ghi đè sheet đã có trong Unity thì dùng **Save into Unity folder…** (giữ GUID + ID sprite từ `.meta` cũ, không mất tham chiếu). Dự án lưu dạng `.sumi.json`.
>
> 🎨 **5.1 — sprite sheet procedural (cũ, không còn dùng cho gameplay):** `Assets/_Project/Art/Characters/Player/Player_Ninja_<Action>.png` — mỗi animation là 1 dải ngang, frame **96×64** (chỗ cho vệt chém), nhân vật cao ~32 px, quay mặt sang **phải** (lật bằng `SpriteRenderer.flipX`), pivot ở chân `(0.5, 0)`. File `.meta` đã cắt sẵn frame (`Player_Ninja_Run_0…7`), PPU 16, Point, không nén. Sinh lại bằng `python3 Tools/ArtGen/ninja_sprites.py` (cần `pillow`; GUID & ID frame cố định nên không làm mất tham chiếu) — script cũng ghi `Player_Ninja_Animations.json` (thời lượng **từng frame** + Animation Event) và preview trong `Docs/Characters/`. Thiết kế nhân vật & combo: `Docs/Characters/Player_Ninja.md`. Artist có thể vẽ đè lên các sheet này, giữ nguyên kích thước frame.
>
> 🎞 **Animation (5.1):** menu **SecretMission ▸ Setup ▸ Build Player Animations (5.1)** (`Scripts/Editor/Setup/PlayerArtSetup.cs`) đọc `Player_Ninja_Redesign_Gameplay.json` và sinh `Animations/Player/Player_<Action>.anim` (sprite thân + hai lớp con `FXBack` / `FXFront` cho vệt kiếm, thời lượng frame, loop, Animation Event), `Player_AC.controller` (mỗi `PlayerAnimation` = 1 state, **không transition**, state thừa bị xóa), VFX `VFX_LandingSmoke` / `VFX_DashFootSmoke` / `VFX_DashSilhouette`, nhẫn thuật `Prefabs/VFX/Jutsu_Gama.prefab` (`SpriteSequence`) + `Jutsu_Kuji.prefab` (`KujiCutWave`) và cập nhật `Prefabs/Player/Player.prefab` (con `Visual` có SpriteRenderer + Animator + `PlayerAnimator` + `PlayerAnimationEvents`; mỗi VFX một `VfxSpawner` con `Vfx_<Name>`; nối vào `PlayerController`). **Chạy lại menu này sau mỗi lần sinh lại sprite** → clip cập nhật tại chỗ, giữ GUID. Code gọi `PlayerAnimator.Play(PlayerAnimation.Run)` / `Face(x)`; trong Play Mode đổi field *Preview Animation* để xem thử từng clip. Animation Event (`HitboxOpen`, `ComboWindowOpen`, `NinjutsuRelease`...) đi qua `PlayerAnimationEvents` thành C# event — tên hàm phải khớp manifest. VFX spawn qua `VfxSpawner` (Object Pool, `Scripts/Gameplay/Vfx/`) nằm ở gốc scene, không đi theo nhân vật.
>
> 🛡 **Ashigaru (5.4):** `python3 Tools/ArtGen/ashigaru_sprites.py` xuất 10 sheet / 50 frame **320×192, PPU 48, pivot (0.5, 0)** từ atlas nguồn trong `Tools/ArtGen/Source/Ashigaru` (Idle khóa chân, thở 1 px/2.4 s; Walk/Chase căn thân; chuỗi đâm 1.8 s, hitbox 80–240 ms), JSON timing/moveset, GIF/HTML preview, clip, `Ashigaru_AC` và prefab (chỉ tạo prefab khi chưa có). Menu **SecretMission ▸ Setup ▸ Build Ashigaru Animations (5.4)** cập nhật clip từ manifest. `EnemyAnimator` khóa hướng khi ra đòn và đóng cửa sổ hitbox khi ngắt clip; `EnemyAnimationEvents` là cầu nối cho combat tương lai, chưa áp sát thương. Chi tiết: `Docs/Characters/Enemy_Ashigaru.md`. AI/Health/Hitbox vẫn thuộc Phase 2–3.
>
> ⚔️ **Kagemusha (5.6):** `python3 Tools/ArtGen/kagemusha_moveset.py` xuất 25 clip thân + 14 clip FX boss và 5 clip đấu trường riêng, **416×272, PPU 48**, pivot chân `(0.5, 0.05882353)`, từ atlas pixel art đã lưu trong `Tools/ArtGen/Source/Kagemusha/`. Idle giữ nguyên pose/chân; timing từng frame và các cửa sổ đòn nằm trong manifest. Đòn kiếm thường còn 5–6 frame thân, ba pose tấn công chính; nhả kiếm 50–80 ms, bốn vệt nodachi nối đường chém. `KagemushaTraceVisual` tạo/mirror child `SlashTrace` và `PowerAura`, được điều khiển bằng curve trong clip thân. Event có `timeMs` độc lập. Controller riêng cho thân/FX boss và arena; `KagemushaAnimationEvents` chỉ phát C# event, chưa áp damage. Phase 1–2 có ArmoredWalk 8 frame và JumpStomp (Windup/Rise/Fall/Land, damage 105 chỉ khi ground contact). Phase 3 có UnarmoredWalk/Run 8 frame và SmokeTeleport (Out/Hidden/In, 1160 ms, reveal trước đòn kế 220 ms). Root movement do physics consumer, tốc độ JSON đã gồm phase multiplier; preview chỉ minh họa. Phase 2 dưới 50% HP: bản thật có bóng sàn riêng, 2–3 decoy dùng cùng sprite/tint. Phase 3 dưới 20%: vỡ giáp, combo nhanh (đã sửa anchor hồi FastSweep), Tempest Barrage tụ lực + 3 nhát rộng + 3 kiếm gió và đèn lồng rơi lửa. AI/prefab/arena Stage 03 đã nối Tempest v6 (xem mục 👹); chỗ trú dùng mép thềm (ledge-grab) + ván giữa sân. V6 giữ slot/GUID `RisingIai` nhưng đổi thành Tempest 3840 ms, hit 301–303, cue gió 23–25. Moveset schema 2 có `phaseThree.tempestBarrage` và `projectiles.windSlash`. Chi tiết: `Docs/Characters/Kagemusha_Moveset.md`; preview HTML cùng thư mục.
>
> 🏯 **Kumigashira — đội trưởng đội giáo (5.4):** `python3 Tools/ArtGen/kumigashira_sprites.py` (chạy sau `ashigaru_sprites.py`) dựng đội trưởng từ chính các sheet Ashigaru, **cùng frame 320×192, PPU 48, 10 state**. Màu gần Ashigaru; cấp bậc thể hiện qua cờ **sashimono** sau lưng, mon + chóp vàng trên nón, giáo chữ thập **jūmonji-yari** có tua đỏ. Đòn chính `Sandanzuki` (state `Attack`): 3 nhát đâm (`HitboxOpen(1)`) + hất giáo lên đánh ngã (`HitboxOpen(2)` → `EnemyDataSO` ▸ *Extra Attacks*[0], đọc qua `EnemyDataSO.GetAttack(id)`); Turn/Telegraph/Recover nhanh hơn, Telegraph có lóe sáng mũi giáo. **Đội binh chủng:** Ashigaru + Kumigashira thuộc đội giáo `EnemyCorps.Yari` (field `_corps` trong `EnemyDataSO`), asset nằm trong `…/Enemies/Yari/<Tên>/` (Art, Animations, Prefabs, Data); địch dùng vũ khí khác sau này lập đội mới theo mẫu này. Prefab và `EnemyData_Kumigashira.asset` **chỉ tạo khi chưa có**. Menu **SecretMission ▸ Setup ▸ Build Kumigashira (Elite Ashigaru) Animations (5.4)**; **Setup Combat (2.1)** gắn Health/Hitbox cho cả prefab này. Chi tiết: `Docs/Characters/Enemy_Kumigashira.md`.
>
> ⚔️ **Samurai (3.3 / 5.4):** `python3 Tools/ArtGen/samurai_sprites.py` dựng Samurai bằng rig procedural (như Ninja): **96×64, PPU 16**, 10 state địch, đòn `Kesa-giri` (`HitboxOpen(1)` frame 1 → `HitboxClose` frame 3). Đội mới `EnemyCorps.Katana` → asset trong `…/Enemies/Katana/Samurai/`. Prefab + `EnemyData_Samurai.asset` seed từ Ashigaru, **chỉ tạo khi chưa có**. Bản vẽ tay: `Tools/ArtGen/Source/Samurai/*.sumi.json` (Sumi Pixel, layer theo bộ phận). Chi tiết: `Docs/Characters/Enemy_Samurai.md`.
>
> 🗺 **Stage 01 (5.5):** layout là lưới ký tự `Data/Levels/Stage01_CastleGate_Layout.txt`, sinh bởi `python3 Tools/LevelGen/stage01_castle.py` (thêm `--preview <png>` để xem bằng tileset thật). Menu **SecretMission ▸ Level ▸ Build Stage 01 (Castle Gate)** (`Scripts/Editor/Setup/StageLayoutBuilder.cs`) dựng `Scenes/Stages/Stage_01_CastleGate.unity`: vẽ tilemap, đặt Player/địch/hokora/lối ra/bẫy/vật phẩm/đèn, KillZone + camera confiner theo kích thước map, `StageProgress` + `LevelManager`. Sửa màn ở script Python rồi build lại — chỉnh tay trong scene bị ghi đè. Hố/hào: `KillZone` → `StageRespawner` → `Checkpoint` (hokora) gần nhất (`Scripts/Gameplay/Level/`). Thiết kế 3 hồi: `Docs/Levels/Stage_01_CastleGate.md`. Qua màn → `Level_Stage01 ▸ Next Level` tải Stage 02.
>
> 🎋 **Stage 02 — Bamboo Forest, màn Purge (5.5):** `python3 Tools/LevelGen/stage02_bamboo.py` → `Data/Levels/Stage02_BambooForest_Layout.txt`; menu **SecretMission ▸ Level ▸ Build Stage 02 (Bamboo Forest)** → `Scenes/Stages/Stage_02_BambooForest.unity` (tự thêm vào Build Profiles). `Level_Stage02.asset`: `StageId = Stage02_BambooForest`, **Level Type = Purge** — hạ đủ 11 địch (6 Ashigaru, 2 Kumigashira, 3 Samurai) thì cổng torii mở. Thiết kế: `Docs/Levels/Stage_02_BambooForest.md`. **Sau khi pull code mới, chạy SecretMission ▸ Level ▸ Build All Stages** (dựng Stage 03, Stage 02 rồi Stage 01, đưa cả ba vào Build Profiles) — scene trong repo có thể dựng từ code cũ. Trong Editor, `LevelManager` vẫn tải được màn kế chưa có trong Build Profiles (cảnh báo); `ExitGate` cảnh báo nếu scene không có `LevelManager`. Asset `Level_*.asset` viết tay phải đúng GUID script `LevelDataSO` (test `LevelDataAssetsTests`).
>
> ⛩ **Stage 03 — Kagemusha Courtyard, màn Boss (5.5 / 5.6):** `python3 Tools/LevelGen/stage03_kagemusha.py` → `Data/Levels/Stage03_KagemushaCourtyard_Layout.txt`; nền sân chùa đêm `python3 Tools/ArtGen/kagemusha_courtyard.py` (`Art/Environment/Backgrounds/Courtyard/` + manifest `Background_KagemushaCourtyard.json`, cổng `Prop_KekkaiGate`, `Prop_LanternRope`, `VFX_Kagemusha_DangerZone` / `_Marker`). Menu **SecretMission ▸ Level ▸ Build Stage 03 (Kagemusha Courtyard)** (phần boss ở `StageLayoutBuilder.BossArena.cs`) → `Scenes/Stages/Stage_03_KagemushaCourtyard.unity`, Global Light 0.55. `Level_Stage03.asset`: **Level Type = Boss** (`LevelType.Boss` → `DefeatBossCondition`: khóa cổng torii, mọi `IBoss` trong scene bị hạ thì mở; `LevelManager` gom `IBoss` qua `LevelContext.Bosses`). `Level_Stage02 ▸ Next Level` = Stage 03; Stage 03 là màn cuối → về Main Menu. Thiết kế: `Docs/Levels/Stage_03_KagemushaCourtyard.md`.
>
> 👹 **Boss Kagemusha — AI (5.6):** `Scripts/Gameplay/Enemies/Bosses/` — `KagemushaBoss` (root prefab `Prefabs/Enemies/Katana/Boss_Kagemusha.prefab`, implements `IBoss`) + state `Bosses/States/Kagemusha*State.cs` (Dormant, Neutral, Combo, Lunge, Stomp, SmokeBomb, ArmorBreak, Tempest, Teleport, Death); `KagemushaAnimator` (con `Visual`, phát state `Kagemusha_AC` theo enum `KagemushaAnimation`, đếm thời gian clip); cue / `HitboxOpen(id)` đến qua `KagemushaAnimationEvents`. Số liệu: `KagemushaDataSO` (`Data/Enemies/Katana/BossData_Kagemusha.asset`, **chỉ tạo khi chưa có**; id đòn 101–105 / 201–203 / 301–303 qua `GetAttack(id)`). Phase theo `KagemushaPhaseRules` (dưới hẳn 50% / 20%, chỉ tăng; test `KagemushaPhaseRulesTests`), chỉ đổi ở Neutral (xong đòn cam kết). Poise rất lớn → đòn Ninja không ngắt động tác boss. Bóng thế thân `KagemushaDecoy` = bản sao con `Visual` (nhuộm màu, không Hitbox, trúng 1 đòn là vỡ), chỉ boss thật có bóng sàn (`KagemushaFxPool`, FX ở gốc scene). Collider boss loại layer `OneWayPlatform` (không đứng lên ván trú). `KagemushaArena` (dưới `--- ENTITIES ---`): vào trận khi Ninja qua `_encounterStartX` (bật rào `KekkaiBarrier`, layer Default — không bám mép), Ninja tử trận → boss đứng yên, `StageRespawner.Respawned` → reset trận; **Bão kiếm gió (Tempest)** — `KagemushaTempestState`, chuỗi cố định: tụ lực 1.7 s (aura + **vùng cảnh báo đỏ** nhấp nháy trên sân = tầm 3 nhát + đường kiếm gió, `KagemushaArena.ShowDangerZone`, sprite `VFX_Kagemusha_DangerZone`, khoét chỗ trú) → 301 chém xuống / 302 chém ngược lên / 303 quét ngang, mỗi nhát phóng một `KagemushaWindSlash` (bay ngang 14 u/s, BoxCast không xuyên tường, tan thành `WindImpact`, pool trong boss) → tắt cảnh báo ở `PowerUpEnded`, hồi thế 1 s. Chém gần + gió cùng nhát chỉ trừ máu một lần (`KagemushaTempestLedger`, test `KagemushaTempestLedgerTests`); tâm thân Ninja trong `@refuge` thì không trúng; số liệu `KagemushaDataSO` ▸ *Tempest* / *Wind Slash*; đèn lồng `KagemushaLanternHazard` (clip `KagemushaArena_AC`, timer điều khiển, receiver `BossCue` rỗng). HUD: `BossBarView` trên `HUD_Canvas` nghe `OnBossHealthChanged` (IntInt), `OnBossEncounterChanged` (`StringEventChannelSO` — tên trận, rỗng = ẩn), `OnBossPhaseChanged` (Int); `HudSetup.AddToScene` nối kênh vào mọi `KagemushaBoss` trong scene. Prefab dựng lại mỗi lần chạy **Setup ▸ Build Kagemusha Boss (5.6)** (Build Stage 03 tự gọi) — chỉnh số liệu trong SO, không sửa prefab tay.
>
> 🧩 **Ký hiệu layout dùng chung:** `Tools/LevelGen/stage_grid.py` (Grid, ký hiệu, kiểm tra thiết kế) ⇄ `Scripts/Gameplay/Level/StageLayout.cs` (đọc) — **sửa ký hiệu thì sửa cả hai**. Địa hình `E I K =`; mốc `P H T`; địch `A C S` (Samurai `Katana/Enemy_Samurai.prefab`); boss `B` + đèn lồng nguy hiểm `!` (màn boss, cần `@arena x0 x1` + `@refuge x0 y0 x1 y1`); bẫy `^` makibishi, `D` cửa sập tre (ở hàng sàn, mỗi cửa 2 ô, hố bên dưới), `L` khúc gỗ lắc (treo dưới trần, cần 3 ô trống; khúc kề nhau lắc ngược pha); vật phẩm `o s $`; đèn `c` chōchin (treo) / `t` tōrō. Cuộn Codex: header `@scroll x y id` (không phải ký hiệu lưới). Header `@exit torii` đổi cổng ra thành cổng torii (`Prop_Torii.png`), mặc định là mật đạo greybox; `@background courtyard` dùng nền sân chùa đêm thay bộ nền Edo. Màn mới = script `stage0X_*.py` + `Level_StageXX.asset` + một entry point trong `StageLayoutBuilder` (theo mẫu `BuildStage02`). Test: `Tests/EditMode/StageLayoutTests.cs` (chạy cho cả ba màn).
>
> 🎥 **Camera (1.6):** menu **SecretMission ▸ Setup ▸ Add Player + Camera To Scene (1.6)** (`Scripts/Editor/Setup/PlayerCameraSetup.cs`) — đặt Player tại `PlayerSpawn`, thêm `CinemachineBrain` vào Main Camera và `CameraRig/CM_FollowPlayer` (PositionComposer + Confiner2D + PixelPerfect) giới hạn bởi `Bounds/CameraConfiner`. Nếu `Tilemap_Ground` chưa có tile thì thêm `Greybox_Floor` tạm.
>
> 🏯 **Địa hình (5.2):** `python3 Tools/ArtGen/edo_environment.py` sinh `Art/Environment/Tilesets/Tileset_<Name>.png` — `Earth` (đất cỏ rừng tre), `Ishigaki` (tường đá thành), `Kawara` (mái ngói), `WoodPlatform` (ván một chiều) — tile 16×16 cắt sẵn, viền đệm 1 px, kèm manifest `Art/Environment/Environment_Edo.json`. Menu **SecretMission ▸ Setup ▸ Build Edo Tiles + Palette (5.2)** (`Scripts/Editor/Setup/EnvironmentArtSetup.cs`) sinh `Tilesets/Tiles/RuleTile_<Name>.asset` (blob 47 — nối khớp mọi hình, collider Grid) và Tile Palette `Tilesets/Palette_Edo.prefab`. Địa hình vẽ lên `Tilemap_Ground`, ván gỗ lên `Tilemap_OneWayPlatform`. Còn thiếu: Làng, Đền thần đạo, tường gỗ lâu đài.
>
> 🌕 **Parallax (5.3):** cùng script sinh `Art/Environment/Backgrounds/BG_*.png` (rộng 480, nối liền ngang): `Sky_Moon`, `Clouds`, `Mountains` (Phú Sĩ), `CastleSilhouette`, `Bamboo`. Menu **SecretMission ▸ Setup ▸ Add Edo Background + Terrain To Scene (5.3)** dựng `--- ENVIRONMENT ---/Parallax/BG_*` với `ParallaxLayer` (`Scripts/Gameplay/Level/ParallaxLayer.cs` — hệ số 1 = dính camera, 0 = đứng yên; lặp ngang vô hạn) và, nếu `Tilemap_Ground` trống, vẽ địa hình mẫu thay `Greybox_Floor`. Chi tiết + preview: `Docs/Environment/Edo_Environment.md`.
>
> ⛩ **Props (5.3):** `python3 Tools/ArtGen/edo_props.py` sinh `Art/Environment/Props/Prop_Hokora.png` + `Prop_Hokora_Lantern.png` (40×48, pivot đáy giữa, cùng bảng màu tileset). `StageLayoutBuilder` dùng chúng cho mọi `Checkpoint_Hokora_XX` (con `Shrine` + `Lantern`; `Checkpoint._lantern` tô màu đèn khi kích hoạt). Thiếu PNG → quay về greybox.
>
> 🏮 **Đèn + Light2D (5.3):** cùng script sinh `Prop_Chochin.png` (12×22, pivot **trên** giữa — treo), `Prop_Toro.png` (18×32, pivot đáy) và cổng `Prop_Torii.png` (72×72, pivot đáy), preview `Docs/Environment/img/Prop_Lights_Preview.png`. `StageLayoutBuilder` đặt đèn ký hiệu `c` / `t` vào `--- ENVIRONMENT ---/Props/Lanterns`, mỗi đèn một **Point Light2D** ấm (chiếu mọi Sorting Layer) + `LanternFlicker` (`Scripts/Gameplay/Level/` — Perlin noise chập chờn cường độ/bán kính, lệch pha theo vị trí). Hokora cũng có Light2D, **chỉ bật khi là điểm hồi sinh hiện tại** (`Checkpoint._lanternLight`). Vị trí tâm lửa khớp hằng số trong `edo_props.py` — vẽ lại đèn thì sửa cả `StageLayoutBuilder`. Gameplay asmdef giờ tham chiếu URP Runtime (+ 2D) cho `Light2D`. Global Light giữ nguyên 1.0 — muốn màn tối hơn cho đèn nổi bật thì hạ intensity của `GlobalLight2D` trong scene.

### Phase 6 — UI / UX *(~1–2 tuần)*

| # | Nhiệm vụ | Trạng thái |
|---|---|---|
| 6.1 | HUD: thanh HP (biểu tượng), Stamina, đếm địch còn lại (màn Purge) | ✅ |
| 6.2 | Main Menu, Pause Menu, Settings (âm lượng; đổi phím ở 6.5) | ✅ |
| 6.3 | Màn hình Stage Select, Stage Clear / Game Over (3 mạng / lần vào màn) | ✅ |
| 6.4 | Save/Load tiến trình (JSON) | ✅ |
| 6.5 | Hỗ trợ Gamepad + rebind phím | ✅ |
| 6.6 | Codex "Edo Scrolls" — cuộn makimono kiến thức Edo trong màn + bảng Codex ở Main Menu (giáo dục) — chờ chơi thử Unity | 🟨 |
| 6.7 | Đa ngôn ngữ: English + Tiếng Việt (chọn ở Settings), font pixel có dấu tiếng Việt — chờ chơi thử Unity | 🟨 |

> 🏮 **HUD (6.1):** `Scripts/UI/Hud/HudView.cs` trên `Prefabs/UI/HUD_Canvas.prefab` — chỉ nghe Event Channel (`Data/Events/`): `OnPlayerHealthChanged` (`Health` của Player), `OnPlayerStaminaChanged` + `OnPlayerKiChanged` + `OnPlayerSealsChanged` (`PlayerController` — thanh Ki chàm dưới thanh thể lực; khi kết ấn hiện 4 ô ấn `UI_Seal_*` — giấy washi + mũi tên mực, ô sơn mài trống là chỗ ấn kế — cạnh thanh Ki), `OnCoinsChanged` (`CoinPurse`), `OnObjectiveProgressChanged` + `OnLevelCompleted` (`LevelManager`). Góc trái: trái tim + thanh máu đỏ son, dấu chân lướt + thanh thể lực (thanh tụt dần, hồi thì đầy ngay); góc phải: koban + số mon; giữa trên: bùa ofuda + "còn lại / tổng" (chỉ hiện khi tổng > 0 — `LevelManager` raise (0, 0) lúc vào màn); qua màn → băng mực **STAGE CLEAR** hiện dần. Kênh `IntEventChannelSO` / `IntIntEventChannelSO` **nhớ giá trị raise gần nhất** (`TryGetLast`) nên HUD bật sau Player vẫn đúng. Quy đổi số liệu: `HudFormat` (thuần C#, `Tests/EditMode/HudFormatTests.cs`). Art: `python3 Tools/ArtGen/edo_ui.py` → `Art/UI/UI_*.png` (washi / khung sơn mài 9-slice, icon, băng mực; preview `Docs/UI/img/UI_Preview.png`), tiền dùng `Item_Koban.png`. Canvas Screen Space Overlay, Reference Resolution 480×270, Reference PPU 16 (1 pixel art = 1 pixel tham chiếu). Chữ dùng font pixel **Edo Pixel** (`Art/UI/Font_EdoPixel.ttf`, xem dưới).
>
> 🔤 **Font pixel:** `python3 Tools/ArtGen/edo_font.py` (cần `fonttools` + `pillow`) dựng `Art/UI/Font_EdoPixel.ttf` từ lưới pixel vẽ tay trong script — ASCII 32–126 + **toàn bộ chữ tiếng Việt** (132 nguyên âm có dấu + đ Đ, ghép tự động từ chữ gốc + dấu trong `compose()` — mũ, trăng, móc, huyền, sắc, hỏi, ngã, nặng), chữ hoa / số cao 7 px, chữ thường 5 px, đuôi 2 px, **1 em = 8 px**; dấu chồng (ấ, Ế) cao hơn ascent — line height giữ nguyên, Text để Overflow nên không bị cắt; `.meta` đặt *Hinted Raster* (không nhòe), GUID cố định. Preview `Docs/UI/img/Font_EdoPixel_Preview.png`. Mọi chữ UI tạo qua `HudSetup.Label` → `HudSetup.LoadFont()` (thiếu file thì về `LegacyRuntime.ttf`). **Chỉ dùng cỡ 8 (chữ thường) hoặc 12 (tiêu đề, băng mực)** — bội của lưới 8 px nên ô pixel đều nhau. Thêm ký tự = thêm lưới vào `GLYPHS` (hoặc luật ghép dấu) rồi chạy lại script; test `Tools/ArtGen/tests/test_edo_font.py` kiểm tra mọi chữ trong bảng dịch đều có glyph. `text_width()` trong script đo bề rộng chuỗi để canh khung nút. Build All Stages dựng lại prefab HUD / Pause / Game Over (`HudSetup.RebuildPrefabs`) nên đổi font / bố cục chỉ cần chạy menu đó. **Mọi canvas UI phóng theo hệ số nguyên** (`Scripts/UI/PixelCanvasScaler.cs`, `HudSetup.CreateCanvas` gắn sẵn): `ConstantPixelSize` × round(min(rộng/480, cao/270)), lùi xuống nếu khung UI < 448×252 — 1080p ×4, 1440p ×5, 1366×768 ×3, 1280×720 ×2 — và ép texture font động về lọc `Point`; **không** dùng lại `ScaleWithScreenSize` (hệ số lẻ làm chữ pixel méo, nhòe). Test `Tests/EditMode/PixelCanvasScalerTests.cs`.
>
> ⏸ **Pause Menu (6.2):** `Scripts/UI/Menus/PauseMenu.cs` trên `Prefabs/UI/PauseMenu_Canvas.prefab`. **Pause** (Esc / Start) → `HitStopManager.Cancel()` rồi `Time.timeScale = 0`, input sang map UI, khung giấy washi với *Resume · Restart Stage · Main Menu* (chọn sẵn Resume, điều hướng lên/xuống vòng tròn). **UI Cancel** (Esc / B) hoặc Resume → chơi tiếp. Main Menu tải scene `MainMenu` (cần trong Build Profiles). Ngoài `HitStopManager` chỉ Pause Menu được đặt `Time.timeScale`.
>
> 🛠 **Menu SecretMission ▸ Setup ▸ Build HUD + Pause Menu (6.1, 6.2)** (`Scripts/Editor/Setup/HudSetup.cs`): tạo kênh trong `Data/Events/` (chỉ khi chưa có), nối kênh vào `Player.prefab` (`Health`, `PlayerController`, thêm `CoinPurse`), dựng lại 2 prefab UI, đặt vào `--- UI ---` của scene đang mở (**chỉ khi scene có `LevelManager`** — mở MainMenu / Bootstrap thì chỉ dựng prefab và gỡ HUD / Pause / Game Over lạc vào; Build Main Menu cũng gỡ) + `EventSystem` (Input System UI module) dưới `--- SYSTEMS ---`. `StageLayoutBuilder` gọi `HudSetup.AddToScene` mỗi lần dựng stage → **Build All Stages là đủ**. Editor asmdef tham chiếu thêm `SecretMission.UI`, `UnityEngine.UI`, `Unity.InputSystem`.
>
> 🏯 **Main Menu (6.2–6.4):** `Scripts/UI/Menus/MainMenu.cs` trên `Prefabs/UI/MainMenu_Canvas.prefab` trong scene `MainMenu` (Bootstrap tải sau khi khởi tạo Manager). Nền trời trăng + băng mực tên game, khung washi *Continue · New Game · Stage Select · Settings · Controls · Quit*. **Continue** tải stage đang dở (hokora trong save) hoặc stage đầu tiên chưa qua; tắt khi save trống. **New Game** xóa `save.json` (giữ cài đặt) rồi vào stage đầu — có tiến trình thì phải bấm 2 lần trong 3 s. **Stage Select**: stage đầu luôn mở, stage sau mở khi stage trước đã qua, stage đã qua chơi lại được. **Settings** (`SettingsPanel`): 4 thanh âm lượng Master / Music / Effects / Ambience (←/→ chỉnh), lưu PlayerPrefs khi đóng bảng; Master (`AudioListener.volume`), Music + Ambience (`AmbiencePlayer`, 7.3/7.4) có tác dụng; Effects nối Audio Mixer ở 7.1. Esc / B quay lại. Luật thuần C#: `MenuRules` (`Tests/EditMode/MenuRulesTests.cs`). Danh sách stage là `StageEntry` (id, tên, scene) chép từ `LevelDataSO` theo chuỗi *Next Level* — UI không tham chiếu Gameplay. Màn cuối (không có *Next Level*) qua màn xong → `LevelManager` về `MainMenu` (`_returnToMainMenuAfterLastStage`). Menu **SecretMission ▸ Setup ▸ Build Main Menu (6.2, 6.3)** (`Scripts/Editor/Setup/MainMenuSetup.cs`) dựng prefab + scene, đặt Build Profiles = [0] Bootstrap, [1] MainMenu, rồi stage; **Build All Stages** cũng gọi menu này. Thêm stage mới = thêm `Level_StageXX.asset` vào chuỗi *Next Level* rồi chạy lại menu.
>
> ❤️ **Mạng + Game Over (6.3):** `PlayerStatsSO` ▸ *Death & Respawn* `LivesPerStage` (mặc định 3; **0 = vô hạn** như cũ). `StageRespawner` đếm bằng `LifeCounter` (thuần C#, `Tests/EditMode/LifeCounterTests.cs`): mỗi lần **tử trận** (hết máu) mất 1 mạng, còn mạng thì hồi sinh ở hokora; **rơi hố / KillZone không tốn mạng** (chỉ dời về hokora). Mạng đầy lại mỗi lần vào / tải lại màn. Hết mạng → event `GameOver` + kênh `OnGameOver` (`VoidEventChannelSO`), `StageProgress` xóa hokora của màn khỏi save (Retry chơi lại từ đầu màn; màn đã qua, tiền mon giữ nguyên), `GameOverMenu` (`Prefabs/UI/GameOver_Canvas.prefab`) chuyển input sang map UI, chờ `_showDelay` rồi hiện *Retry Stage · Main Menu*. HUD hiện "x3" cạnh thanh máu qua kênh `OnPlayerLivesChanged` (ẩn khi vô hạn). `HudSetup.AddToScene` dựng prefab + nối kênh vào `StageRespawner` → **Build All Stages là đủ**.
>
> 🎮 **Đổi phím (6.5):** nút *Controls* ở Main Menu → `ControlsPanel` (`Scripts/UI/Menus/`): mỗi hàng Jump / Attack / Dash / Interact có một nút **bàn phím** và một nút **gamepad** (chỉ đổi binding chính — binding thường đầu tiên của scheme, chọn bởi `RebindRules`, test `RebindRulesTests`; phím phụ như J cho Attack giữ nguyên). Bấm nút → chờ phím mới (`PerformInteractiveRebinding`, Esc hủy); phím trùng action khác thì hai action **đổi phím cho nhau**. *Reset* về mặc định. Move / Pause / UI không đổi được. Lưu ngay vào PlayerPrefs (`GameSettings.BindingOverridesJson`) qua `InputReaderSO.SaveBindingOverrides()`; `InputReaderSO.Initialize()` nạp lại mỗi lần khởi tạo nên áp cho cả stage. Mọi menu đi được bằng D-pad / cần analog + A / B (`InputSystemUIInputModule`).
>
> 💾 **Save (6.4):** lõi đã xong (Mục 3.8): lưu hokora / màn đã qua / mở khóa / **tiền mon** (`SaveData` v2, `SaveManager.RecordCoins`) vào `save.json`, cài đặt vào PlayerPrefs. Menu **SecretMission ▸ Save ▸** *Add SaveManager To Bootstrap*, *Open Save Folder*, *Print Save File*, *Delete Save File*, *Reset Settings*. Nút Continue / New Game ở Main Menu (6.2). Qua màn thì `LevelManager` (4.1) tự gọi `StageProgress.CompleteStage()`. Thử nhanh: chuột phải component `StageProgress` ▸ *Debug: Complete Stage*.
>
> 📜 **Codex "Edo Scrolls" — mục đích giáo dục (6.6):** cuộn makimono giấu trong màn (Stage 01: 5, Stage 02: 5, Stage 03: 3), mỗi cuộn mở một mục kiến thức thật về thời Edo (thời kỳ Edo, ishigaki, ashigaru, hokora, kumigashira, makibishi, shakuhachi, samurai, shinobi, torii, taiko + koto, kagemusha, hyōshigi). Nội dung: `Data/Codex/CodexLibrary_Edo.asset` (`CodexLibrarySO`, `Scripts/Core/Codex/` — ở Core vì cả Gameplay lẫn UI đọc) — sửa chữ trong Inspector, **tiếng Anh, chỉ ASCII** (font pixel không có dấu macron), thân bài ≤ 480 ký tự; bản tiếng Việt trong `Strings_vi.json` (khóa = chữ tiếng Anh — sửa tiếng Anh thì sửa cả khóa, `LocalizationTests` báo thiếu). Đặt cuộn trong layout bằng header `@scroll x y id` (`Grid.scroll(id, x, surface)` trong script Python — không chiếm ký hiệu lưới); builder đặt `Prefabs/Items/Item_LoreScroll.prefab` (`LoreScroll`, sprite `Art/Items/Item_Makimono.png`) vào `--- ENTITIES ---/LoreScrolls`. Nhặt → ghi ngay mục mở khóa `codex.<id>` vào `save.json` (không đổi version save), kênh `OnScrollFound` → HUD hiện khung "SCROLL FOUND" vài giây (`ScrollToastView`, **không dừng game**); cuộn đã có từ lần trước hiện mờ. Đọc ở **Main Menu ▸ Codex** (`CodexPanel`: lên/xuống là đọc, mục chưa mở gợi ý stage có cuộn). **New Game giữ Codex** (`SaveService.DeleteSave(CodexProgress.IsCodexUnlock)`). Test: `Tests/EditMode/CodexTests.cs` (mỗi mục đúng một cuộn, đúng stage). **Build All Stages là đủ** để dựng prefab, HUD, Main Menu và đặt cuộn.

> 🌐 **Đa ngôn ngữ (6.7):** `Scripts/Core/Localization/` — `Localizer` (ngôn ngữ hiện tại, `Tr(chữ tiếng Anh)`, `Format`, event `LanguageChanged`) + `StringTable` đọc `Data/Localization/Resources/Localization/Strings_<mã>.json` (`{"entries":[{"en":"Continue","text":"Tiếp tục"}]}`, UTF-8, tự chuẩn NFC). **Khóa là chính chữ tiếng Anh** trong code / asset (kiểu gettext) nên tên stage (`LevelDataSO.DisplayName`), Codex, tên boss không cần id riêng; chưa có bản dịch thì hiện tiếng Anh. Chữ tĩnh trên prefab: `UI/LocalizedText` — `HudSetup.Label` tự gắn khi chữ có trong bảng (chữ do script đặt lúc chạy thì gọi `HudSetup.Unlocalize` và tự `Localizer.Tr`). Settings có hàng **Language** (nút English ⇄ Tiếng Việt, đổi là chữ cập nhật ngay), lưu `GameSettings.LanguageCode` (PlayerPrefs, khóa `Language`); chưa chọn → theo `Application.systemLanguage`. Áp ngôn ngữ đã lưu ở `BeforeSceneLoad` nên Play thẳng Stage cũng đúng. Thêm chữ UI mới = thêm mục vào `Strings_vi.json`; thêm ngôn ngữ = file `Strings_<mã>.json` + mã trong `Localizer.SupportedLanguages` + tên trong `NativeName` + glyph trong font. Sau khi pull: **Build All Stages** (dựng lại HUD / Pause / Game Over / Main Menu có `LocalizedText` + hàng Language). Test: `Tests/EditMode/LocalizationTests.cs`.

### Phase 7 — Audio *(~1 tuần)*

| # | Nhiệm vụ | Trạng thái |
|---|---|---|
| 7.1 | `AudioManager` + Audio Mixer (Master/BGM/SFX/Ambience) | ⬜ |
| 7.2 | SFX: chém katana, bước chân trên gỗ, dash, trúng đòn, nhặt đồ | ⬜ |
| 7.3 | BGM phong cách Nhật truyền thống (shamisen, shakuhachi, taiko) — bản procedural cho Main Menu + Stage 01–03, chờ nghe thử / thay bản soạn tay | 🟨 |
| 7.4 | Ambience theo màn (gió rừng tre, tiếng ve, chuông đền) — bản procedural cho Main Menu + Stage 01–03 | 🟨 |

> 🎶 **Nhạc nền + ambience (7.3, 7.4):** `python3 Tools/AudioGen/edo_ambience.py` (cần `numpy` + `ffmpeg` có libvorbis; ~2 phút) tổng hợp 8 track `.ogg` lặp liền mạch vào `Audio/BGM/BGM_*.ogg` + `Audio/Ambience/AMB_*.ogg` — koto/shamisen (Karplus-Strong), shakuhachi, taiko/shime, chuông chùa, dế suzumushi, gió, lá tre, hyōshigi, shishi-odoshi, lửa, sấm; thang miyako-bushi. Seed + GUID cố định (`--only <tên>` sinh lại một track, `--wav-dir` giữ bản .wav nghe thử). Phát bởi `AmbiencePlayer` (`Scripts/Core/Audio/`, Singleton **tự tạo** lúc khởi động — không cần đặt vào scene): đọc `Data/Audio/Resources/SceneAmbienceCatalog.asset` (`SceneAmbienceCatalogSO`: tên scene → nhạc + ambience + mức trộn), crossfade `_crossfadeTime` giây (thời gian thật) khi đổi scene, giữ nguyên track nếu scene mới dùng cùng clip (Restart Stage không ngắt nhạc); scene không có trong bảng → tắt dần. Âm lượng = mức trộn × cài đặt Music / Ambience (`SettingsPanel.Apply` → `AmbiencePlayer.ApplySettings`, nghe ngay khi kéo thanh). Thêm màn mới = thêm một dòng trong bảng. Khi làm 7.1 thì định tuyến hai lớp `LoopingTrack` vào nhóm BGM / Ambience của Audio Mixer. Test: `Tests/EditMode/SceneAmbienceCatalogTests.cs`.

### Phase 8 — Polish, Optimization & Release *(~2 tuần)*

| # | Nhiệm vụ | Trạng thái |
|---|---|---|
| 8.1 | Juice: particle hoa anh đào, lá rơi, afterimage khi dash, screen transition mực sumi-e | ⬜ |
| 8.2 | Cân bằng độ khó, playtest, sửa lỗi | ⬜ |
| 8.3 | Tối ưu: Sprite Atlas, Object Pool, Profiler (GC alloc = 0 trong gameplay loop) | ⬜ |
| 8.4 | Build PC (Windows), kiểm thử trên máy cấu hình thấp | ⬜ |
| 8.5 | `release/v1.0.0` → merge `main`, gắn tag | ⬜ |

### Mốc phiên bản (Milestones)

| Version | Nội dung | Kết thúc Phase |
|---|---|---|
| `v0.1.0` | Prototype di chuyển | Phase 1 |
| `v0.2.0` | Prototype chiến đấu | Phase 2–3 |
| `v0.3.0` | **Vertical Slice** — 2 màn chơi đầy đủ cơ chế | Phase 4 |
| `v0.5.0` | Alpha — đủ nội dung, art hoàn chỉnh | Phase 5–6 |
| `v0.9.0` | Beta — có âm thanh, đã polish | Phase 7 |
| `v1.0.0` | Release | Phase 8 |

---

## 7. Quy tắc dành cho Claude (AI Assistant)

Khi hỗ trợ dự án này, Claude phải:

1. **Tuân thủ toàn bộ quy ước** trong file này (đặt tên `_camelCase`, namespace `SecretMission.*`, thư mục `Assets/_Project/`).
2. **Dùng Input System mới**, Physics 2D, URP 2D — không sinh code dùng `Input.GetKey`, `Rigidbody` (3D) hay Built-in pipeline.
3. **Giữ chủ đề Edo** khi đặt tên GameObject, prefab, item, kẻ địch, text UI (Mục 1.4).
4. **Không hard-code** chỉ số gameplay — đưa vào ScriptableObject.
5. **Gameplay không tham chiếu trực tiếp UI** — dùng event/Event Channel.
6. Khi tạo script mới: đặt đúng thư mục + đúng Assembly Definition, ghi chú vị trí file.
7. Đề xuất tên nhánh và commit message theo chuẩn Mục 2 khi hoàn thành một tác vụ.
8. **Cập nhật trạng thái Roadmap** (⬜ → 🟨 → ✅) trong file này khi một nhiệm vụ hoàn thành.
9. Không sửa file trong `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `ThirdParty/`.
10. Trả lời, giải thích bằng **tiếng Việt**; code & tên định danh bằng **tiếng Anh**.

---

*Phiên bản tài liệu: 1.0 — Ngày tạo: 02/10/2026 — Unity 6000.6.0f1*
