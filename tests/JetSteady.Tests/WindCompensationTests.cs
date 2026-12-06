using Xunit;

namespace JetSteady.Tests;

public class WindCompensationTests
{
    [Theory]
    [InlineData(20f, 3.75f, 0f, 1f)]       // strength 0: untouched
    [InlineData(20f, 0f, 1f, 1f)]          // no thrust (turbine pack): untouched
    [InlineData(0f, 3.75f, 1f, 1f)]        // still air
    [InlineData(20f, 3.75f, 1f, 0.625f)]   // push 10, counter 3.75
    [InlineData(20f, 10f, 1f, 0f)]         // thrust exactly matches the push
    [InlineData(20f, 15f, 1f, 0f)]         // never pushes back past zero
    [InlineData(200f, 15f, 0.75f, 0.8875f)]
    [InlineData(float.NaN, 15f, 1f, 1f)]
    [InlineData(20f, float.NaN, 1f, 1f)]
    public void Remaining_wind(float wind, float jet, float strength, float expected) =>
        Assert.Equal(expected, WindCompensation.RemainingWind(wind, jet, strength), 5);

    /// <summary>The push left over is what exceeds the thrust, so it must never fall as the wind rises.</summary>
    [Fact]
    public void Stronger_wind_never_pushes_less()
    {
        float previous = 0f;
        for (float wind = 0.1f; wind < 500f; wind += 0.1f)
        {
            float felt = wind * WindCompensation.RemainingWind(wind, 7.5f, 0.75f);
            Assert.InRange(felt, previous - 1e-3f, wind);
            previous = felt;
        }
    }
}
