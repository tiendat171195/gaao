# Nguồn âm thanh

File này do `Tools/AudioForge/credits.py` viết ra, đừng sửa tay. Mọi mẫu đều được dùng trong game bán tiền và **không bắt buộc ghi công** trong game; ghi ở đây để biết nguồn.

## Kho mẫu

| Kho | Giấy phép | Dùng cho |
|---|---|---|
| Gói npm [`game-sound-effects`](https://www.npmjs.com/package/game-sound-effects) 0.2.5: 606 tiếng của [Kenney](https://kenney.nl), phần còn lại từ các tác giả trên OpenGameArt và Freesound | CC0 1.0 | bước chân, va chạm, nước, lửa, chim, thú |
| Gói npm [`@fastmotion/sfx`](https://www.npmjs.com/package/@fastmotion/sfx) 0.7.0 | CC0 1.0 (tiếng), MIT (mã) | gió vút, lấp lánh, cú đập |
| Gói npm [`@wubbleai/community-sfx`](https://www.npmjs.com/package/@wubbleai/community-sfx) 0.1.0 | CC0 1.0 | nút bấm |
| Bộ nhạc cụ MuseScore_General (gói Debian `musescore-general-soundfont-lossless`) | MIT | mọi bản nhạc, nốt báo, đoạn thắng / thua |
| [Wikimedia Commons](https://commons.wikimedia.org) (từng bản ở bảng dưới) | CC0 hoặc phạm vi công cộng | tiếng mèo, cu gáy, cú |

**Nhạc nền** (Garden, GardenNight, Walk, Battle, Hunt, Boss) và các đoạn BossIn, Evolve, Fight, Lose, Win: tự soạn cho game trong `Tools/AudioForge/music/` và `sfx/r_stinger.py`, không lấy giai điệu của ai.

## Bản thu từ Wikimedia Commons

| Bản thu | Tác giả | Giấy phép | Dùng cho |
|---|---|---|---|
| [Cat hissing - Zabuhailo.wav](https://commons.wikimedia.org/wiki/File:Cat_hissing_-_Zabuhailo.wav) | Zabuhailo | CC0 | CatAttack |
| [Columba palumbus birdsong.ogg](https://commons.wikimedia.org/wiki/File:Columba_palumbus_birdsong.ogg) | Oona Räisänen (Mysid) | Phạm vi công cộng | Dove, Owl |
| [GettingOutImpatient.ogg](https://commons.wikimedia.org/wiki/File:GettingOutImpatient.ogg) | Heismark | Phạm vi công cộng | CatMew, CatMewSad |
| [Gurren einer Katze.ogg](https://commons.wikimedia.org/wiki/File:Gurren_einer_Katze.ogg) | User:Mattes | Phạm vi công cộng | CatChirp, CatMrr, CatTrill |
| [Meow of a Siamese cat - freemaster2.wav](https://commons.wikimedia.org/wiki/File:Meow_of_a_Siamese_cat_-_freemaster2.wav) | freemaster2 | CC0 | CatRefuse |
| [Meow of a pleading cat.oga](https://commons.wikimedia.org/wiki/File:Meow_of_a_pleading_cat.oga) | Heismark | Phạm vi công cộng | CatMeow, CatMewSad, CatYawn |
| [NoTrip.ogg](https://commons.wikimedia.org/wiki/File:NoTrip.ogg) | Heismark | Phạm vi công cộng | CatAttack, CatHurt, CatMeow, CatMeowAsk, CatMew, CatRefuse, CatTrill, CatYawn |
| [Tomcat calling.webm](https://commons.wikimedia.org/wiki/File:Tomcat_calling.webm) | Drummyfish | CC0 | CatYowl |
| [Whiskers' purr edit.ogg](https://commons.wikimedia.org/wiki/File:Whiskers%27_purr_edit.ogg) | Adam Cuerden, edited by X! | Phạm vi công cộng | CatMrr, Purr |

## Từng tiếng

| Tiếng | Mẫu |
|---|---|
| Anvil | Fast Motion: impact-heavy-hard; Kenney: impactMetal_heavy_001, impactMetal_light_000, impactMining_002; OpenGameArt: clang-1, clang-4 |
| BallBounce | Kenney: impactSoft_medium_000, impactSoft_medium_002, impactSoft_medium_004; OpenGameArt: drum-1, pop-5 |
| BirdA | OpenGameArt: forest-1 |
| BirdB | OpenGameArt: bird-5, forest-1 |
| BirdC | OpenGameArt: bird-1, bird-2, bird-3 |
| BiteCrisp | OpenGameArt: eat-2, eat-3, eat-5, twig_snap-2 |
| BiteDry | Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, impactSoft_medium_000; OpenGameArt: eat-1, eat-2, eat-4, eat-5, twig_snap-1 |
| Block | Fast Motion: impact-medium-firm; Kenney: impactMetal_medium_000, impactMetal_medium_001, impactMetal_medium_002, impactPlate_medium_000, impactPlate_medium_001, impactPlate_medium_002 |
| Boing | OpenGameArt: pop-5 |
| Boom | Fast Motion: impact-deep-hard; OpenGameArt: campfire-3, drum-3, ground_slam-1, ground_slam-3, thunder-1 |
| Boop | MuseScore: nhạc cụ 108; Wubble: organic/press |
| BossIn | dựng bằng máy (không dùng mẫu) |
| Bowl | Kenney: impactWood_light_002 |
| Breeze | OpenGameArt: leaves-2, wind-4 |
| Bubble | Fast Motion: pop-medium-bubble, pop-small-bubble; OpenGameArt: bubbles-2, bubbles-3, bubbles-5 |
| BushRustle | Kenney: footstep_grass_000, footstep_grass_001, footstep_grass_002, footstep_grass_003; OpenGameArt: leaves-2, leaves-4, leaves-5 |
| CatAttack | Commons: Cat_hissing_Zabuhailo.wav, NoTrip.ogg |
| CatChirp | Commons: Gurren_einer_Katze.ogg |
| CatGrumble | OpenGameArt: cat-2, cat-3 |
| CatHurt | Commons: NoTrip.ogg |
| CatMeow | Commons: Meow_of_a_pleading_cat.oga, NoTrip.ogg |
| CatMeowAsk | Commons: NoTrip.ogg |
| CatMew | Commons: GettingOutImpatient.ogg, NoTrip.ogg |
| CatMewSad | Commons: GettingOutImpatient.ogg, Meow_of_a_pleading_cat.oga |
| CatMrr | Commons: Gurren_einer_Katze.ogg, Whiskers_purr_edit.ogg |
| CatRefuse | Commons: Meow_of_a_Siamese_cat_freemaster2.wav, NoTrip.ogg |
| CatTrill | Commons: Gurren_einer_Katze.ogg, NoTrip.ogg |
| CatYawn | Commons: Meow_of_a_pleading_cat.oga, NoTrip.ogg |
| CatYowl | Commons: Tomcat_calling.webm |
| ChewDry | Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003, impactSoft_medium_004; OpenGameArt: eat-1, eat-2, eat-3, eat-4, eat-5 |
| ChewSoft | Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003; OpenGameArt: drink-1, drink-3, squish-3, squish-4, squish-5 |
| ChimeTube | MuseScore: nhạc cụ 14, nhạc cụ 9 |
| Claw | Fast Motion: impact-medium-hard, swish-hard, zip-in-hard, zip-out-hard; Kenney: knifeSlice, knifeSlice2; OpenGameArt: slap-1 |
| CoinGain | Fast Motion: shimmer-short-sparkle; Kenney: handleCoins2; MuseScore: nhạc cụ 9 |
| CoinSpend | Kenney: handleCoins; MuseScore: nhạc cụ 12 |
| Combo2 | Fast Motion: shimmer-short-sparkle; MuseScore: nhạc cụ 12, nhạc cụ 9 |
| Combo3 | Fast Motion: shimmer-short-sparkle; MuseScore: nhạc cụ 12, nhạc cụ 9 |
| Combo4 | Fast Motion: shimmer-short-sparkle; MuseScore: nhạc cụ 12, nhạc cụ 9 |
| Combo5 | Fast Motion: shimmer-short-sparkle; MuseScore: nhạc cụ 12, nhạc cụ 9 |
| CountBeat | MuseScore: nhạc cụ 12, nhạc cụ 45, trống |
| Counter | Fast Motion: shimmer-medium-sparkle; Kenney: drawKnife1, impactMetal_light_000, impactMetal_light_003; MuseScore: nhạc cụ 9 |
| Creak | Kenney: creak1, creak3, doorOpen_2 |
| DarkWhoosh | Fast Motion: bass-rumble-short, reverse-whoosh-medium-strong, whoosh-slow-hard; OpenGameArt: portal-4 |
| Dash | Fast Motion: whoosh-fast-medium, zip-out-medium; Kenney: footstep_grass_000, footstep_grass_001, footstep_grass_002 |
| Dig | Kenney: footstep_snow_000, footstep_snow_001, footstep_snow_002; OpenGameArt: dig-1, sprinkle-1 |
| Discover | MuseScore: nhạc cụ 46, nhạc cụ 49, nhạc cụ 8 |
| Dove | Commons: Columba_palumbus_birdsong.ogg |
| DrawOk | Fast Motion: swish-soft; MuseScore: nhạc cụ 12, nhạc cụ 8 |
| Drum | MuseScore: nhạc cụ 116, nhạc cụ 47; OpenGameArt: drum-2 |
| Evolve | dựng bằng máy (không dùng mẫu) |
| Fight | dựng bằng máy (không dùng mẫu) |
| FireRoar | Fast Motion: whoosh-medium-hard; OpenGameArt: campfire-2, whoosh-3 |
| Firework | Fast Motion: celebration-fireworks; OpenGameArt: campfire-2 |
| Flutter | OpenGameArt: wing_flap-2 |
| Frog | OpenGameArt: frog-3 |
| Fuse | OpenGameArt: campfire-3, spray-1 |
| GlowNote | MuseScore: nhạc cụ 11, nhạc cụ 8 |
| Guard | Fast Motion: impact-medium-soft, transform-grow; MuseScore: nhạc cụ 11 |
| Gulp | OpenGameArt: drink-2, drink-4 |
| Heal | Fast Motion: shimmer-medium-soft; MuseScore: nhạc cụ 46 |
| HitCrit | Fast Motion: impact-deep-hard, shimmer-short-sparkle; Kenney: impactGlass_heavy_003, impactPunch_heavy_000, impactPunch_heavy_001, impactPunch_heavy_002; OpenGameArt: bell-2, ground_slam-2, ground_slam-5 |
| HitHeavy | Fast Motion: impact-heavy-hard; Kenney: impactPlank_medium_001, impactPunch_heavy_000, impactPunch_heavy_001, impactPunch_heavy_002, impactPunch_heavy_003; OpenGameArt: ground_slam-1, ground_slam-3, wood_chop-4 |
| HitLight | Fast Motion: impact-medium-hard; Kenney: impactPunch_medium_000, impactPunch_medium_001, impactPunch_medium_002, impactPunch_medium_003; OpenGameArt: hammer-1, slap-1, whip-1 |
| JumpUp | Fast Motion: swish-soft, transform-stretch, whoosh-fast-soft; Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, footstep_grass_000, footstep_grass_001, footstep_grass_002 |
| KO | Fast Motion: cinematic-slam-big, faller-1s-strong; Kenney: impactPunch_heavy_001; OpenGameArt: ground_slam-1 |
| LampLight | MuseScore: nhạc cụ 8; OpenGameArt: spray-1 |
| LandHeavy | Kenney: footstep_grass_001, footstep_grass_002, footstep_grass_003, impactPunch_medium_000, impactPunch_medium_001, impactPunch_medium_002, impactSoft_heavy_000, impactSoft_heavy_001, impactSoft_heavy_004, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002 |
| LandSoft | Kenney: footstep_carpet_001, footstep_carpet_003, footstep_grass_000, footstep_grass_001, footstep_grass_002, footstep_grass_003, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003 |
| LapOne | OpenGameArt: drink-1, drink-2, drink-5, splash-4 |
| LevelUp | Fast Motion: shimmer-long-sparkle; MuseScore: nhạc cụ 12, nhạc cụ 48, nhạc cụ 9 |
| LieDown | Kenney: cloth1, cloth3, dropLeather, footstep_grass_001, footstep_grass_002, footstep_grass_003, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002 |
| LightHit | Fast Motion: shimmer-medium-bright, whoosh-fast-medium; MuseScore: nhạc cụ 9; OpenGameArt: chime-2 |
| Lose | dựng bằng máy (không dùng mẫu) |
| MonsterHurt | Kenney: impactPunch_medium_000, impactPunch_medium_001, impactPunch_medium_002; OpenGameArt: frog-4, squish-3, squish-4 |
| MonsterPop | Kenney: impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003, impactSoft_medium_004 |
| MonsterRoar | Fast Motion: bass-rumble-short; OpenGameArt: roar-2, roar-4, roar-5 |
| Note | MuseScore: nhạc cụ 12, nhạc cụ 8 |
| Owl | Commons: Columba_palumbus_birdsong.ogg |
| PageTurn | Fast Motion: props-page-turn; OpenGameArt: page_turn-3 |
| PatSoft | Kenney: impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003, impactSoft_medium_004 |
| Pecker | Kenney: impactWood_light_000, impactWood_light_001, impactWood_light_002, impactWood_light_003, impactWood_light_004, impactWood_medium_000, impactWood_medium_001, impactWood_medium_002, impactWood_medium_003, impactWood_medium_004 |
| Place | Freesound: porcelain-5; Kenney: bookPlace1, bookPlace2, impactWood_light_002 |
| PlantPop | OpenGameArt: leaves-1, pop-1, pop-2, pop-5, twig_snap-1 |
| Pounce | Fast Motion: whoosh-fast-medium; Kenney: footstep_grass_001, footstep_grass_002, footstep_grass_003, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002 |
| RageFull | Fast Motion: impact-deep-firm, riser-1s-strong, shimmer-medium-sparkle; MuseScore: nhạc cụ 61 |
| Rake | Fast Motion: writing-chalk-draw; OpenGameArt: leaves-5 |
| Rumble | OpenGameArt: bubbles-1, bubbles-4 |
| Scratch | OpenGameArt: pencil-1 |
| SealBreak | Fast Motion: impact-medium-hard, shimmer-short-bright; Kenney: impactGlass_medium_000, impactGlass_medium_003; MuseScore: nhạc cụ 9; OpenGameArt: dishes-2 |
| ShakeFur | Kenney: cloth1, cloth3 |
| ShakeWater | OpenGameArt: pour-1, rain-3, splash-1, splash-4, splash-5 |
| Shuffle | Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, footstep_grass_000, footstep_grass_001, footstep_grass_002, footstep_grass_003, impactSoft_medium_000, impactSoft_medium_002, impactSoft_medium_003 |
| Shutter | OpenGameArt: camera-2, camera-3 |
| Sigh | dựng bằng máy (không dùng mẫu) |
| Sniff | dựng bằng máy (không dùng mẫu) |
| Sparkle | Fast Motion: shimmer-short-bright; MuseScore: nhạc cụ 8 |
| SplashBig | Kenney: impactSoft_heavy_000; OpenGameArt: splash-1, splash-2, splash-3 |
| SplashSmall | OpenGameArt: splash-1, splash-2, splash-4, splash-5, swim-1 |
| Sprout | MuseScore: nhạc cụ 108; OpenGameArt: leaves-3, pop-5 |
| Star | Fast Motion: shimmer-short-sparkle; MuseScore: nhạc cụ 12, nhạc cụ 9 |
| StepDirt | Kenney: footstep_carpet_003, footstep_snow_000, footstep_snow_001, footstep_snow_002, footstep_snow_003, footstep_snow_004, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003 |
| StepGrass | Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, footstep_grass_000, footstep_grass_001, footstep_grass_002, footstep_grass_003, footstep_grass_004, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003, impactSoft_medium_004; OpenGameArt: leaves-1, leaves-3, leaves-5 |
| StepLeaves | Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, impactSoft_medium_000, impactSoft_medium_002, impactSoft_medium_003; OpenGameArt: leaves-1, leaves-2, leaves-4, leaves-5, twig_snap-2 |
| StepSand | Kenney: footstep_snow_000, footstep_snow_001, footstep_snow_002, footstep_snow_003, footstep_snow_004, impactSoft_medium_000, impactSoft_medium_001, impactSoft_medium_002, impactSoft_medium_003, impactSoft_medium_004 |
| StepStone | Fast Motion: click-tap-soft; Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, footstep_concrete_000, footstep_concrete_001, footstep_concrete_002, footstep_concrete_003, footstep_concrete_004, impactSoft_medium_000, impactSoft_medium_002 |
| StepWater | OpenGameArt: pour-1, splash-1, splash-4, swim-1 |
| StepWood | Kenney: footstep_carpet_000, footstep_carpet_001, footstep_carpet_003, footstep_wood_000, footstep_wood_001, footstep_wood_002, footstep_wood_003, footstep_wood_004, impactSoft_medium_000, impactSoft_medium_002 |
| StoneSet | Kenney: footstep_concrete_000, footstep_concrete_001, footstep_concrete_002, impactMining_000, impactMining_002, impactPlate_light_000 |
| StrokeFur | Fast Motion: foley-card-slide, foley-wood-slide; Kenney: cloth1, cloth3, cloth4 |
| Success | MuseScore: nhạc cụ 108, nhạc cụ 9 |
| Swallow | OpenGameArt: drink-2, drink-4 |
| Swish | Fast Motion: swipe-fast-firm, swish-medium, whoosh-fast-medium, whoosh-fast-soft |
| TearSoft | Kenney: cloth4, handleSmallLeather; OpenGameArt: paper-3, squish-4 |
| Throw | Fast Motion: whoosh-fast-medium, whoosh-medium-medium, whoosh-medium-soft |
| Thunder | Fast Motion: bass-rumble-short; OpenGameArt: electric-1, thunder-1 |
| Tick | Fast Motion: mechanical-switch-light; OpenGameArt: clock_tick-4 |
| Treasure | Fast Motion: shimmer-medium-sparkle; MuseScore: nhạc cụ 46, nhạc cụ 9 |
| UiClose | Fast Motion: swipe-fast-soft; MuseScore: nhạc cụ 108 |
| UiDeny | Fast Motion: notification-failure-knock; MuseScore: nhạc cụ 12 |
| UiOpen | Fast Motion: whoosh-fast-soft; MuseScore: nhạc cụ 108 |
| UiTap | Fast Motion: click-tap-soft; MuseScore: nhạc cụ 12 |
| UltCharge | Fast Motion: reverse-whoosh-medium-strong, riser-1s-strong; MuseScore: nhạc cụ 46; OpenGameArt: portal-2 |
| WaterDrop | OpenGameArt: bubbles-3, drink-5, pop-2, splash-4 |
| WaterHit | Fast Motion: whoosh-medium-hard; OpenGameArt: ocean_wave-3, splash-2, splash-3 |
| WaterPour | OpenGameArt: pour-1, splash-4, water_flow-2 |
| WaterStir | OpenGameArt: bubbles-1, swim-1 |
| WaveIn | Fast Motion: whoosh-medium-medium; MuseScore: nhạc cụ 116, nhạc cụ 60 |
| WhooshHeavy | Fast Motion: whoosh-fast-hard, whoosh-medium-hard, whoosh-slow-hard |
| WhooshQuick | Fast Motion: swish-hard, whoosh-fast-hard, whoosh-fast-medium, zip-in-hard, zip-out-hard |
| WhooshSpecial | Fast Motion: reverse-whoosh-short-strong, shimmer-medium-bright, whoosh-medium-hard; OpenGameArt: portal-3 |
| Win | dựng bằng máy (không dùng mẫu) |
| Wrong | Fast Motion: notification-failure-thud; MuseScore: nhạc cụ 12 |
| Zap | OpenGameArt: bell-2, electric-1, thunder-1, whip-1 |
| Loop/Bath | OpenGameArt: bubbles-3, swim-1, water_flow-2 |
| Loop/Crickets | OpenGameArt: crickets-1, crickets-2 |
| Loop/Leaves | OpenGameArt: leaves-2, leaves-5 |
| Loop/Pond | OpenGameArt: ocean_wave-1, splash-4, water_flow-2 |
| Loop/Purr | Commons: Whiskers_purr_edit.ogg |
| Loop/Rain | OpenGameArt: rain-1, rain-2, rain-3 |
| Loop/Sleep | dựng bằng máy (không dùng mẫu) |
| Loop/Stream | OpenGameArt: water_flow-1, water_flow-2 |
| Loop/Wind | OpenGameArt: wind-4 |
