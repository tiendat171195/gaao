# Xem trước thú ngoài Unity

Vẽ mèo bằng đúng luật DNA + phong cách + nắn hình của game (`Scripts/Pet/Look`), đúng lưới FBX, đúng ảnh vùng lông và shader `PawAI/ModelSkin`
(dịch sang GLSL, tô bằng WebGL). **Không phải ảnh chụp Unity:** ánh sáng, bóng và hậu kỳ chỉ gần giống; bé đứng yên ở dáng nghỉ của model.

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

| Cảnh | Xem gì | Ảnh trong `Docs/art` |
|---|---|---|
| `ngau_nhien`, `ngau_nhien_cu` | 16 mã DNA, bản mới và bản cũ (bản cũ phải chụp bằng GLSL của shader trước 24/12) | `19_dna_truoc_sau.jpg` |
| `phong_cach`, `phong_cach_mat` | tự nhiên / dễ thương / ngầu / cả hai | `20_phong_cach_ngau_de_thuong.jpg` |
| `12_model` | cả 12 model mặc DNA | `21_12_model_meo_mac_dna.jpg` |
| `dang` | kiểu tai, kiểu đuôi, đầu / chân / độ mập | `22_gene_dang.jpg` |
