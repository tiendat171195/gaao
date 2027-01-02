# Xem trước thú ngoài Unity

Vẽ mèo bằng đúng luật DNA + phong cách + nắn hình của game (`Scripts/Pet/Look`), đúng lưới FBX, đúng ảnh vùng lông và shader `PawAI/ModelSkin`
(dịch sang GLSL, tô bằng WebGL). **Không phải ảnh chụp Unity:** ánh sáng, bóng và hậu kỳ chỉ gần giống. Cảnh có khoá `film` thì chạy bộ chuyển động thật của game (`Scripts/Pet/Motion`)
và bọc da theo xương + trọng số đã sửa như lúc Unity nhập model.

## Chạy

Cần Blender, .NET 8, Node có Playwright và gói `three` (`npm i three` ở thư mục tạm). Đứng ở gốc repo, `O` là thư mục tạm ngoài repo:

```bash
O=/tmp/pet; mkdir -p $O
# 1. lưới + xương của model (chỉ chạy lại khi FBX đổi)
blender -b --factory-startup -P Tools/PetPreview/dump.py -- $O/mesh Cat_Baby Cat_Teen Cat_Adult_{Fire,Water,Light,Steel,Shadow} Cat_Ultimate_{Fire,Water,Light,Steel,Shadow}
# 2. shader → GLSL (chạy lại khi shader đổi)
python3 Tools/ShaderPreview/compile.py --out $O/glsl
# 3. dựng cảnh (chạy lại khi Scripts/Pet/Look đổi: build rồi chạy)
(cd Tools/PetPreview && dotnet build -c Release)
dotnet Tools/PetPreview/bin/Release/net8.0/PetPreview.dll $O/mesh $O/ra Tools/PetPreview/scenes/ngau_nhien.json
# 4. chụp: <cảnh>:main:<rộng>x<cao>
THREE_DIR=<nơi cài three> NODE_PATH=$(npm root -g) node Tools/TowerPreview/shot.js $O/ra $O/glsl ngau_nhien:main:2600x770
```

Biến môi trường: `NO_HEAD=1` = khớp đầu cũ của FBX (so trước / sau `HeadRig`), `OLD_RIG=1` = khớp chân cũ, `PET_FIXED=<thư mục>` = ghi xương + trọng số đã sửa cho `coat_masks.py`.

## File cảnh (`scenes/*.json`)

`cols` số cột, `gap` / `row` khoảng cách (m), `view: "face"` để cận mặt, `pets` là danh sách bé:

| Khoá | Nghĩa |
|---|---|
| `seed` | DNA ngẫu nhiên theo mầm (như game sinh) |
| `dna` | đặt thẳng từng gene, ví dụ `{"FurHue": 4, "Pattern": 1}` |
| `model` | tên model, mặc định `Cat_Teen`; hệ đọc từ tên (`Cat_Adult_Fire`) |
| `cute`, `cool` | phong cách 0..1 |
| `yaw` | xoay bé (độ) |
| `old` | vẽ theo cách cũ trước 24/12 (chỉ nhuộm 1 màu), để so sánh |
| `look`, `happy`, `tired`, `alert` | mắt: nhìn lệch `[ngang, dọc]` độ (bỏ trống = nhìn vào máy), độ vui / mệt / tỉnh táo 0..1 |

Đặt ở ngoài `pets`: `night: true` (trời tối, con ngươi nở), `high` (máy cao bao nhiêu mét, nhìn chếch xuống như ngoài vườn).

## Cảnh chuyển động (`film`)

`{ "name": "cao", "cols": 6, "face": 150, "film": { "model": "Cat_Teen", "at": [0.05, 0.2, 0.3], "steps": [ { "t": 0, "attack": "ClawSwipe", "windup": 0.31 } ] } }`

