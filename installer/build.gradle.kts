plugins {
    id("com.android.application")
    kotlin("android")
}

android {
    namespace = "starry.installer"
    compileSdk = 34
    ndkVersion = "27.2.12479018"

    defaultConfig {
        applicationId = "io.github.em1gem.starryloader"
        minSdk = 32
        targetSdk = 34
        versionCode = 3
        versionName = "0.2.1"
        ndk.abiFilters += "arm64-v8a"
        externalNativeBuild.cmake {
            arguments += listOf("-DANDROID_STL=c++_static", "-DANDROID_SUPPORT_FLEXIBLE_PAGE_SIZES=ON")
        }
    }

    externalNativeBuild.cmake {
        path = file("src/main/cpp/CMakeLists.txt")
        version = "3.22.1+"
    }

    buildFeatures.aidl = true

    lint.checkReleaseBuilds = false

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
        // .NET opens its libraries as files, so Android has to unpack them.
        jniLibs.useLegacyPackaging = true
        resources.excludes += "META-INF/versions/9/OSGI-INF/MANIFEST.MF"
        // The BouncyCastle jars all carry the same licence text.
        resources.pickFirsts += "META-INF/LICENSE.md"
    }
}

kotlin {
    compilerOptions.jvmTarget = org.jetbrains.kotlin.gradle.dsl.JvmTarget.JVM_17
}

val dotnetBundle = rootProject.file("runtime/StarryLoader.Host/bin/bundle")

val buildGenerator = tasks.register<Exec>("buildGenerator") {
    // Both builds compile parts of Il2CppInterop into the same folder.
    dependsOn(":patcher:lib:buildHost")
    val project = rootProject.file("runtime/StarryLoader.Generator")
    inputs.files(listOf("runtime/StarryLoader.Generator", "runtime/Cpp2IL", "third_party/Cpp2IL", "third_party/Il2CppInterop").map { folder ->
        rootProject.fileTree(folder) {
            include("**/*.cs", "**/*.csproj", "**/*.props")
            exclude("**/bin", "**/obj")
        }
    })
    outputs.dir(project.resolve("bin/bundle"))
    commandLine("dotnet", "build", project.path, "-c", "Release", "--nologo", "-p:GeneratePackageOnBuild=false")
}

val generatorLibraries = tasks.register<Sync>("generatorLibraries") {
    dependsOn(":patcher:lib:buildHost")
    from(dotnetBundle) { include("*.so") }
    into(layout.buildDirectory.dir("generator/lib/arm64-v8a"))
}

android.sourceSets["main"].apply {
    jniLibs.srcDir(layout.buildDirectory.dir("generator/lib"))
    assets.srcDir(rootProject.file("runtime/StarryLoader.Generator/bin/bundle"))
}

tasks.named("preBuild") { dependsOn(generatorLibraries, buildGenerator) }

dependencies {
    implementation(project(":patcher:lib"))
    // The Java half of .NET's cryptography. .NET doesn't start without it.
    implementation(files(dotnetBundle.resolve("libSystem.Security.Cryptography.Native.Android.jar")).builtBy(":patcher:lib:buildHost"))
    implementation("dev.rikka.shizuku:api:13.1.5")
    implementation("dev.rikka.shizuku:provider:13.1.5")
}
