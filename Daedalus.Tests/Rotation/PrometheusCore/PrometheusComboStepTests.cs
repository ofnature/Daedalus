using Daedalus.Rotation;
using Xunit;

namespace Daedalus.Tests.Rotation.PrometheusCore;

public class PrometheusComboStepTests
{
    [Theory]
    [InlineData(0u, 30f, 0)]
    [InlineData(2866u, 0f, 0)]      // Split Shot, timer expired
    [InlineData(2866u, 30f, 1)]     // Split Shot
    [InlineData(7411u, 30f, 1)]     // Heated Split Shot, Lv54
    [InlineData(2868u, 30f, 2)]     // Slug Shot
    [InlineData(7412u, 30f, 2)]     // Heated Slug Shot, Lv60
    [InlineData(99999u, 30f, 0)]
    public void ComputeComboStep_MapsActionAndTimer(uint comboAction, float comboTimer, int expected)
    {
        Assert.Equal(expected, Prometheus.ComputeComboStep(comboAction, comboTimer));
    }
}
