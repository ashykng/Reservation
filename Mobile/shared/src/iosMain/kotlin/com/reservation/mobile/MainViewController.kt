package com.reservation.mobile

import androidx.compose.ui.window.ComposeUIViewController
import platform.UIKit.UIViewController

fun MainViewController(frontendUrl: String): UIViewController = ComposeUIViewController {
    App(frontendUrl)
}
