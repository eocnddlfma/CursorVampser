namespace Project.Combat
{
    public static class EnemyScaling
    {
        // 30초 세그먼트에 따른 적 체력 배수
        public static float CurrentHpMul { get; private set; } = 1f;
        
        // 시간에 따른 적 데미지 배수
        public static float CurrentDamageMul { get; private set; } = 1f;
        
        // 시간에 따른 적 이동속도 배수
        public static float CurrentSpeedMul { get; private set; } = 1f;

        public static void SetEnemyHpMultiplier(float mul)
        {
            if (mul <= 0f) mul = 0.1f;
            CurrentHpMul = mul;
        }
        
        public static void SetEnemyDamageMultiplier(float mul)
        {
            if (mul <= 0f) mul = 0.1f;
            CurrentDamageMul = mul;
        }
        
        public static void SetEnemySpeedMultiplier(float mul)
        {
            if (mul <= 0f) mul = 0.5f;
            CurrentSpeedMul = mul;
        }
    }
}




