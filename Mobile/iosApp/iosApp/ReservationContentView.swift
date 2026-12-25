import SwiftUI
import Shared

struct ReservationContentView: UIViewControllerRepresentable {
    let frontendURL: String

    func makeUIViewController(context: Context) -> UIViewController {
        MainViewControllerKt.MainViewController(frontendUrl: frontendURL)
    }

    func updateUIViewController(_ uiViewController: UIViewController, context: Context) {}
}
