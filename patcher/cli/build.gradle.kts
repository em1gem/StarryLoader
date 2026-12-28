plugins {
    kotlin("jvm")
    application
}

kotlin {
    compilerOptions.jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
}

java {
    sourceCompatibility = JavaVersion.VERSION_17
    targetCompatibility = JavaVersion.VERSION_17
}

dependencies {
    implementation(project(":patcher:lib"))
}

application {
    mainClass = "starry.patcher.cli.MainKt"
}
