using Microsoft.AspNetCore.Razor.TagHelpers;

namespace Microsoft.eShopWeb.Web;

/// <summary>
/// The MVC validation summary renders a hidden placeholder item with an inline style
/// (&lt;li style="display:none"&gt;) while it has no errors. The Content Security Policy
/// refuses inline styles, so the placeholder is removed; the client-side validation
/// script adds its own items to the list when there are errors to show.
/// </summary>
[HtmlTargetElement("div", Attributes = "asp-validation-summary")]
public class ValidationSummaryPlaceholderTagHelper : TagHelper
{
    private const string Placeholder = "<li style=\"display:none\"></li>";

    // Runs after the built-in validation summary tag helper, which has order -1000
    public override int Order => 0;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        var content = output.PostContent.GetContent();
        if (content.Contains(Placeholder))
        {
            output.PostContent.SetHtmlContent(content.Replace(Placeholder, string.Empty));
        }
    }
}
