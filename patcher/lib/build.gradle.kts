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

val buildHost = tasks.register<Exec>("buildHost") {
    val project = rootProject.file("runtime/StarryLoader.Host")
    inputs.files(listOf("runtime", "third_party/Il2CppInterop").map { folder ->
        rootProject.fileTree(folder) {
            include("**/*.cs", "**/*.csproj", "**/*.props")
            exclude("**/bin", "**/obj", "StarryLoader.Tests", "StarryLoader.Generator", "Cpp2IL")
        }
    })
    outputs.dir(project.resolve("bin/bundle"))
    // Without debug information, which would contain the paths of the PC that built it.
    commandLine(
        "dotnet", "build", project.path, "-c", "Release", "--nologo", "-p:GeneratePackageOnBuild=false", "-p:DebugType=none",
    )
}

// Everything a copy carries: the bootstrap module's code, and .NET with the managed host.
val copyFiles = tasks.register<Sync>("copyFiles") {
    dependsOn(":bootstrap:assembleRelease")
    from(zipTree(rootProject.file("bootstrap/build/outputs/apk/release/bootstrap-release-unsigned.apk"))) {
        include("classes.dex", "lib/arm64-v8a/libstarry.so")
        eachFile { path = name }
        includeEmptyDirs = false
    }
    from(buildHost) { exclude("*.jar") }
    // Android builds drop .so files they find among a library's resources.
    rename("(.+)", "$1.bin")
    into(layout.buildDirectory.dir("copy-files/starry/patcher"))
}

sourceSets.main {
    resources.srcDir(files(layout.buildDirectory.dir("copy-files")).builtBy(copyFiles))
}
