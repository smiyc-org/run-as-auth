using RunAsAuth.Shared;

namespace RunAsAuth.Tests;

public class PathMatcherTests
{
    [Fact]
    public void ExactMatch_ReturnsTrue()
    {
        Assert.True(PathMatcher.Matches(
            @"C:\Program Files\Android\Android Studio\bin\studio64.exe",
            @"C:\Program Files\Android\Android Studio\bin\studio64.exe"));
    }

    [Fact]
    public void ExactMatch_CaseInsensitive()
    {
        Assert.True(PathMatcher.Matches(
            @"C:\PROGRAM FILES\app\app.exe",
            @"C:\Program Files\App\App.exe"));
    }

    [Fact]
    public void ExactMatch_DifferentPath_ReturnsFalse()
    {
        Assert.False(PathMatcher.Matches(
            @"C:\Program Files\App\app.exe",
            @"C:\Program Files\Other\app.exe"));
    }

    [Fact]
    public void WildcardMiddleSegment_Matches()
    {
        Assert.True(PathMatcher.Matches(
            @"C:\Users\*\AppData\Local\Programs\Microsoft VS Code\Code.exe",
            @"C:\Users\jsmith\AppData\Local\Programs\Microsoft VS Code\Code.exe"));
    }

    [Fact]
    public void WildcardMiddleSegment_DifferentUsername_StillMatches()
    {
        Assert.True(PathMatcher.Matches(
            @"C:\Users\*\AppData\Local\Programs\Microsoft VS Code\Code.exe",
            @"C:\Users\alice\AppData\Local\Programs\Microsoft VS Code\Code.exe"));
    }

    [Fact]
    public void WildcardMiddleSegment_WrongPath_ReturnsFalse()
    {
        Assert.False(PathMatcher.Matches(
            @"C:\Users\*\AppData\Local\Programs\Microsoft VS Code\Code.exe",
            @"C:\Users\jsmith\AppData\Local\Programs\Other\Code.exe"));
    }

    [Fact]
    public void DifferentSegmentCount_ReturnsFalse()
    {
        Assert.False(PathMatcher.Matches(
            @"C:\App\bin\app.exe",
            @"C:\App\bin\sub\app.exe"));
    }

    [Fact]
    public void EmptyPattern_ReturnsFalse()
    {
        Assert.False(PathMatcher.Matches(string.Empty, @"C:\App\app.exe"));
    }

    [Fact]
    public void EmptyActual_ReturnsFalse()
    {
        Assert.False(PathMatcher.Matches(@"C:\App\app.exe", string.Empty));
    }

    [Fact]
    public void TrailingBackslash_IsNormalised()
    {
        Assert.True(PathMatcher.Matches(
            @"C:\Program Files\App\app.exe\",
            @"C:\Program Files\App\app.exe"));
    }
}
