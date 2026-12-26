# .NET MAUI: setting WebView.Cookies deletes the website's own cookies on Android

```csharp
var webView = new WebView { Cookies = new CookieContainer(), Source = signInUrl };
```

The user signs in on the page and is signed out again: the handler deletes every web view cookie that isn't in `WebView.Cookies`.
iOS keeps them. Windows has the same delete in its handler.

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
| `empty` | Empty container | **Signed out** | Signed in | see CI |
| `app-cookie` | One cookie of the app | **Signed out** | Signed in | see CI |
| `no-cookies` | `null` (control) | Signed in | Signed in | see CI |
| `workaround` | Set to `null` after the first page | Signed in | Signed in | see CI |

Versions: .NET SDK 11.0.100, workload set 11.0.100.1, Microsoft.Maui.Controls 11.0.20. Android API 36.1 emulator, iOS 27.2 simulator.

CI runs: https://github.com/TheCodeTraveler/maui-webview-deletes-website-cookies-repro/actions
