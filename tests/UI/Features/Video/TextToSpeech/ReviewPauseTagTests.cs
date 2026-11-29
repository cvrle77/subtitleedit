using Nikse.SubtitleEdit.Features.Video.TextToSpeech.ReviewSpeech;

namespace UITests.Features.Video.TextToSpeech;

public class ReviewPauseTagTests
{
    // Reported: placing a pause tag at the end of the first line of a two-line block pulled the
    // second line up - the trim ate the newline, and OK then published one line instead of two.
    [Fact]
    public void PauseTagAtTheEndOfTheFirstLine_KeepsTheLineBreak()
    {
        var text = "Prvi red" + Environment.NewLine + "Drugi red";

        var (result, _) = ReviewSpeechViewModel.ApplyPauseTag(
            text, "Prvi red".Length, "[Long pause]");

        Assert.Equal("Prvi red [Long pause]" + Environment.NewLine + "Drugi red",
            result.Replace("\r\n", "\n").Replace("\n", Environment.NewLine));
    }

    [Fact]
    public void PauseTagInTheMiddle_KeepsOneSpace()
    {
        var (result, _) = ReviewSpeechViewModel.ApplyPauseTag("Prvi drugi", 5, "[Long pause]");

        Assert.Equal("Prvi [Long pause] drugi", result);
    }

    [Fact]
    public void ExistingTag_IsToggledOff()
    {
        var (result, _) = ReviewSpeechViewModel.ApplyPauseTag(
            "Prvi [Long pause] drugi", 5, "[Long pause]");

        Assert.Equal("Prvi drugi", result);
    }
}
