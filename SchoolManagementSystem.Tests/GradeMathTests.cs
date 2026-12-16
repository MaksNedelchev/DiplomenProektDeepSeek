using SchoolManagementSystem.Application.Services;

namespace SchoolManagementSystem.Tests;

public class GradeMathTests
{
    [Fact]
    public void CalculateAverage_WithNoValues_ReturnsNull()
    {
        Assert.Null(GradeMath.CalculateAverage([]));
    }

    [Fact]
    public void CalculateAverage_UsesDecimalAndRoundsToTwoPlacesAwayFromZero()
    {
        // 4 + 5 + 6 = 15 / 3 = 5.00 (пример от спецификацията)
        Assert.Equal(5.00m, GradeMath.CalculateAverage([4, 5, 6]));
        // 13 / 3 = 4.333... → 4.33
        Assert.Equal(4.33m, GradeMath.CalculateAverage([5, 4, 4]));
        // 11 / 3 = 3.666... → 3.67
        Assert.Equal(3.67m, GradeMath.CalculateAverage([3, 4, 4]));
        // Точна среда 4.125: AwayFromZero дава 4.13 (банковото закръгляне би дало 4.12).
        Assert.Equal(4.13m, GradeMath.CalculateAverage([4, 4, 4, 4, 4, 4, 4, 5]));
        // 5.5 → 5.50 (2 знака)
        Assert.Equal(5.50m, GradeMath.CalculateAverage([5, 6]));
        Assert.Equal(2.00m, GradeMath.CalculateAverage([2]));
        Assert.Equal(6.00m, GradeMath.CalculateAverage([6]));
    }
}
