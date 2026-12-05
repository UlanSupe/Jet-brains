# UPDRAFT — арт: список и промпты

Весь текущий арт рисует `tools/make_art.py` (29 спрайтов: дух-планер с 3 кадрами, кольца, грозовая туча, облака, молния,
аврора, арка вершины, логотип, UI-панели и иконки). Его можно заменить на свой: положи PNG с тем же именем в
`Updraft/Assets/Updraft/Resources/Art/`, импорт настроится сам (1 юнит = ширина картинки, 9-slice для `ui_*`).
Ниже промпты, если захочешь перерисовать что-то вручную или через генератор. Порядок — по влиянию на впечатление судей.

Текущие имена файлов: `flyer_0..2`, `ring`, `ring_gold`, `storm_cloud`, `puff_0..2`, `bolt`, `sparkle`, `soft`, `streak`,
`aurora`, `summit_gate`, `sky_fade`, `ui_panel`, `ui_frame`, `ui_pill`, `ui_ring`, `icon_tail`, `icon_storm`, `icon_phone`, `logo`, `twister`, `react_fire`, `react_wow`, `react_heart`, `react_star`.

## Арт-библия (одна на всё)

- **Настроение:** восхождение на рассвете, переходящее в ночной космос. Чем выше слой, тем темнее, холоднее и «электричнее».
- **Палитра:** небо `#9FC4E8 → #0D0B24`, Tailwind — циан `#5EE1FF`, Storm — фиолет `#C77DFF`, золото `#FFD15A`, белый для героя.
- **Стиль:** плоские мягкие формы, лёгкое свечение (bloom в проекте уже включён), без контурной обводки, крупные читаемые силуэты.
  Экран стоит на стенде в 2–3 метрах от зрителя, поэтому мелкие детали не нужны.
- **Нельзя:** логотипы Cloud9 и Riot, персонажи и стиль Valorant/LoL. Всё оригинальное.
- **Формат:** PNG, прозрачный фон, sRGB, квадрат, объект по центру, pivot в центре.

**Общий префикс для промптов** (вставляй перед каждым):
> flat stylized 2D game sprite, soft gradients, subtle inner glow, no outline, clean silhouette, centered, transparent background, original design, no text, no logos —

| # | Файл | Размер | Что это |
|---|---|---|---|
| 1 | `flyer.png` | 256×256 | Герой: «Wisp», воздушный дух-планер, нос смотрит вверх |
| 2 | `thermal_ring.png` | 256×256 | Восходящий поток: кольцо, через которое пролетаешь |
| 3 | `storm_cloud.png` | 384×256 | Грозовая туча-препятствие |
| 4 | `puff_1..3.png` | 512×256 | Фоновые облака для параллакса (3 варианта) |
| 5 | `sky_layer_1..9.png` | 1080×1920 | Фоны слоёв (вертикальные, бесшовно стыкуются сверху и снизу) |
| 6 | `bolt.png` | 128×1024 | Вертикальная молния |
| 7 | `summit_gate.png` | 1024×512 | Арка «Cloud Nine» на вершине |
| 8 | `logo_updraft.png` | 2048×512 | Вордмарк UPDRAFT |
| 9 | шрифт | — | Заголовочный шрифт (OFL), например Exo 2 Black / Russo One; основной: Inter |

## Промпты

**1. Flyer (герой)**
> …a small luminous air spirit glider seen from behind, teardrop body with two swept-back translucent wings like a paper kite, white core with cyan (#5EE1FF) rim light, a faint comet tail, pointing straight up, readable at 64 px

Дополнительно 3 кадра анимации взмаха: `flyer_flap_1..3.png` (крылья вниз, середина, вверх).

**2. Thermal ring**
> …a ring of rising warm air, glowing cyan (#5EE1FF) torus with swirling wind streaks spiraling upward, bright inner edge, soft outer glow, hollow transparent center

Вариант `thermal_ring_gold.png`: то же самое золотом (#FFD15A), с искрами. Это «Golden Rings» из голосования.

**3. Storm cloud**
> …an angry compact thundercloud, deep violet (#3A2A5C) puffy body with magenta (#C77DFF) glow leaking from inside, two small crackles of lightning at the bottom edge, menacing but cute, wider than tall

**4. Background puffs**
> …soft distant cumulus cloud, very low contrast, white with pale blue shading, wispy edges, no hard shapes, meant for background parallax at 10% opacity

**5. Sky layers** (9 штук, одинаковая композиция, меняется атмосфера)
> vertical 9:16 sky background, flat stylized, seamless top and bottom edges, no horizon, {LAYER}

| Слой | {LAYER} |
|---|---|
| 1 Mistfield | pale morning mist, soft pastel blue, low fog bands |
| 2 Drizzle Deck | light rain streaks, silver-blue, small drops |
| 3 Cumulus Reach | big friendly cumulus towers, saturated sky blue |
| 4 Gale Shelf | stretched wind-torn clouds, diagonal streaks, steel blue |
| 5 Thunderhead | towering dark anvil clouds, distant violet flashes |
| 6 Hail Spire | icy crystalline cloud pillars, cold indigo, tiny hail sparkles |
| 7 Aurora Veil | green and violet aurora ribbons over deep purple |
| 8 Stratos | thin high-altitude haze, first stars, dark navy |
| 9 Cloud Nine | starry near-space, golden glowing cloud island at the top, magical summit |

**6. Bolt**
> …a single vertical lightning bolt, white-hot core, pale yellow (#FFF3B0) glow, jagged, branching slightly, fills the full height

**7. Summit gate**
> …a floating archway made of golden glowing cloud, stars inside the arch, celebratory, symmetrical, "finish line in the sky" feeling

**8. Logo**
> bold geometric wordmark "UPDRAFT", letters slightly rising left to right like an updraft, white with cyan-to-violet gradient underline wind stroke, esports title style, flat, transparent background

(Буквы в генераторах часто выходят кривыми, поэтому логотип лучше собрать руками из шрифта.)

## Звук (сейчас синтезируется в `Sfx.cs`)

Нужны 10 коротких WAV/OGG: `flap, ring, hit, zap, vote, spawn, tick, go, layer, end` и музыкальная петля на 75 секунд,
которая нарастает к концу. Подключаются через `Sfx.Override(key, clip)`.
