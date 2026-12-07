# SecretMission — Art Style Guide for AI Generators

> *Tài liệu chuẩn hình ảnh viết bằng tiếng Anh để dán trực tiếp vào LLM / công cụ sinh ảnh. Mọi số liệu lấy từ asset thật trong repo (đo ngày 07/12/2026).*

This is the base visual reference for anyone (human or model) generating new art for **SecretMission**, a 2D side-scrolling platformer with hack-and-slash combat set in **Edo-period Japan (1603–1868)**. The player is a lone white-haired shinobi fighting castle guards (ashigaru), their officers and a masked body-double warlord (Kagemusha) through moonlit castles, bamboo forests and temple courtyards.

Every hex code, frame size and PPU below was measured from the shipped assets, not invented. When this guide and an asset disagree, the asset wins; update this guide.

**How to use it**

- An LLM writing prompts: read sections 1–3, then copy a template from section 9.
- An image model: paste the **Style Core** (section 1.2) and the **Negative prompt** (section 1.3) into every prompt, then add the subject block.
- For image-to-image or style transfer, attach the reference images listed in section 10. Start with [`img/StyleGuide_Lineup.png`](img/StyleGuide_Lineup.png) and [`img/StyleGuide_Palettes.png`](img/StyleGuide_Palettes.png).

![Character lineup at native pixel size (shown ×2)](img/StyleGuide_Lineup.png)

---

## 1. Style pillars

### 1.1 In one sentence

*Moody, moonlit Edo Japan rendered as clean, detailed 2D pixel art: dark plum-indigo nights, warm lantern light, readable chunky silhouettes, limited ramps with hue-shifted shading, and snappy samurai-film action.*

### 1.2 Style Core (paste into every prompt)

```
2D side-view pixel art game sprite, Edo-period Japan (1603–1868), detailed "HD pixel art"
in the style of modern indie action platformers, crisp hard pixel edges, no anti-aliasing
blur, no gradients except ordered dithering, limited palette with hue-shifted ramps
(shadows shift toward plum/indigo, highlights toward warm cream), dark near-black plum
outline (#130B16) around the silhouette, selective inner lines, top-right moonlight key
light, strong readable silhouette, character faces right, full body, feet on a flat
ground line, transparent background
```

### 1.3 Negative prompt (paste into every prompt)

```
photorealistic, 3D render, smooth shading, airbrush, soft blur, anti-aliased edges,
painterly brush strokes, vector flat art, anime cel screenshot, chibi, super-deformed,
oversized head, cute mascot, western knight, European castle, medieval torch, treasure
chest, gun, modern clothing, sci-fi, neon cyberpunk, Chinese-style dragon armor, Korean
hanbok, katakana/kanji gibberish text, watermark, signature, drop shadow on background,
perspective camera, isometric, top-down view, cropped feet, multiple characters merged,
pure #000000 outline everywhere, rainbow colors, oversaturated
```

### 1.4 Pillars

| Pillar | What it means in pixels |
|---|---|
| **Night first** | Almost every scene is night. Backgrounds live in deep indigo/plum (`#0C0A1C`–`#5A4070`). Saturation and warmth are saved for lanterns, fire, blood-red lacquer and gold. |
| **Readable silhouette** | Characters must read as solid shapes against the dark backgrounds. Light-value accents (white hair, ivory mask, cream leg wraps, steel blade) mark the head, hands and weapon. |
| **Edo authenticity** | Every object maps to something real in Edo Japan (see section 7 and `CLAUDE.md` §1.4). No Western or modern props. |
| **Limited, hue-shifted ramps** | 4–6 colors per material. Shadows go cooler and more purple, highlights go warmer. Never shade by adding black or white. |
| **Snappy motion** | Short anticipation, a sharp 1-frame smear or release, long follow-through. Slashes are drawn as separate effect layers. |

---

## 2. Technical spec

There are two pixel-density tiers in the project. **All new character art uses the HD tier.** The 16 PPU tier is for tiles, parallax backgrounds, small props and the older procedural sprites.

### 2.1 Tiers

| Tier | PPU | Used by | Typical height |
|---|---|---|---|
| **HD characters** | **48–52** | Ninja redesign (52), Ashigaru, Kumigashira, Kagemusha (48) | humanoid ≈ **110–140 px** tall |
| **World / environment** | **16** | Tilesets (16×16), parallax backgrounds (480 px wide), props, UI, legacy Samurai (96×64) | 1 tile = 16 px = 1 world unit |

A standing human is about **2.1–2.3 world units** tall. A boss is about **3 units**. When a model outputs at a higher resolution, downscale it with **nearest-neighbor** to the target size, then clean it up by hand.

### 2.2 Import settings (Unity)

