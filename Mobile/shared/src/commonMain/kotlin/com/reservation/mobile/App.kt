package com.reservation.mobile

import androidx.compose.material3.MaterialTheme
import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.foundation.layout.fillMaxSize

@Composable
fun App(frontendUrl: String) {
    MaterialTheme {
        PlatformWebView(
            url = frontendUrl,
            modifier = Modifier.fillMaxSize(),
        )
    }
}

@Composable
internal expect fun PlatformWebView(url: String, modifier: Modifier = Modifier)
