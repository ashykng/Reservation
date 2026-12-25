import SwiftUI
import Shared

@main
struct ReservationApp: App {
    private var frontendURL: String {
        Bundle.main.object(forInfoDictionaryKey: "FrontendURL") as? String
            ?? "http://localhost:3000"
    }

    var body: some Scene {
        WindowGroup {
            ReservationContentView(frontendURL: frontendURL)
        }
    }
}
