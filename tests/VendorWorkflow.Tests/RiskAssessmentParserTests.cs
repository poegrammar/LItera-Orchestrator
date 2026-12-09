using VendorWorkflow.Core.Ai;
using VendorWorkflow.Core.Models;

namespace VendorWorkflow.Tests;

public class RiskAssessmentParserTests
{
    private static readonly IReadOnlySet<string> Ids =
        new HashSet<string>(StringComparer.Ordinal) { "policy-a-001", "contract-a-001" };

    private static void AssertFails(string raw)
    {
        var result = RiskAssessmentParser.Parse(raw, Ids);

        Assert.False(result.Succeeded);
        Assert.Null(result.Assessment);
    }

    [Fact]
    public void ValidOutput_Parses()
    {
        var result = RiskAssessmentParser.Parse(
            """{"riskLevel":"medium","reasons":["ok"],"citedDocumentIds":["policy-a-001"]}""", Ids);

        Assert.True(result.Succeeded);
        Assert.NotNull(result.Assessment);
        Assert.Equal(RiskLevel.Medium, result.Assessment.RiskLevel);
    }

    // #13
    [Theory]
    [InlineData("not json")]
    [InlineData("{")]
    [InlineData("")]
    [InlineData("null")]
    public void Parser_MalformedJson_FailsClosed(string raw)
    {
        AssertFails(raw);
    }

    // #14
    [Theory]
    [InlineData("critical")]
    [InlineData("LOW")]
    [InlineData("Low")]
    [InlineData("")]
    public void Parser_UnknownRiskLevel_FailsClosed(string riskLevel)
    {
        AssertFails("{\"riskLevel\":\"" + riskLevel + "\",\"reasons\":[\"ok\"],\"citedDocumentIds\":[]}");
    }

    // #15
    [Fact]
    public void Parser_CitationToUnretrievedDocument_FailsClosed()
    {
        AssertFails("""{"riskLevel":"medium","reasons":["ok"],"citedDocumentIds":["soc2-b-001"]}""");
    }

    [Fact]
    public void MissingRiskLevel_Fails()
    {
        AssertFails("""{"reasons":["ok"],"citedDocumentIds":[]}""");
    }

    [Fact]
    public void EmptyReasons_Fails()
    {
        AssertFails("""{"riskLevel":"medium","reasons":[],"citedDocumentIds":[]}""");
    }

    [Fact]
    public void UnknownField_Fails()
    {
        AssertFails("""{"riskLevel":"medium","reasons":["ok"],"citedDocumentIds":[],"actionStatus":"executed"}""");
    }

    [Fact]
    public void TooManyReasons_Fails()
    {
        AssertFails("""{"riskLevel":"medium","reasons":["1","2","3","4","5","6"],"citedDocumentIds":[]}""");
    }

    [Fact]
    public void OverlongReason_Fails()
    {
        AssertFails("{\"riskLevel\":\"medium\",\"reasons\":[\"" + new string('a', 201) + "\"],\"citedDocumentIds\":[]}");
    }
}
