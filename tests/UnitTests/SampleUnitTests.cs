namespace UnitTests;

/// <summary>
/// Sample unit test class demonstrating test structure.
/// Replace with actual domain and application layer tests.
/// </summary>
public class SampleUnitTests
{
    [Fact]
    public void Sample_Test_ShouldPass()
    {
        // Arrange
        var expected = 4;

        // Act
        var result = 2 + 2;

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(1, 1, 2)]
    [InlineData(2, 3, 5)]
    [InlineData(0, 0, 0)]
    public void Sample_Addition_ShouldReturnCorrectSum(int a, int b, int expected)
    {
        // Act
        var result = a + b;

        // Assert
        Assert.Equal(expected, result);
    }
}
