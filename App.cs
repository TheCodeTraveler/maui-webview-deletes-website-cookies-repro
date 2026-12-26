using System.Net;

namespace Repro;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp() => MauiApp.CreateBuilder().UseMauiApp<App>().Build();
}

public class App : Application
{
	// CI picks the case; a plain run shows the bug
	public static string Case { get; set; } = Environment.GetEnvironmentVariable("REPRO_CASE") ?? "empty";

	protected override Window CreateWindow(IActivationState? activationState) => new(new SignInPage(Case));
}

public class SignInPage : ContentPage
{
	readonly Label result = new() { Text = "Signing in...", FontSize = 18, Padding = 16 };

	public SignInPage(string reproCase)
	{
		var server = new LocalServer(HandleRequest);
		var webView = new WebView();

		switch (reproCase)
		{
			// The bug: an empty container is enough
			case "empty":
				webView.Cookies = new CookieContainer();
				break;
			// The bug: the app shares a cookie of its own with the website
			case "app-cookie":
				webView.Cookies = CreateAppCookies();
				break;
			// The control: WebView.Cookies stays null
			case "no-cookies":
				break;
			// Stop sharing cookies after the first page, so the handler leaves the website's cookies alone
			case "workaround":
				webView.Cookies = CreateAppCookies();
				webView.Navigated += (_, _) => webView.Cookies = null;
				break;
			default:
				throw new ArgumentException($"Unknown case: {reproCase}");
		}

		webView.Source = $"{server.Url}/sign-in";

		var grid = new Grid { RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) } };
		grid.Add(result, 0, 0);
		grid.Add(webView, 0, 1);
		Content = grid;

		ReproLog.Write($"case={reproCase} START");
	}

	static CookieContainer CreateAppCookies()
	{
		var cookies = new CookieContainer();
		cookies.Add(new Cookie("app", "maui", "/", "127.0.0.1"));

		return cookies;
	}

	// The website: a sign-in form, a welcome page and an account page. Its scripts stand in for the user's taps
	LocalServer.Response HandleRequest(string request, string cookie)
	{
		ReproLog.Write($"case={App.Case} REQUEST {request} Cookie: {(cookie.Length > 0 ? cookie : "(none)")}");

		switch (request)
		{
			case "GET /sign-in":
				return new(Html("Sign in", "<form method='post' action='/session'><button>Sign in</button></form>", "document.forms[0].requestSubmit()"));

			case "POST /session":
				return new("", "303 See Other", "Location: /home\r\nSet-Cookie: session=signed-in; Path=/; HttpOnly\r\n");

			case "GET /home":
				return new(Html("Welcome", "<a href='/account'>My account</a>", "document.links[0].click()"));

			case "GET /account":
				var isSignedIn = cookie.Split("; ").Contains("session=signed-in", StringComparer.Ordinal);
				ShowResult(isSignedIn, cookie);
				return new(Html("My account", isSignedIn ? "<p>You are signed in.</p>" : "<p>Please sign in again.</p>"));

			default:
				return new("", "404 Not Found");
		}
	}

	void ShowResult(bool isSignedIn, string cookie)
	{
		ReproLog.Write($"case={App.Case} DONE signedIn={(isSignedIn ? "yes" : "no")}");

		Dispatcher.Dispatch(() =>
		{
			result.Text = isSignedIn
				? "OK: still signed in. The account page got the website's sign-in cookie."
				: "BUG: the website's sign-in cookie was deleted. The account page didn't get it.";
			result.Text += $"\nCookie header: {(cookie.Length > 0 ? cookie : "(none)")}";
		});
	}

	// The pause lets the web view finish loading the page before the next step
	static string Html(string title, string body, string? script = null) =>
		$"<!DOCTYPE html><html><head><meta name='viewport' content='width=device-width'><title>{title}</title></head><body><h1>{title}</h1>{body}" +
		(script is null ? "" : $"<script>setTimeout(() => {script}, 2000)</script>") +
		"</body></html>";
}

public static class ReproLog
{
	static readonly Lock fileLock = new();

	public static void Write(string message)
	{
		var line = $"COOKIEREPRO {message}";
#if ANDROID
		Android.Util.Log.Info("COOKIEREPRO", line);
#else
		Console.WriteLine(line);
#endif
		// A Windows app has no console, so CI reads a file
		if (Environment.GetEnvironmentVariable("REPRO_LOG") is string path)
		{
			lock (fileLock)
			{
				File.AppendAllText(path, line + Environment.NewLine);
			}
		}
	}
}
