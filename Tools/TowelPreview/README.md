# Xem trước khăn lau ngoài Unity

Chạy đúng mã khăn của game (`Garden/Scenery/TowelMotion`) trên mèo thật của `Tools/PetPreview`, rồi vẽ bằng Blender. **Không phải ảnh chụp Unity.**

```bash
O=/tmp/pet
# 1. lưới mèo (chỉ chạy lại khi FBX đổi)
blender -b --factory-startup -P Tools/PetPreview/dump.py -- $O/mesh Cat_Baby Cat_Teen
# 2. mèo ngồi cho lau, 60 hình / giây
cat > $O/lau_Teen.json <<'S'
{"name":"lau_Teen","film":{"model":"Cat_Teen","seed":9,"fur":1,"fps":60,"to":5.5,"steps":[{"t":-1,"idle":"Sit","sec":9},{"t":1.0,"petted":1},{"t":4.6,"petted":0}]}}
S
dotnet run --project Tools/PetPreview -c Release -- $O/mesh $O/f $O/lau_Teen.json
# 3. khăn: in luôn chỗ da thò qua khăn, độ giãn vải, thời gian tính mỗi khung
dotnet run --project Tools/TowelPreview -c Release -- $O/f $O/mesh $O/k lau_Teen
# 4. vẽ các khung 6, 30, 44 (mỗi khung = 1/15 giây)
blender -b --factory-startup -P Tools/Blender/towel_film.py -- $O/f $O/k $O/ra lau_Teen '{"yaw":58,"pitch":40,"dist":3,"at":[0.1,0.28,0],"fov":28,"w":540,"h":960}' 6,30,44 --spp 24
```

Kịch bản tay (`Program.cs`): giây 0,8 nhấc khăn, chà qua lại, giây 4,6 thả.

Tên cảnh bắt đầu bằng `om_` = khăn ấm lúc bé ốm (tự lau 1 lượt từ giây 0,2), `ngu_` = bé ốm ngủ: đắp chăn từ giây 0,2, lau khăn ấm trên mặt chăn từ giây 3,6 (`"rest":"Curl"` trong `film` chọn kiểu nằm). Bé đứng: `"steps":[{"t":-1,"petted":0.3}]`, `"to":2.6`.
