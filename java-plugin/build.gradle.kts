plugins {
  java
}

group = "com.example.tuoni.command.hvnc"
version = "0.0.1"

repositories {
  mavenCentral()
}

dependencies {
  testImplementation("com.shelldot:tuoni-plugin-sdk:0.15.0")
  // Match the SDK used by the examples. Tuoni supplies it at runtime.
  // Add any implementation-only parser/library dependencies explicitly and package
  // their runtime classes in the distributed plugin; compileOnly is appropriate for
  // the host-provided SDK, not a new private dependency. See docs/building.md.
  compileOnly("com.shelldot:tuoni-plugin-sdk:0.15.0")
}

tasks.compileJava {
  options.release = 25
}

tasks.jar {
  // TODO: Replace the plugin identity before distributing your plugin.
  // These manifest attributes identify the provider to Tuoni, independently of its
  // command name and Java package. Choose a unique stable Plugin-Id, keep the version
  // aligned with project.version, and supply the actual provider/name/description/URL.
  // Preserve the service-provider registration and native resource names when
  // renaming the scaffold, or update their Java/build consumers together.
  manifest {
    attributes(
        "Plugin-Id" to "community.command.hvnc",
        "Plugin-Version" to project.version.toString(),
        "Plugin-Provider" to "community",
        "Plugin-Name" to "HVNC Command Plugin",
        "Plugin-Description" to "Hidden VNC with dirty-rect streaming for Windows agents",
        "Plugin-Url" to "https://github.com/shell-dot/tuoni-example-plugins"
    )
  }
}

val managedArtifacts: Map<String, String> = mapOf(
    "../exec-code/win/bin/Release/dotnet-exe/command-hvnc-execunit.dotnet_exe" to "command-hvnc.dotnet_exe",
    "../exec-code/win/bin/Release/dotnet-dll/command-hvnc-execunit.dotnet_dll" to "command-hvnc.dotnet_dll",
    "../exec-code/win/bin/Release/dotnet-dll/command-hvnc-execunit.dotnet_dll_method" to "command-hvnc.dotnet_dll_method"
)

val execUnitFormatsCheck by tasks.registering(JavaExec::class) {
  dependsOn(tasks.testClasses)
  classpath = sourceSets.test.get().runtimeClasspath
  mainClass.set("com.example.tuoni.command.hvnc.ExecUnitFormatsCheck")
}

tasks.check { dependsOn(execUnitFormatsCheck) }
tasks.test { exclude("**/ExecUnitFormatsCheck*.class") }

tasks.processResources {
  from("../exec-code/win-native/build") {
    include("command-hvnc.native32_dll", "command-hvnc.native64_dll")
  }
  managedArtifacts.forEach { (source, resource) ->
    from(source) { rename { resource } }
  }
  doFirst {
    for (name in listOf("command-hvnc.native32_dll", "command-hvnc.native64_dll")) {
      val file = file("../exec-code/win-native/build/$name")
      if (!file.isFile || file.length() == 0L) throw GradleException("Missing or empty $name")
    }
    managedArtifacts.keys.forEach { source ->
      val file = file(source)
      if (!file.isFile || file.length() == 0L) throw GradleException("Missing or empty $source")
    }
    val shellcode = file("src/main/resources/command-hvnc.shellcode")
    if (!shellcode.isFile || shellcode.length() == 0L) throw GradleException("Missing or empty shellcode")
  }
}
