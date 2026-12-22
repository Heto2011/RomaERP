using RomaERP.Application.Common;
using RomaERP.Domain.Tenancy;
using Xunit;

namespace RomaERP.UnitTests;

public class CompanyHeaderHtmlTests
{
    [Fact]
    public void PrintsOnlyTheDetailsTheCompanyFilledIn_AndEscapesThem()
    {
        var s = new CompanySettings { Address = "12 شارع النيل <b>", City = "القاهرة", Phone = "0100 000 0000", CommercialRegisterNumber = null };
        var html = CompanyHeaderHtml.ContactLines(s);

        Assert.Contains("12 شارع النيل &lt;b&gt;، القاهرة", html);
        Assert.Contains("الهاتف: 0100 000 0000", html);
        Assert.DoesNotContain("السجل التجاري", html);      // not filled in: no empty line
        Assert.DoesNotContain("<b>", html);
    }

    [Fact]
    public void AnEmptyProfilePrintsNothing() => Assert.Equal(string.Empty, CompanyHeaderHtml.ContactLines(new CompanySettings()));
}
