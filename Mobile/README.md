# Reservation Mobile (Kotlin Multiplatform)

The shared Compose Multiplatform UI hosts the existing Reservation frontend in the platform's native web view: Android `WebView` and iOS `WKWebView`. The mobile clients do not host or duplicate the frontend; they load the same URL served by the Aspire `webfrontend` resource.

## Local development

1. Start Aspire from the repository root with `dotnet run --project backend/src/AppHost`.
2. The AppHost binds the frontend to `http://localhost:3000` for local development.
3. Open this `Mobile` directory in Android Studio, install Android SDK 36, and run the `androidApp` configuration on an emulator. Android emulator traffic uses `http://10.0.2.2:3000` by default (configured in `gradle.properties`).
4. Open `iosApp/iosApp.xcodeproj` in Xcode and run the `iosApp` scheme on an iOS simulator. The simulator uses `http://localhost:3000`, set by `FrontendURL` in `iosApp/iosApp/Info.plist`.

The Android and iOS simulators can only load the frontend while Aspire is running. For a physical device, replace the simulator URL with the Mac's LAN-reachable HTTPS URL (or an appropriately configured development URL). For release builds, set `FrontendURL` to the deployed HTTPS frontend; do not ship a development or emulator URL.

## Build notes

- Android requires Android Studio, Gradle 8.14.3, JDK 17+, and Android SDK 36. From this directory, `gradle :androidApp:installDebug` installs the app on a running emulator.
- iOS requires macOS, Xcode, and a Gradle installation available to Xcode's build phase (`gradle` on `PATH`). The iOS framework is built by `:shared:embedAndSignAppleFrameworkForXcode`.
- To override the Android URL locally, set `frontend.url.android` in `gradle.properties` or pass it as a Gradle property. The iOS URL is the `FrontendURL` entry in the app's Info.plist.
- Cleartext HTTP is allowed only for Android emulator host `10.0.2.2`. Other Android URLs and iOS local HTTP rely on local-development ATS/network rules. Production should use HTTPS.
