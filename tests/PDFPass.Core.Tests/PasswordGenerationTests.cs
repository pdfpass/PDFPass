using System;
using System.Linq;
using PDFPass.Pdf;
using Xunit;

namespace PDFPass.Core.Tests;

public sealed class PasswordGenerationTests
{
    [Theory]
    [InlineData(12, 24)]
    [InlineData(20, 25)]
    public void GenerateRandomPassword_UsesBothLengthBounds(int minimum, int maximum)
    {
        var lengths = Enumerable.Range(0, 512)
            .Select(_ => PdfUtils.GenerateRandomPassword(minimum, maximum).Length)
            .ToArray();

        Assert.All(lengths, length => Assert.InRange(length, minimum, maximum));
        Assert.Contains(minimum, lengths);
        Assert.Contains(maximum, lengths);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(16)]
    public void GenerateRandomPassword_AcceptsEqualBounds(int length)
    {
        Assert.Equal(length, PdfUtils.GenerateRandomPassword(length, length).Length);
    }

    [Theory]
    [InlineData(24, 12)]
    [InlineData(-1, 0)]
    public void GenerateRandomPassword_RejectsInvalidBounds(int minimum, int maximum)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => PdfUtils.GenerateRandomPassword(minimum, maximum));
    }

    [Fact]
    public void GenerateRandomPassword_UsesFullWeightedAlphabet()
    {
        const string allowedCharacters = "abcdefghijkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ23456789#@&";
        var sample = string.Concat(Enumerable.Range(0, 1024)
            .Select(_ => PdfUtils.GenerateRandomPassword(128, 128)));

        Assert.All(sample, character => Assert.Contains(character, allowedCharacters));
        // The last slot is the fourth ampersand. Its absence drops the share
        // from 4/68 to 3/67, even though ampersands still appear.
        Assert.InRange(sample.Count(character => character == '&'), 6900, 9000);
    }
}
