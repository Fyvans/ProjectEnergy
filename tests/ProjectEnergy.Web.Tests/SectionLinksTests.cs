using ProjectEnergy.Web.Content;
using ProjectEnergy.Web.Forms;
using Xunit;

namespace ProjectEnergy.Web.Tests;

public class SectionLinksTests
{
    [Fact] public void ReorderingOrRenamingDoesNotChangeExplicitSectionLinks()
    {
        var about = new SectionLinks.Candidate(Guid.NewGuid(), "about", false, "Renamed page");
        var hseq = new SectionLinks.Candidate(Guid.NewGuid(), "hseq", false, "Another name");
        var local = new SectionLinks.Candidate(Guid.NewGuid(), "local-content", false, null);
        var pages = new[] { local, about, hseq };
        Assert.Equal(about.Key, SectionLinks.SelectKey(pages, "about"));
        Assert.Equal(hseq.Key, SectionLinks.SelectKey(pages.Reverse(), "hseq"));
        Assert.Equal(local.Key, SectionLinks.SelectKey(pages, "local-content"));
    }

    [Fact] public void DuplicateRolesDoNotChooseAnArbitraryPage()
    {
        var pages = new[] {
            new SectionLinks.Candidate(Guid.NewGuid(), "hseq", false, "A"),
            new SectionLinks.Candidate(Guid.NewGuid(), "hseq", false, "B"),
        };
        Assert.Null(SectionLinks.SelectKey(pages, "hseq"));
    }

    [Fact] public void LegacyDemoUsesItsKnownNameRatherThanItsPosition()
    {
        var hseq = new SectionLinks.Candidate(Guid.NewGuid(), null, true, "HSEQ");
        var pages = new[] { hseq, new SectionLinks.Candidate(Guid.NewGuid(), null, true, "About Us") };
        Assert.Equal(hseq.Key, SectionLinks.SelectKey(pages, "hseq"));
    }

    [Fact] public void RealContentWithoutRoleIsNotGuessedByName()
    {
        Assert.Null(SectionLinks.SelectKey([new(Guid.NewGuid(), null, false, "HSEQ")], "hseq"));
    }

    [Fact] public void ExplicitRoleWinsOverLegacyDemo()
    {
        var actual = new SectionLinks.Candidate(Guid.NewGuid(), "about", false, "Company");
        Assert.Equal(actual.Key, SectionLinks.SelectKey([new(Guid.NewGuid(), null, true, "About Us"), actual], "about"));
    }

    [Theory]
    [InlineData("//external.test/privacy")]
    [InlineData("/%2fexternal.test/privacy")]
    [InlineData("/%5cexternal.test/privacy")]
    [InlineData("/pt/privacy%0a")]
    public void UnsafePrivacyLinksDisableTheForm(string url)
    {
        var settings = Ready(); settings.PrivacyPolicyUrls["pt"] = url;
        Assert.False(settings.IsReadyForCulture("pt"));
    }

    [Fact] public void EachLanguageUsesItsOwnPrivacyLink()
    {
        var settings = Ready();
        Assert.Equal("/pt/privacidade/", settings.PolicyUrl("pt"));
        Assert.Equal("/en/privacy/", settings.PolicyUrl("en"));
        Assert.True(settings.IsReadyForCulture("pt")); Assert.True(settings.IsReadyForCulture("en"));
    }

    [Fact] public void MissingEnglishPrivacyOnlyDisablesEnglishForm()
    {
        var settings = Ready(); settings.PrivacyPolicyUrls.Remove("en");
        Assert.True(settings.IsReadyForCulture("pt")); Assert.False(settings.IsReadyForCulture("en"));
    }

    private static ContactOptions Ready() => new()
    {
        Enabled = true, PrivacyApproved = true, Recipient = "team@example.test",
        Smtp = new() { Host = "smtp.example.test", From = "website@example.test" },
        PrivacyPolicyUrls = new() { ["pt"] = "/pt/privacidade/", ["en"] = "/en/privacy/" },
    };
}
