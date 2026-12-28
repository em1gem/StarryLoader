pluginManagement {
    repositories {
        google()
        gradlePluginPortal()
        mavenCentral()
    }
}

dependencyResolutionManagement {
    repositories {
        google()
        mavenCentral()
    }
}

rootProject.name = "StarryLoader"
include(":bootstrap", ":patcher:lib", ":patcher:cli", ":installer", ":modkit")
