package com.reservation.mobile

import androidx.compose.runtime.Composable
import androidx.compose.ui.Modifier
import androidx.compose.ui.interop.UIKitView
import platform.Foundation.NSURL
import platform.Foundation.NSURLRequest
import platform.WebKit.WKWebView

@Composable
internal actual fun PlatformWebView(url: String, modifier: Modifier) {
    UIKitView(
        modifier = modifier,
        factory = {
            WKWebView().apply {
                NSURL(string = url)?.let { loadRequest(NSURLRequest(URL = it)) }
            }
        },
        update = { webView ->
            if (webView.URL?.absoluteString != url) {
                NSURL(string = url)?.let { webView.loadRequest(NSURLRequest(URL = it)) }
            }
        },
    )
}