| Setting | Value |
|---|---|
| Filter Mode | `Point (no filter)` |
| Compression | `None` |
| Mipmaps | Off |
| Sprite Mode | `Multiple`; sheets are **one horizontal strip per animation** |
| Facing | **Right**. Left is `SpriteRenderer.flipX`. Never draw a left-facing copy. |
| Pivot | Feet on the ground line (bottom-center with a small baseline offset, below) |
| Background | Transparent PNG, RGBA |
| Reference resolution | 480 × 270 (×4 = 1920×1080; UI scales by whole numbers only) |

### 2.3 Measured frame specs

| Asset | Frame (px) | PPU | Pivot (x, y) | Ground pixel | Measured body height | Source |
|---|---|---|---|---|---|---|
| Ninja: movement, idle, seals | 128 × 144 | 52 | (0.5, 0.0625) | y = 135 | **111 px** (≈ 2.13 u) | `Art/Characters/Player/Redesign/Animations.json` |
| Ninja: katana, Gama cast, Kuji | 256 × 192 | 52 | (0.5, 0.0833) | y = 176 | 111 px | same |
| Ninja: double jump | 128 × 160 | 52 | (0.5, 0.05625) | y = 151 | 111 px | same |
| Ninja: dash depart/brake | 192 × 144 | 52 | (0.5, 0.0625) | y = 135 | — | same |
| Gama toad (summon) | 320 × 256 | 52 | (0.5, 0.0625) | y = 240 | ≈ 190 px | same |
| Ashigaru | 320 × 192 | 48 | (0.5, 0) | bottom | **111 px** (≈ 2.3 u) | `Docs/Characters/Enemy_Ashigaru.md` |
| Kumigashira | 320 × 192 | 48 | (0.5, 0) | bottom | 111 px body, 138 px with banner | `Docs/Characters/Enemy_Kumigashira.md` |
| Kagemusha (body + FX) | 416 × 272 | 48 | (0.5, 0.0588) | y = 256 | **141 px** armored (≈ 2.9 u), 128 px unarmored | `Docs/Characters/Kagemusha_Moveset.md` |
| Tiles | 16 × 16 (+1 px padding) | 16 | — | — | — | `Docs/Environment/Edo_Environment.md` |
| Parallax layer | 480 × 270 (sky) / 480 × 360 (near layers) | 16 | — | — | — | same |

**Rule of thumb for a new character:** pick a canvas wide enough for the weapon at full reach (about 2.5–3× the body width). Put the feet on a fixed ground row and keep that row identical in every frame. Never scale or move the whole sprite to fake motion.

---

## 3. Rendering rules

### 3.1 Outline

- Draw a **1 px dark outline** around the outer silhouette. Use near-black plum `#130B16` (characters) or `#14111C` (tiles, props, UI ink). Bosses and ashigaru go as dark as `#090407`/`#010001`. **Pure `#000000` is not the house style** for new work.
- **Selective inner lines:** separate armor plates, sleeves and limbs with the darkest shade of the material, not with the outline color.
- Light-colored edges facing the moon may drop the outline for 1–2 px (selective outlining). Hair tips, blade edges and mask rims are the usual places.
- Weapons keep their outline, so a blade reads against both dark and light backgrounds.

### 3.2 Light and shading

- **Key light:** cool moonlight from the **upper right**, which is the side the character faces. Lanterns add a **warm local rim** (`#F08C48`–`#FFC678`) where they are near.
- **Ramps:** 4–6 values per material. Shadows shift toward plum/indigo and highlights toward warm cream. See section 4.
- **Banding and pillow shading are forbidden.** Shade by form (folds, plates, muscle), and keep clusters at least 2 px.
- **Dithering** is allowed only on large background gradients (sky, mist, night haze) as a 4×4 Bayer pattern. Never dither characters.
- No soft glow on characters. Glow belongs to separate FX layers (slashes, aura, fire) that are additive or semi-transparent, with alpha ≤ about 65%.

### 3.3 Proportions and silhouette

| | Head : body | Notes |
|---|---|---|
| Ninja | ≈ 1 : 6.5 (slender, athletic) | Narrow waist, long legs, big spiky white hair adds about 1/5 to the height |
| Ashigaru | ≈ 1 : 5 (stocky) | Wide conical jingasa hat makes a triangle on top. Low, wide stance. Spear held horizontally at waist |
| Kumigashira | same body as Ashigaru | Taller silhouette from the sashimono banner pole |
| Kagemusha | ≈ 1 : 6, broad | Massive shoulder plates (ō-sode), wide stance, long ōdachi held low and forward |

Each character must be recognizable **as a filled black shape**: the ninja's spiky hair and horizontal katana, the ashigaru's cone hat and long yari, the Kagemusha's gold crescent crest and huge shoulders.

---

## 4. Color

![Measured palettes](img/StyleGuide_Palettes.png)