| Khoá trong `film` | Nghĩa |
|---|---|
| `model`, `seed`, `dna`, `cute`, `cool`, `fat`, `fit` | bé nào |
| `at` / `from`, `to`, `n` | các thời điểm (giây) xếp cạnh nhau trong 1 ảnh |
| `fps` + `to` | xuất từng khung `tên_0000` để ghép phim; `cam: [quanh, cao]`, `tall`, `follow` đặt ở ngoài `film` |
| `steps` | lệnh theo giờ: `speed`, `face` (đổi hướng đích ngay), `turn` (độ/giây), `sleep`, `sit`, `belly`, `guard`, `attack` + `windup` + `hold`, `jump`, `leap`, `perch`, `rest` (đổi kiểu nằm; trên nệm / ghế game chỉ dùng `Sphinx`, `Loaf`, `Curl`), `knead`, `emote`, `idle` + `sec` (`RollOver` = lăn ngửa), `chase` (±1 = đuổi đuôi bên trái / phải) |
| `supple` | 0 = dáng đi cũ, 1 = dáng dẻo (không ghi thì theo tuổi của model) |
| `child` | 1 = model Baby phóng to thành Child |
| `steps` ▸ `look` | mắt nhìn vào điểm `[x, y, z]`, `false` = thôi nhìn |
| `movie` | dùng với `at`: xuất từng mốc thành 1 cảnh riêng `tên_0000` thay vì xếp chung 1 ảnh |
| `rest` | ép kiểu nằm: `Sphinx`, `Loaf`, `Curl`, `Side`, `Belly` |
| `wind` | gió `[x, 0, z, sức]` |
| `solids` | vật cứng: `at`, `size`, `yaw` |
| `log` | in chỗ da lún sâu nhất vào vật / mặt đất ở từng thời điểm (mm) |
| `pops` | chỉ đo, không xuất cảnh: `POP` = khớp bật mạnh nhất trong 1 khung (mm) và cạnh lưới bị kéo giãn nhất; `SINK` = thân, đầu, chân, đuôi chìm sâu nhất dưới mặt đất và lúc cuối (âm = hở) |
| `hold` | dùng với `pops`: giây nằm yên để đo `GAP` = từng phần cách mặt đất bao nhiêu mm (`nếp` = da pha giữa chân và thân) |

Khoá `shake` (đặt ngoài `film`, chỉ đo, không xuất cảnh): da, đầu, tai, đuôi và ngọn lông rung nhanh (trên ~3,5 lần / giây) bao nhiêu mm khi bé đi đều.
Ví dụ `{ "name": "Teen", "film": { "model": "Cat_Teen" }, "shake": [ { "name": "v=1.25", "fps": 60, "speed": 1.25 } ] }`.

Biến môi trường khi đo: `EDGES=1` in các cạnh giãn nhất kèm trọng số, `TRACE=<xương>` in quãng đi từng khung quanh lúc bật, `JOINTS=1` in khớp đuôi và chân, `DEEP=1` in 10 đỉnh da chìm sâu nhất lúc `hold`.
Sửa `Scripts/Pet/Motion` xong nên đo lại `log` và `pops` trên cả 12 model: mắt thường không thấy khớp bật trong 1 khung hình trên ảnh tĩnh.

| Cảnh | Xem gì | Ảnh trong `Docs/art` |
|---|---|---|
| `ngau_nhien`, `ngau_nhien_cu` | 16 mã DNA, bản mới và bản cũ (bản cũ phải chụp bằng GLSL của shader trước 24/12) | `19_dna_truoc_sau.jpg` |
| `phong_cach`, `phong_cach_mat` | tự nhiên / dễ thương / ngầu / cả hai | `20_phong_cach_ngau_de_thuong.jpg` |
| `12_model` | cả 12 model mặc DNA | `21_12_model_meo_mac_dna.jpg` |
| `dang` | kiểu tai, kiểu đuôi, đầu / chân / độ mập | `22_gene_dang.jpg` |
| `phim_1` … `phim_4` | phim: đi và xoay trong gió, cào + vồ, cuộn tròn ngủ, ngửa bụng | `23_meo_cu_dong.mp4` |
| `gio_lang`, `gio_manh`, `gio_chay` | lông lúc lặng gió, gió mạnh, chạy | `24_long_bay.jpg` |
| `nam_*` | 5 kiểu nằm | `25_kieu_nam.jpg` |
| `cao_1` … `cao_3`, `nhay_*` | 3 đường cào, 2 kiểu nhảy | `26_cao_nhay.jpg` |

Đo dáng đi: `{ "name": "Teen", "gait": [1.06, 2.24], "film": { "model": "Cat_Teen" } }` in độ xoay của hông, eo, ngực, chân theo từng nhịp bước.

Thêm `"clip": "đường/dẫn.clip"` vào 1 cảnh thì ghi luôn lưới đã tạo dáng của từng khung hình, để `GardenShot -show -play -clips=thư mục` đặt bé vào vườn (màn pháo hoa). Các cảnh có `clip` chạy chung 1 lệnh, đứng ở gốc repo.
