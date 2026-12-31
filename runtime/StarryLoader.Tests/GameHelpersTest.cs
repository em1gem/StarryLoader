using Xunit;

namespace StarryLoader.Tests;

public class GameHelpersTest
{
    [Fact]
    public void ChoicesGoAroundAndReportOnlyTaps()
    {
        var shown = "";
        var reported = new List<int>();
        var choice = new StarryChoice("Speed", new[] { "Slow", "Fast" }, 1, reported.Add, text => shown = text);
        Assert.Equal("Speed: Fast", shown);

        choice.Next();
        Assert.Equal("Speed: Slow", shown);
        Assert.Equal("Slow", choice.SelectedText);
        choice.Selected = 1;

        Assert.Equal(new[] { 0 }, reported);
        Assert.Throws<ArgumentOutOfRangeException>(() => choice.Selected = 2);
    }

    [Fact]
    public void ControlsReportOnlyRealChanges()
    {
        var value = true;
        var reported = new List<bool>();
        var callback = StarryUI.WhenDifferent(true, () => value, reported.Add);

        callback();
        value = false;
        callback();
        callback();

        Assert.Equal(new[] { false }, reported);
    }

    [Fact]
    public void PagesFillTwoColumns()
    {
        var places = Enumerable.Range(0, 12).Select(StarryPage.PlaceOf).ToList();

        Assert.Equal(places[0].Y, places[1].Y);
        Assert.True(places[0].X < places[1].X);
        Assert.True(places[2].Y < places[0].Y);
        Assert.Equal(12, places.Distinct().Count());
        Assert.Throws<InvalidOperationException>(() => StarryPage.PlaceOf(12));
        Assert.True(StarryPage.GridPlaceOf(12).Y < places[11].Y);
    }

    [Theory]
    [InlineData("#00D9FF", new byte[] { 0, 217, 255, 255 })]
    [InlineData("00d9ff80", new byte[] { 0, 217, 255, 128 })]
    public void ReadsColors(string text, byte[] expected) => Assert.Equal(expected, StarryGame.HexBytes(text));

    [Theory]
    [InlineData("")]
    [InlineData("#12345")]
    [InlineData("#GGGGGG")]
    [InlineData("+1234567")]
    public void RefusesWhatIsNoColor(string text) => Assert.Throws<FormatException>(() => StarryGame.HexBytes(text));
}
