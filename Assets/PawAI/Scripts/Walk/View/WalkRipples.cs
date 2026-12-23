using UnityEngine;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Gợn vòng trên suối, ao của tuyến đi dạo: chạm nước, thả thuyền lá, hơi thở ở thác. Shader nước (PawAI/Water) đọc 3 ô chung _PawAISplash0..2 =
    /// (x, độ mạnh, z, tuổi giây); vườn đang dừng vẫn đẩy ô của nó mỗi khung hình nên ở đây đè lại trong LateUpdate.
    /// </summary>
    public sealed class WalkRipples : MonoBehaviour
    {
        private const float Old = 99f;

        private static readonly string[] Ids = { "_PawAISplash0", "_PawAISplash1", "_PawAISplash2" };
        private readonly Vector4[] _slot = { new Vector4(0f, 0f, 0f, Old), new Vector4(0f, 0f, 0f, Old), new Vector4(0f, 0f, 0f, Old) };

        public static WalkRipples Create(Transform stage)
        {
            var go = new GameObject("WalkRipples");
            go.transform.SetParent(stage, false);
            return go.AddComponent<WalkRipples>();
        }

        /// <summary>1 gợn mới tại `world`, độ mạnh 0..1. Hết ô trống thì thay gợn cũ nhất.</summary>
        public void Splash(Vector3 world, float strength)
        {
            int at = 0;
            for (int i = 1; i < _slot.Length; i++)
                if (_slot[i].w > _slot[at].w) at = i;
            _slot[at] = new Vector4(world.x, Mathf.Clamp01(strength), world.z, 0f);
        }

        private void LateUpdate()
        {
            for (int i = 0; i < _slot.Length; i++)
            {
                Shader.SetGlobalVector(Ids[i], _slot[i]);
                if (_slot[i].w < 5f) _slot[i].w += Time.deltaTime;
            }
        }

        private void OnDestroy()
        {
            foreach (string id in Ids) Shader.SetGlobalVector(id, new Vector4(0f, 0f, 0f, Old));
        }
    }
}
