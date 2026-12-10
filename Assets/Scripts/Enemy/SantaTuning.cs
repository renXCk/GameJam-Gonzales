namespace RudolphGame
{
    /// <summary>
    /// Everything about Santa that changes with the difficulty setting, in one table.
    /// Checkpoint base speeds are Normal values; <see cref="SpeedMultiplier"/> scales them.
    /// </summary>
    public readonly struct SantaTuning
    {
        public readonly float SpeedMultiplier;
        public readonly float CatchUpSpeed;
        public readonly float LeashDistance;
        public readonly float GraceDuration;

        public readonly bool LungeEnabled;
        public readonly float LungeTriggerGap;
        public readonly float LungeCooldown;
        public readonly float LungeSpeedBonus;

        public readonly float ThrowIntervalScale;
        public readonly float PresentStumble;
        public readonly float PresentRadius;

        public readonly bool HookEnabled;
        public readonly float HookCooldown;
        public readonly float HookWindup;
        public readonly float HookRange;

        public readonly float ScoreMultiplier;

        private SantaTuning(float speed, float catchUp, float leash, float grace,
            bool lunge, float lungeGap, float lungeCooldown, float lungeBonus,
            float throwScale, float presentStumble, float presentRadius,
            bool hook, float hookCooldown, float hookWindup, float hookRange, float score)
        {
            SpeedMultiplier = speed;
            CatchUpSpeed = catchUp;
            LeashDistance = leash;
            GraceDuration = grace;
            LungeEnabled = lunge;
            LungeTriggerGap = lungeGap;
            LungeCooldown = lungeCooldown;
            LungeSpeedBonus = lungeBonus;
            ThrowIntervalScale = throwScale;
            PresentStumble = presentStumble;
            PresentRadius = presentRadius;
            HookEnabled = hook;
            HookCooldown = hookCooldown;
            HookWindup = hookWindup;
            HookRange = hookRange;
            ScoreMultiplier = score;
        }

        //                                       speed  catch leash grace  lunge  gap  cd   bonus  throw  stum  rad   hook   cd   wind  range score
        public static readonly SantaTuning Easy   = new SantaTuning(0.88f, 13f, 16f, 3f, false, 5f, 6f, 4.5f, 1.5f, 0.9f, 1.6f, false, 9f, 0.6f, 14f, 0.75f);
        public static readonly SantaTuning Normal = new SantaTuning(1.00f, 13f, 16f, 3f, true, 5f, 6f, 4.5f, 1.0f, 0.9f, 1.6f, true, 9f, 0.6f, 14f, 1.00f);
        public static readonly SantaTuning Hard   = new SantaTuning(1.15f, 14f, 12f, 2f, true, 6.5f, 3.5f, 5.5f, 0.6f, 1.2f, 2.0f, true, 6f, 0.45f, 15f, 1.50f);

        /// <summary>0 = Easy, 1 = Normal, 2 = Hard.</summary>
        public static SantaTuning For(int difficulty) => difficulty <= 0 ? Easy : difficulty == 1 ? Normal : Hard;
    }
}