All values below were sampled from shipped PNGs: median-cut quantization of opaque pixels, or the generator scripts' palette constants. The ninja's full 61-color reference ramp is `Assets/_Project/Art/Characters/Player/Redesign/reference/IdlePalette.png`.

### 4.1 Global rules

- **Value hierarchy:** background darkest → terrain mid-dark → characters mid → accents (hair, mask, blade, lanterns) brightest.
- **Warm vs cool:** the world is cool (indigo, plum, slate). Warmth means *danger or life*: lanterns, fire, crimson lacquer, gold, skin.
- **Red has three meanings.** Keep them apart:
  1. **wine-red** `#663845` is the ninja (hero),
  2. **rust/crimson lacquer** `#7C2E24`–`#922730` is the enemy army,
  3. **vermilion/fire** `#C43424`–`#F57A05` is shrines, torii and hazards.
- **Cyan-white** (`#7CB1BA`→`#F6FBFC`) belongs only to the hero's katana slashes. **Saturated blue** (`#2B81B2`→`#FFFFFF`) belongs to ninjutsu (Kuji). Enemy attack telegraphs use **warm** flashes or **red** danger zones, so players read color as ownership.

### 4.2 Character palettes

| Subject | Ramp (dark → light) |
|---|---|
| Ninja: outline & charcoal gi | `#130B16` `#201721` `#2B202B` `#312734` `#3D2C39` `#45404F` (grey shoulder guard) |
| Ninja: wine-red obi, sash tails, arm & leg wraps | `#492F36` `#663845` `#763C4A` `#884554` `#904956` |
| Ninja: skin | `#8F5B4A` `#B28A6A` `#D49375` `#E19978` `#F5C7AE` |
| Ninja: white hair (lilac-shaded) | `#7D7180` `#978596` `#AE9DA9` `#C9BBC3` `#E4D7D9` `#EEE4E5` |
| Katana slash FX (semi-transparent) | `#537A85` `#6494A0` `#7CB1BA` `#9ECED7` `#CAEAEF` `#F6FBFC` |
| Kuji cuts (ninjutsu) | `#2B81B2` `#56A4CF` `#7CBFE2` `#ECF6FB` `#FFFFFF` |
| Smoke & dust | `#5F5F6C` `#7D7A83` `#989298` `#AFA7A8` `#C9C1BC` `#E7DDD9` |
| Gama toad | `#2A1A1B` `#50342C` `#724639` `#835A3A` `#9B7350` `#CAA27E` (belly) |
| Ashigaru | outline `#010001`, `#181622`, navy cloth `#282D4A` `#4D4C64`, rust lacquer `#662320` `#7C2E24` `#853126`, brass studs `#A8641A` `#CA8938`, cream wraps `#ECC99E` |
| Kumigashira | navy `#1D1F32` `#35354D`, deeper crimson `#56141B` `#681B23` `#811E27`, gold `#DB9C39` `#F6C440`, cream `#EECE91`, steel `#B0B6C6` |
| Kagemusha armored (ph. 1–2) | `#090407`, black lacquer `#211D22` `#362F39` `#3E3C49` `#554E59`, crimson jinbaori `#642128` `#922730`, bronze `#874C37`, gold `#DC952D` `#F2BB42`, ivory mask `#F5E9B5` |
| Kagemusha unarmored (ph. 3) | `#130E14`, indigo robe `#2E2936` `#3E384D` `#443E55` `#585169`, wine sash `#6F2B3C`, bone `#AA9983`, ivory mask `#F0E9D8` |
| Fire, hazards | `#C62709` `#D93F08` `#F57A05` `#FC9D0B` `#FEE885` |

### 4.3 Environment palettes

| Subject | Ramp |
|---|---|
| Night sky (zenith → horizon) | `#0C0A1C` `#120F28` `#1A1536` `#241C46` `#322656` `#443264` `#5A4070` `#704E76` |
| Moon | cream disk `#EEE8D0` with maria `#D4CEBA` `#C4BEAE`. Soft halo dithered into the sky |
| Mountains / Fuji | `#262246` `#3A3361` `#463E70` `#544474` `#645280`, snow `#B2BADB` |
| Castle & town silhouettes | `#18142A` `#221E3A` `#2E2846` `#363054`, lit windows `#E2BE60` `#DE6242` |
| Bamboo | `#10121E` `#18242E` `#1C2E32` `#283C40` `#324848` |
| Courtyard (Stage 03) | `#1A162E` `#28263A` `#3A344E` `#423664` `#504271`, temple pillars `#5C2226`, lit shōji `#ECAA5C` |
| Tiles: earth + moss | `#14111C` `#382828` `#4E3830` `#644A3A`, moss `#30513D` `#5C844E` `#85A664` |
| Tiles: ishigaki stone | `#22202E` `#59586A` `#6A6C7E` `#7A7887` `#8A8C9E` `#9F9DAC` |
| Tiles: kawara roof | `#222434` `#383C54` `#4F5570` `#6C7290` `#797F9E` |
| Wood planks | `#7C5E3C` `#B89460` `#D6B680` |
| Torii vermilion | `#5C1E1C` `#8A2C24` `#B63E2C` (black kasagi top beam) |
| Chōchin paper lantern | `#963A28` `#CE5C34` `#F08C48` `#FFC678` |

