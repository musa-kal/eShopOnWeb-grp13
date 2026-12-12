namespace BlazorAdmin.Authorization;

/// <summary>
/// Anti-forgery request token handed to the admin panel so it can send it on state-changing
/// requests to the Web app (sign-out). The server reads it from the header named below.
/// </summary>
public class AntiforgeryTokenInfo
{
    public const string HeaderName = "X-CSRF-TOKEN";

    public string RequestToken { get; set; }
}
