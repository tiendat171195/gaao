# AudioForge — dựng âm thanh cho PawAI (GDD G73)

Máy dựng nằm ngoài Unity. Game chỉ dùng file OGG đã xuất ở `Assets/PawAI/Resources/Audio`; không cần chạy công cụ này để build game.

| Phần | Việc |
|---|---|
| `music/` | Soạn nhạc bằng nốt viết tay (`garden`, `night`, `walk`, `fight.py battle / hunt / boss`), chơi bằng fluidsynth + bộ nhạc cụ MuseScore, trộn, nối vòng khít |
| `sfx/r_*.py` | Công thức từng tiếng: `r_cat` mèo, `r_bird` chim, `r_move` chạm + di chuyển, `r_ui` phản hồi, `r_world` vườn, `r_battle` trận, `r_stinger` nhạc hiệu, `r_amb` tiếng lặp |
| `sfx/build.py` | Dựng công thức ra WAV |
| `export.py` | WAV → OGG vào game, tự ghi số bản vào `SoundBank.cs`, xoá OGG thừa |
| `check.py` | Đo từng file trong game: im, vỡ tiếng, vào trễ, cụt đuôi, loa điện thoại có nghe được không, chỗ nối vòng, các bản có to đều nhau không |
| `credits.py` | Viết `Docs/AUDIO_CREDITS.md` từ các mẫu đã dùng; dừng lại nếu có bản thu chưa rõ giấy phép |
| `ear.py` | Máy nghe hộ (YAMNet): tiếng này nghe giống cái gì |

## Chuẩn bị

`AUDIO_WORK` là thư mục làm việc ngoài repo, gồm:

- `npm/<gói>/package/…`: giải nén `game-sound-effects@0.2.5` vào `npm/game-sound-effects`, `@fastmotion/sfx@0.7.0` vào `npm/_fastmotion_sfx`, `@wubbleai/community-sfx@0.1.0` vào `npm/_wubbleai_community-sfx`
- `MuseScore_General_Full.sf2`: gói Debian `musescore-general-soundfont-lossless` (hoặc trỏ `AUDIO_SF2` tới file)
- `web/raw/`: bản thu từ Wikimedia Commons, tên và trang gốc ở `wiki_sources.json`
- `py/yamnet.tflite`, `py/yamnet_label_list.txt` (chỉ cần cho `ear.py`)

Cần `ffmpeg`, `fluidsynth`, Python 3 với `numpy scipy soundfile mido pyloudnorm pyworld` (`ai-edge-litert` cho `ear.py`).

## Làm lại một tiếng

```bash
export AUDIO_WORK=/đường/dẫn
cd Tools/AudioForge/sfx && python build.py r_cat CatMeow && cd ..
python export.py && python check.py && python credits.py
```


Thêm loài mới: chép `r_cat.py`, đổi nguồn, thêm mã tiếng vào `SoundBank.SoundId` và bộ tiếng của loài trong `PetVoices`.