### 4.4 UI palette (`Tools/ArtGen/edo_ui.py`)

Ink `#14111C` / `#2E2838` · washi paper `#D6C8A8` `#E2D5B6` `#ECE2C6` `#F4ECD4` · lacquer frame `#1E1214` `#46221E` · gold `#C49840` `#ECC868` · vermilion `#8C201C` `#C43424` `#E8603C` · matcha `#789E40` `#ACCA66`. Font: **Edo Pixel** (`Art/UI/Font_EdoPixel.ttf`), size 8 or 12 only.

---

## 5. Characters

### 5.1 Player: the white-haired ninja (current redesign)

Reference: `Assets/_Project/Art/Characters/Player/Redesign/`, `Docs/Characters/PlayerNinjaRedesign/README.md`, `ninja-art-hd/` in project files.

**Identity**

- Young, slender, athletic shinobi. 111 px tall at PPU 52.
- **Hair:** voluminous, spiky, swept-back **white** hair with lilac-grey shading and 5–7 sharp spikes, plus a loose strand over the brow. It is the brightest mass on the body and identifies him at any size.
- **Face:** **black cloth mask** from the nose down. Only the eyes and a strip of skin show. The eyes are narrow and calm.
- **Outfit:** charcoal shinobi shōzoku. Sleeveless or short-sleeved top with a **grey armored shoulder guard on the near shoulder**, bare toned arms, **wine-red cross-strap** over the chest, **wine-red obi** with long sash tails at the hip, and loose charcoal hakama-style trousers bloused at the shin.
- **Wraps:** black wrist guards with wine-red bands; wine-red bands under the knees.
- **Feet:** black shin guards; straw-soled sandals with bare toes.
- **Katana:** worn **horizontally across the back of the hips**: black lacquer saya with a brass end cap, white-and-black wrapped hilt with a brass tsuba, pointing forward on the right. The blade, when drawn, is pale steel.
- **Note:** the older procedural sprite (96×64, red scarf, makimono on the back, PPU 16) is **legacy**. Do not use it as a style reference for new art.

**Motion vocabulary**

| Move | Look |
|---|---|
| Idle "Breath" | Calm standing pose, hands near the obi. 8 frames / 2400 ms loop with a 1 px breathing rise. Feet never move. |
| Run | Strong forward lean, arms pumping, sash tails and hair streaming back. 8 × 90 ms. Contact frames 0 and 4. |
| Jump / Fall / Land | One-knee tuck on the rise, open arms on the fall, a 5-frame landing squash. Landing smoke is a separate sprite. |
| Double jump | Full **forward somersault** drawn into the sprites (10 frames, 128×160). No engine rotation. |
| Dash | Vanish into a dark silhouette plus a small foot smoke, reappear and brake. The silhouette stays fixed at the departure point. |
| Katana combo | **3 hits**: Attack1 horizontal cut, Attack2 rising cut, Attack3 forward multi-slash. Then Sheathe and ReturnIdle. 256×192 frames with **separate front and back slash layers** (`*_FXFront_Sheet`, `*_FXBack_Sheet`). |
| Hand seals | Enter, hold, one gesture per direction tap, exit. 128×144. |
| Ninjutsu: **Gama** | A ground-palm cast summons a giant brown toad wearing a twisted rope collar, with summoning smoke and a ground impact. |
| Ninjutsu: **Kuji** | Eye-level draw, then a backward jumping slash. **5 curved vertical + 4 horizontal** blue cut sprites. |
| Hurt / Death | Separate sheathed and drawn hurt sets. Death collapses forward. |

### 5.2 Ashigaru: spear foot soldier (common enemy)

Reference: `Assets/_Project/Art/Characters/Enemies/Yari/Ashigaru/`, `Docs/Characters/Enemy_Ashigaru.md`.

- Stocky foot soldier, 111 px tall at PPU 48. Wide, low stance. Faces right.
- **Jingasa:** wide conical hat in **rust-brown lacquer** with a brass rim. It shades the face, so only the chin shows.
- **Hood:** navy cloth hood/neck cover.
- **Armor:** rust-red lacquered **lamellar** cuirass and tassets studded with rows of **brass rivets and lacing dots** (the key texture).
- **Lower body:** navy wide trousers with folds; **cream leg wraps** with brown cross-binding (a strong light accent at the shins); black tabi.
- **Weapon:** **yari**, a long dark-wood shaft held horizontally at waist height with both hands, a brass collar, and a large polished steel leaf blade. The spear roughly doubles the sprite's width.
- **Readability:** the cone hat triangle plus the horizontal spear line. Telegraph = pull the spear back. Thrust = full reach.

