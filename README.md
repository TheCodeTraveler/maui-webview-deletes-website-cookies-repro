# .NET MAUI: setting WebView.Cookies deletes the website's own cookies on Android and Windows

Reported as [dotnet/maui#42495](https://github.com/dotnet/maui/issues/42495).

```csharp
var webView = new WebView { Cookies = new CookieContainer(), Source = signInUrl };
```

The user signs in on the page and is signed out again: the handler deletes every web view cookie that isn't in `WebView.Cookies`.
iOS keeps them.

The app runs a small web server on `127.0.0.1` and logs each request's `Cookie` header. No website is needed.

## Run it

With an Android emulator running:

```sh
dotnet build -t:Run -f net11.0-android
```

The pages sign in and open the account page on their own. The app shows whether that page got the sign-in cookie.

## Results

| Case | `WebView.Cookies` | Android | iOS | Windows |
| --- | --- | --- | --- | --- |
| `empty` | Empty container | **Signed out** | Signed in | **Signed out** |
| `app-cookie` | One cookie of the app | **Signed out** | Signed in | **Signed out** |
| `no-cookies` | `null` (control) | Signed in | Signed in | Signed in |
| `workaround` | Set to `null` after the first page | Signed in | Signed in | Signed in |

Versions: .NET SDK 11.0.100, workload set 11.0.100.1, Microsoft.Maui.Controls 11.0.20. Android API 36.1 emulator, iOS 27.2 simulator.

[CI run with these results](https://github.com/TheCodeTraveler/maui-webview-deletes-website-cookies-repro/actions/runs/51896566766) (Windows: `windows-latest`, Windows Server 2025)
