namespace PawAI.Battle
{
    /// <summary>
    /// Model ngoài cho quái săn + trùm (Hunyuan 3D, Docs/MODEL_GEN_PLAN.md): file Resources/Battle/Monsters/Mon_&lt;Loại&gt; (FBX), mặt trước nhìn +Z
    /// như file AI xuất. Game xoay mặt trước về +X (hướng quái đi trong MonsterView), co về đúng bề cao bản dựng bằng code, đặt đáy chạm đất.
    /// Quái thường thân xám nhạt: game tô màu theo vùng (1 model cho cả 3 chapter); trùm giữ màu texture. Không có file → bản code như cũ.
    /// </summary>
    public static class MonsterModelCatalog
    {
        public const string Folder = "Battle/Monsters/";

        /// <summary>Tên file (không đuôi) của loại quái, null = loại không có file: heo, heo đầu đàn, người đá pha lê dựng lưới da liền bằng code (MonsterSculpt).</summary>
        public static string FileName(MonsterKind kind)
        {
            switch (kind)
            {
                case MonsterKind.Slime:
                case MonsterKind.Bat:
                case MonsterKind.Mushroom:
                case MonsterKind.Golem:
                case MonsterKind.KingSlime:
                case MonsterKind.MushroomKing:
                case MonsterKind.StoneGolem:
                    return "Mon_" + kind;
                default:
                    return null;
            }
        }

        public static string Path(MonsterKind kind) => FileName(kind) is string f ? Folder + f : null;

        /// <summary>Bề cao hình quái (m) theo cỡ `size`, bằng đúng bản dựng code để vạch máu, dấu !, tầm đánh không đổi.</summary>
        public static float Height(MonsterKind kind, float size)
        {
            switch (kind)
            {
                case MonsterKind.Slime:
                case MonsterKind.KingSlime:
                    return size * 1.7f;
                case MonsterKind.Bat:
                    return size * 2f;
                case MonsterKind.Boar:
                case MonsterKind.BoarChief:
                    return size * 1.7f;
                default:   // nấm, người đá
                    return size * 2.6f;
            }
        }

        /// <summary>Áo riêng theo vùng = tên ảnh trong Resources/ModelTextures (không đuôi _Albedo): Người Đá ở núi lửa mặc bazan + dung nham. null = ảnh gốc của model.</summary>
        public static string Dress(MonsterKind kind, int region) => kind == MonsterKind.StoneGolem && region == 3 ? "Mon_LavaGolem" : null;

        /// <summary>Quái thường (thân xám) nhận màu vùng; trùm giữ nguyên màu texture.</summary>
        public static bool Tinted(MonsterKind kind) => kind == MonsterKind.Slime || kind == MonsterKind.Bat || kind == MonsterKind.Mushroom || kind == MonsterKind.Golem;
    }
}