### 5.3 Kumigashira: squad leader (elite variant)

Reference: `Docs/Characters/Enemy_Kumigashira.md`, `enemy-art/` in project files.

- Same body, pose and size as the Ashigaru, so players read "same army, higher rank".
- Rank is shown by additions only:
  - a **sashimono banner** on a back pole (crimson cloth, gold mon circle);
  - a **gold mon and finial** on the jingasa;
  - a **jūmonji-yari** (cross-shaped spear head) with a red tassel;
  - deeper crimson lacquer, darker navy and brighter gold trim.
- Telegraph adds a **spear-tip flash**. Signature attack: *Sandanzuki*, three rapid thrusts plus a rising sweep.

> **Variant rule:** a new elite or variant keeps the base enemy's silhouette and pixel size, and changes **color depth plus 1–3 rank props** (banner, crest, weapon head). Never redesign the body.

### 5.4 Kagemusha: the body-double warlord (Stage 03 boss)

Reference: `Assets/_Project/Art/Characters/Enemies/Katana/Kagemusha/`, `Docs/Characters/Boss_Kagemusha.md`, `Docs/Characters/Kagemusha_Moveset.md`.

**Theme: real vs. false.** He is a calm impostor playing a lord's role. The mask and the doubled crest carry the theme.

**Phase 1–2 (armored), ≈ 141 px / 2.9 u:**

- **Kabuto:** black lacquer helmet with a large **gold maedate of two offset half-suns** (a split crescent).
- **Mask:** **ivory menpō/noh-like mask** with dark eye slits and a diagonal crack. It is the brightest point on the body.
- **Armor:** black-lacquer plates with **gold edging and gold lacing dots**, huge ō-sode shoulder plates. Chest crest is **two overlapping diamonds**.
- **Jinbaori:** crimson, split, short, with a gold scroll motif at the hem.
- **Lower body:** dark slate hakama, black shin guards, cream leg wraps with black cross-tie.
- **Weapons:** **ōdachi** (very long, slightly curved) held two-handed, low and forward, with a gold tsuba. Wakizashi sheathed at the far hip.

**Phase 3 (armor broken), ≈ 128 px:**

- Armor and helmet gone. The **ivory mask stays**.
- **Black topknot ponytail**, indigo-grey robe, **wine-red obi and collar**, the same ōdachi.
- Leaner and faster: forward-leaning run, the sash tail and hair trailing.

**Phase 2 decoys** use exactly the same sprite and tint. Only the real one casts a floor shadow. Never give decoys a different color, crest or mask.

**Boss FX language:** directional nodachi slash trails that fade in 140–200 ms; a **power-up aura** before the Tempest Barrage; **blue-white wind-blade projectiles**; red pulsing **danger zones** on the floor; smoke teleport puffs; falling paper lanterns that burst into fire (`#C62709` → `#FEE885`).

### 5.5 Other roster (for consistency)

- **Samurai** (`Enemies/Katana/Samurai/`): legacy 96×64 PPU 16 procedural sprite. Black ō-yoroi with orange-red hi-odoshi lacing, gold kuwagata horns, red menpō with a white moustache. Redraw at HD tier before using it as a style reference.
- **Future enemies** (`CLAUDE.md` §1.4): ronin, rival ninja (shuriken thrower), yōkai. Use the same HD tier, outline and lighting. A rival ninja must **not** share the hero's white hair or wine-red, so use desaturated olive or grey and a different hood shape.

---

## 6. Environment

Reference: `Docs/Environment/Edo_Environment.md`, `Docs/Environment/img/`, `edo-environment/` in project files.

### 6.1 Parallax structure (back → front)

| Layer | Content | Scroll factor X / Y |
|---|---|---|
| `BG_Sky_Moon` | Dithered indigo→mauve gradient, sparse stars, large full moon at the upper right | 1 / 1 (camera-locked) |
| `BG_Clouds` | Thin flat plum cloud bands, one crossing the moon | 0.95 / 0.97 (drifts 0.12 u/s) |
| `BG_Mountains` | Snow-capped **Mt. Fuji** plus far ridges, low mist | 0.9 / 0.94 |
| `BG_CastleSilhouette` | 3-tier **tenshu** on a hill, matsu pines, machiya town line with tiny lit windows | 0.75 / 0.86 |
| `BG_Bamboo` | Near dark bamboo clumps | 0.5 / 0.72 |

