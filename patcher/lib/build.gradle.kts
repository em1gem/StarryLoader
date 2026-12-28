plugins {
    kotlin("jvm")
    `java-library`
}

kotlin {
    compilerOptions.jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
}

java {
    sourceCompatibility = JavaVersion.VERSION_17
    targetCompatibility = JavaVersion.VERSION_17
}

dependencies {
    implementation("io.github.reandroid:ARSCLib:1.4.0")
    implementation("com.android.tools.build:apksig:9.5.3")
    implementation("org.bouncycastle:bcpkix-jdk18on:1.87")

    testImplementation("org.junit.jupiter:junit-jupiter:6.1.3")
    testRuntimeOnly("org.junit.platform:junit-platform-launcher")
}

tasks.test {
    useJUnitPlatform()
}

// Copies carry the DEX file and the native library from the bootstrap module.
val bootstrapFiles = tasks.register<Sync>("bootstrapFiles") {
    dependsOn(":bootstrap:assembleRelease")
    from(zipTree(rootProject.file("bootstrap/build/outputs/apk/release/bootstrap-release-unsigned.apk"))) {
        include("classes.dex", "lib/arm64-v8a/libstarry.so")
        // Android builds drop .so files they find among a library's resources.
        eachFile { path = "starry/patcher/$name.bin" }
        includeEmptyDirs = false
    }
    into(layout.buildDirectory.dir("bootstrap"))
}

sourceSets.main {
    resources.srcDir(bootstrapFiles)
}
