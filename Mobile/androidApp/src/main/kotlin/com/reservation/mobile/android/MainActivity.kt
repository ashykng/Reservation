package com.reservation.mobile.android

import android.os.Bundle
import androidx.activity.ComponentActivity
import androidx.activity.compose.setContent
import com.reservation.mobile.App
import com.reservation.mobile.shared.BuildConfig

class MainActivity : ComponentActivity() {
    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        setContent {
            App(frontendUrl = BuildConfig.FRONTEND_URL)
        }
    }
}