Layers are **480 px wide and tile seamlessly horizontally**. Near layers are 360 px tall (90 px of bottom overscan). Backgrounds are **flat, low-contrast silhouettes with 3–5 values**. No outlines. Detail only where the moon light catches edges.

### 6.2 Stage themes

| Stage | Mood | Key motifs |
|---|---|---|
| **01 Castle Gate (night castle)**, Journey | Cold, tall, stone and roof | Moat, **ishigaki** curved stone walls, Ōte-mon gate, kawara roofs to run across, Ninomaru garden with stepping-stone pond, arched bridge and tea house, 4-floor tenshu interior with wooden floors, chōchin and tōrō light pools |
| **02 Bamboo Forest**, Purge | Dense, green-black, hidden | Tall bamboo trunks (dark teal), earth and moss ground, yagura watchtower, abandoned temple camp, moat bridge, torii exit sealed with an ofuda talisman |
| **03 Kagemusha Courtyard ("storm courtyard")**, Boss | Ceremonial, tense, wind-swept | Dark stone courtyard, far bamboo canopy, **honden** main hall with crimson pillars and lit shōji, plastered courtyard wall with a row of stone tōrō, kekkai barrier gate, rope-hung lanterns that fall and burn, torii exit. The storm is carried by wind slashes, thunder and taiko in the audio, and flying debris. Rain streaks or lightning flashes may be added as separate overlay layers, never baked into the backdrop. |

### 6.3 Tiles and props

- **Tiles:** 16×16 with a 1 px extruded border. "Blob 47" autotile layout shared by Earth, Ishigaki and Kawara. Flat collision top. Grass and moss tufts sit on the top edge only. One-way **wood planks** are a separate 4-piece set.
- **Props** (PPU 16, bottom pivot): hokora shrine 40×48 (checkpoint, stone base, kawara roof, kōshi lattice, shimenawa + shide), chōchin 12×22 (top pivot, hangs), tōrō 18×32 (kasuga stone lantern), torii 72×72 (vermilion, black kasagi), makibishi caltrops, bamboo trapdoor, swinging log, wara-ningyō straw dummy.
- Light sources are **painted warm in the sprite**. Real glow comes from Unity Light2D, so do not paint big halos into props.

---

## 7. Edo authenticity checklist

Use only Edo-appropriate objects. Common swaps:

| Generic game thing | SecretMission version |
|---|---|
| Wall / floor | Wooden castle, ishigaki stone, kawara tile roof, tatami, nightingale floor |
| Torch / light | Chōchin paper lantern, tōrō stone lantern, andon |
| Health potion | Sake flask, onigiri rice ball |
| Stamina | Green tea, dango |
| Coins | Mon (holed copper coin), koban (oval gold) |
| Spikes | Makibishi caltrops |
| Checkpoint | Hokora shrine, jizō statue |
| Exit | Torii gate, secret passage |
| UI | Washi paper, makimono scroll, sumi-e ink brush, vermilion hanko seal |

❌ Never: guns (except period tanegashima matchlocks, if ever approved), European armor or castles, treasure chests, red RPG potion bottles, medieval torches, modern text or logos, Chinese or Korean costume mix-ups, readable fake kanji (use abstract mon symbols instead).

---

## 8. Animation conventions

| Rule | Detail |
|---|---|
| Timing | **Per-frame milliseconds**, not a global FPS. Timing lives in each set's JSON (`Animations.json`, `Enemy_*_Animations.json`, Kagemusha moveset JSON). |
| Strips | One animation = one horizontal strip of equal-size frames, numbered `_0…N`. |
| Ground lock | The foot or ground row is identical across a clip. Idle feet never move; breathing is a 1 px upper-body shift. |
| Pose matching | The last frame of clip A equals the first frame of clip B at every transition (Idle→Telegraph→Attack→Recover→Idle), so switching never pops. |
| Attacks | Telegraph (readable, ≥ 500 ms for enemies) → 1 sharp release frame (33–80 ms) → held follow-through. About three key poses per swing: wind-up, cut-through, follow-through. |
| FX layers | Slashes, smoke, aura and projectiles are **separate sprites/sheets**, aligned to the same canvas and pivot as the body. |
| No root motion | Movement comes from physics. Sprites animate in place. Jump arcs and dash travel are preview-only. |
| Typical counts | Idle 6–8 · Walk/Run 8 · Turn 3 · Telegraph 4 · Attack 4–12 · Recover 4 · HurtLight 3 · HurtHeavy 4 · Death 6–8 |

---

## 9. Prompt templates

Fill the `{…}` fields. Always append the **Style Core** (§1.2) and the **Negative prompt** (§1.3).

### 9.1 System prompt for an LLM that writes art prompts

