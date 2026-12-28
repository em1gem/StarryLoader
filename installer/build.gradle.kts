plugins {
    id("com.android.application")
    kotlin("android")
}

android {
    namespace = "starry.installer"
    compileSdk = 34

    defaultConfig {
        applicationId = "io.github.em1gem.starryloader"
        minSdk = 32
        targetSdk = 34
        versionCode = 1
        versionName = "0.1.0"
    }

    buildTypes {
        debug {
            applicationIdSuffix = ".debug"
        }
    }

    compileOptions {
        sourceCompatibility = JavaVersion.VERSION_17
        targetCompatibility = JavaVersion.VERSION_17
    }

    packaging {
        resources.excludes += "META-INF/versions/9/OSGI-INF/MANIFEST.MF"
        // The BouncyCastle jars all carry the same licence text.
        resources.pickFirsts += "META-INF/LICENSE.md"
    }
}

kotlin {
    compilerOptions.jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
}

dependencies {
    implementation(project(":patcher:lib"))
}
