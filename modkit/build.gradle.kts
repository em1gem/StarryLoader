plugins {
    base
}

// Everything a modder needs in one folder: they need neither this source nor the Android tools.
val modKit = tasks.register<Sync>("modKit") {
    dependsOn(":patcher:lib:buildHost", ":installer:buildGenerator")
    into(layout.buildDirectory.dir("StarryLoader-modkit"))
    from("starry.ps1", "starry.sh", "StarryMod.props", rootProject.file("LICENSE"), rootProject.file("docs/from-melonloader.md"),
        rootProject.file("docs/finding-classes.md"))
    into("template") { from("template") }
    into("patcher") { from(project(":patcher:cli").tasks.named("installDist")) { eachFile { path = "patcher/$name" }; include("**/*.jar") } }
    into("generator") {
        from(rootProject.file("runtime/StarryLoader.Generator/bin/Release/net9.0")) { include("*.dll", "*.runtimeconfig.json") }
    }
    into("loader") {
        from(rootProject.file("runtime/StarryLoader.Host/bin/Release/net8.0")) {
            include("StarryLoader.dll", "StarryLoader.xml", "0Harmony.dll", "Il2CppInterop.Runtime.*", "Il2CppInterop.Common.*")
        }
    }
    into("licences") { from(rootProject.file("installer/src/main/assets/licences")) }
    includeEmptyDirs = false
}

tasks.register<Zip>("modKitZip") {
    from(modKit)
    into("StarryLoader-modkit")
    archiveFileName = "StarryLoader-modkit.zip"
    destinationDirectory = layout.buildDirectory
}

evaluationDependsOn(":patcher:cli")