```
You write prompts for pixel-art game assets for "SecretMission", a 2D side-scrolling
Edo-period Japan ninja platformer. Follow these rules exactly:
- Side view, character faces RIGHT, full body, feet on a flat ground line, transparent bg.
- HD pixel art: humanoid ~110–140 px tall (boss ~140 px), 1 px dark plum outline #130B16,
  hue-shifted 4–6 color ramps, top-right moonlight, no anti-aliasing, no gradients.
- Night palette: indigo/plum world (#0C0A1C–#5A4070); warmth only for lanterns, fire,
  crimson lacquer (#7C2E24/#922730), gold (#C49840/#F2BB42) and skin.
- Color ownership: hero = charcoal + wine-red (#663845) + white hair; enemy army = rust/
  crimson lacquer + navy + brass; hazards = vermilion/fire; hero slashes = cyan-white;
  ninjutsu = saturated blue.
- Everything must be historically Edo Japanese; no Western/modern objects, no fake text.
- Output: (1) a positive prompt, (2) the negative prompt, (3) target canvas size, PPU,
  pivot and frame count, (4) a one-line note on what makes the silhouette readable.
```

### 9.2 New enemy (base design sheet)

```
{Style Core}
Subject: {enemy name}, an Edo-period {role, e.g. "ronin swordsman"} enemy for a ninja
action platformer. {build: stocky/lean/hulking}, about {110–130} px tall in a {320x192}
canvas. Costume: {main garment} in {primary ramp}, {secondary garment} in {secondary
ramp}, accents in {brass/gold/cream}. Weapon: {weapon}, held {how}, steel blade with a
1 px outline. Readable silhouette feature: {hat/crest/weapon shape}. Idle combat stance,
weight low, facing right.
Palette limited to: {6–12 hex codes from §4}.
```

### 9.3 Elite variant of an existing enemy

```
{Style Core}
Same character, same pose, same pixel size and outline as the attached {base enemy}
sprite. Change ONLY: deepen the lacquer to {#681B23/#811E27}, brighten the trim to gold
{#DB9C39/#F6C440}, add {sashimono banner with a gold mon / crest on hat / ornate weapon
head with a red tassel}. Keep the body, proportions, face coverage and leg wraps identical.
```

### 9.4 Animation strip

```
{Style Core}
Horizontal sprite strip, {N} frames, each {W}x{H} px, character {name} performing
{action}. Feet stay on the same ground row in every frame (y = {ground px}); no camera
movement; weapon trails NOT included (separate FX layer). Key poses: frame {a} wind-up,
frame {b} release (smear allowed), frames {c–d} follow-through. Consistent palette and
outline across all frames. Even spacing, no gaps between frames, transparent background.
```

### 9.5 Boss

```
{Style Core}
Boss character, Edo-period {concept}, ~140 px tall on a 416x272 canvas, broad
imposing silhouette 1.3x the player's height. Signature: {mask/crest/weapon}.
Palette: black lacquer #211D22 #362F39 #3E3C49 #554E59, crimson #642128 #922730,
gold #DC952D #F2BB42, ivory #F5E9B5. One bright focal point on the head ({mask}).
Weapon reach clearly longer than a samurai's. Calm, menacing idle stance facing right.
Provide a second "phase 3" version: {what breaks or changes}, same identity markers kept.
```

### 9.6 Parallax background layer

```
2D pixel art parallax background layer, 480x{270 or 360} px, seamless horizontal tile
(left and right edges match), Edo-period Japan at night, {layer content: e.g. "far
bamboo forest canopy with mist at the base"}. Flat silhouette shapes, 3–5 values only,
no outlines, ordered 4x4 Bayer dithering for gradients only, moonlight catching
top edges from the upper right. Palette: {sky/mountain/bamboo/courtyard ramp from §4.3}.
Tiny warm accents only for lit windows/lanterns ({#E2BE60}, {#ECAA5C}).
Transparent above the silhouette.
```

### 9.7 Tile set

```
16x16 pixel art terrain tiles for an Edo-period Japanese platformer, {material:
ishigaki stone wall / kawara roof / earth with moss / castle wood floor}, night lighting
from the upper right, dark outline #14111C on exposed edges only, palette {§4.3 ramp},
top edge {grass tufts / flat stone cap / round tile ends}, seamless when tiled,
blob-47 autotile layout, no perspective, no gradients.
```

### 9.8 Prop / pickup

```
{Style Core, but "object" instead of "character"}
Single prop: {Edo object, e.g. "onigiri rice ball wrapped in nori"}, {W}x{H} px at PPU 16,
bottom-center pivot (top-center for hanging lanterns), 1 px #14111C outline, palette from
§4.3, readable at 1x on a dark indigo background, no glow halo (lighting is added in-engine).
```

### 9.9 VFX

