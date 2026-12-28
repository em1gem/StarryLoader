plugins {
    id("com.android.application")
}

// Built as an app only to get a DEX file and a native library. The patcher puts both into copies.
android {
    namespace = "starry.bootstrap"
    compileSdk = 34
    ndkVersion = "27.2.12479018"

    defaultConfig {
        minSdk = 32
        targetSdk = 34
        ndk.abiFilters += "arm64-v8a"
        externalNativeBuild.cmake {
            arguments += listOf("-DANDROID_STL=c++_static", "-DANDROID_SUPPORT_FLEXIBLE_PAGE_SIZES=ON")
            targets += "starry"
        }
    }

    externalNativeBuild.cmake {
        path = file("src/main/cpp/CMakeLists.txt")
        version = "3.22.1+"
    }

    // The APK itself is never installed.
    lint.checkReleaseBuilds = false

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }
}
