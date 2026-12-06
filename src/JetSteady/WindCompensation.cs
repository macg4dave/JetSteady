namespace JetSteady
{
    /// <summary>The stabilisation rule. No game or Unity types, so it is unit-tested directly.</summary>
    internal static class WindCompensation
    {
        /// <summary>
        /// Each physics step the game moves a body's velocity towards the local wind velocity with
        /// Lerp(velocity, wind, fixedDeltaTime * 0.5), i.e. the wind accelerates it by 0.5 * wind.
        /// </summary>
        public const float WindResponse = 0.5f;

        /// <summary>
        /// How much of the wind is left (0 to 1) once the jetpack has pushed back against it.
        /// Wind that needs less than the available thrust is cancelled; anything stronger is reduced
        /// by what the thrust can counter and still moves the player.
        /// </summary>
        /// <param name="windSpeed">Magnitude of the game's atmospheric velocity, m/s.</param>
        /// <param name="jetAcceleration">Acceleration the jetpack can produce at its current setting, m/s².</param>
        /// <param name="strength">Share of that thrust used against the wind, 0 to 1.</param>
        public static float RemainingWind(float windSpeed, float jetAcceleration, float strength)
        {
            float push = windSpeed * WindResponse;
            float counter = jetAcceleration * strength;
            if (!(push > 0f) || !(counter > 0f))
            {
                return 1f; // also covers NaN
            }

            return counter >= push ? 0f : 1f - counter / push;
        }
    }
}