```
Pixel art VFX sprite strip, {N} frames, {W}x{H} px, transparent, for an Edo ninja game:
{katana arc / smoke puff / wind blade / fire burst}. Colors: {cyan-white #537A85→#F6FBFC
for hero slashes | blue #2B81B2→#FFFFFF for ninjutsu | grey-lilac smoke #5F5F6C→#E7DDD9
| fire #C62709→#FEE885}. Crisp pixel clusters, 2–3 alpha steps max (≤65% for trails),
fast attack then a 3–5 frame dissipate, no character in the frame.
```

### 9.10 UI element

```
Pixel art UI {panel/button/icon} for an Edo-period game, washi paper fill #E2D5B6 with
subtle fiber texture, black-red lacquer frame #1E1214/#46221E, gold corner trim #C49840,
vermilion seal accent #C43424, sumi ink line #14111C, 9-slice friendly borders, sized for
a 480x270 reference canvas, integer scale only.
```

---

## 10. Reference images

Repository paths are relative to the repo root. Project-files paths are in the project's shared folder.

| What | Repository | Project files |
|---|---|---|
| Lineup + palettes (this guide) | `Docs/ArtStyle/img/StyleGuide_Lineup.png`, `StyleGuide_Palettes.png` | `art-style-guide/` |
| Ninja redesign sheets | `Assets/_Project/Art/Characters/Player/Redesign/*_Sheet.png`, `frames/`, `effects/`, `projectiles/` | `ninja-art-hd/Player_Ninja_ContactSheet.png`, `Player_Ninja_Design.png`, `Ninja_HD_Expressions.png`, `Ninja_HD_vs_Ashigaru.png` |
| Ninja palette ramp | `…/Player/Redesign/reference/IdlePalette.png` (61 colors) | — |
| Ninja move previews | `Docs/Characters/PlayerNinjaRedesign/*.gif`, `*_Preview.html` | `ninja-art-hd/*.gif` |
| Ashigaru | `Assets/_Project/Art/Characters/Enemies/Yari/Ashigaru/`, `Docs/Characters/img/Ashigaru/` | — |
| Kumigashira | `…/Enemies/Yari/Kumigashira/`, `Docs/Characters/img/Kumigashira/` | `enemy-art/Enemy_Kumigashira_ContactSheet.png`, `Enemy_Kumigashira_VsAshigaru.png` |
| Kagemusha | `…/Enemies/Katana/Kagemusha/Boss_Kagemusha_Idle_PixelArt.png` (hero concept), `Boss_Kagemusha_*.png`, `Docs/Characters/img/Kagemusha/` | — |
| Samurai (legacy) | `…/Enemies/Katana/Samurai/` | `samurai-art/` |
| Backgrounds | `Assets/_Project/Art/Environment/Backgrounds/`, `Docs/Environment/img/Edo_Background_Layers.png`, `Kagemusha_Courtyard_Layers.png` | `edo-environment/Edo_Background_Layers.png`, `Edo_Environment_Demo.png` |
| Tiles & props | `Assets/_Project/Art/Environment/Tilesets/`, `Props/`, `Docs/Environment/img/Tileset_*_Reference.png`, `Prop_Lights_Preview.png` | `edo-environment/Prop_Hokora_Preview.png` |
| In-game look | — | `08_stage02_gate.png`, `11_stage02_start.png` |
| UI | `Assets/_Project/Art/UI/`, `Docs/UI/img/UI_Preview.png` | `ui/UI_Preview.png`, `ui/Font_EdoPixel_Preview.png` |

---

## 11. Acceptance checklist (before an AI image becomes a game asset)

- [ ] Downscaled with **nearest-neighbor** to the exact target canvas; no blurry or semi-transparent edge pixels on the body (alpha is 0 or 255).
- [ ] Palette snapped to the ramps in §4: ≤ about 24 colors per character frame, no stray near-duplicates.
- [ ] 1 px dark plum outline, consistent thickness; no double outlines.
- [ ] Faces right, feet on the ground row, pivot matches §2.3, the same ground row in every frame.
- [ ] Silhouette test: it reads as a filled shape and is distinct from the other cast members.
- [ ] Color ownership respected (hero wine-red vs. enemy crimson vs. hazard vermilion vs. slash cyan vs. ninjutsu blue).
- [ ] Edo authenticity (§7); no fake text.
- [ ] FX on separate layers; no glow baked into the body.
- [ ] Sheet is a horizontal strip with a `.meta` (Point, no compression, no mipmaps, correct PPU) and a timing JSON with per-frame ms.
- [ ] Checked at 1× in the game over the dark background **and** over a light tile.

---

*The two reference boards are rebuilt from the shipped sprites with `python3 Tools/ArtGen/style_guide_boards.py`. When art changes, re-run it and re-measure the palettes in §4.*
