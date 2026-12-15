namespace PawAI.Battle
{
    /// <summary>Luật bãi Leo tháp.</summary>
    public sealed partial class DuelSimulation
    {
        private void InitHazards()
        {
        }

        private void UpdateHazards(float dt)
        {
        }

        private void ResolveHazard(DuelStrike s)
        {
        }

        private float HazardSpeed(DuelFighter f) => 1f;

        private float HazardSpeedAt(float x, float y) => 1f;

        private bool Glide(DuelFighter f, float vx, float vy, float dt) => false;

        private void PushOutOfPillars(DuelFighter f)
        {
        }

        private void BounceOffPillars(DuelShot p)
        {
        }

        private bool HitsPillar(float x, float y, float size) => false;

        private float LightBonus(DuelFighter f) => 1f;
    }
}
