using Game.Api;
using Game.Core;

namespace Game.Tests;

public class SetupTests
{
    [Theory]
    [InlineData("100.64.0.1", true)]
    [InlineData("100.127.255.254", true)]
    [InlineData("100.63.0.1", false)]
    [InlineData("100.128.0.1", false)]
    [InlineData("192.168.1.20", false)]
    public void The_away_address_is_recognised(string address, bool expected) => Assert.Equal(expected, PhoneAddress.IsTailscale(address));

    [Fact]
    public void Cases_saved_before_voices_existed_still_open()
    {
        var old = CaseJson.Read(CaseJson.Write(Sample.Load() with { Suspects = [.. Sample.Load().Suspects.Select(s => s with { Voice = null })] }));
        Assert.All(old.Suspects.Zip(Sample.Load().Suspects), pair => Assert.Equal(pair.Second.Voice!.Kind, Voice.For(pair.First.Look).Kind));
    }
}
