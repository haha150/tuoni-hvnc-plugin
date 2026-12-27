ARG BUILDER_IMAGE

FROM ${BUILDER_IMAGE} AS gradle-seed

FROM mono:6 AS csharp-build
WORKDIR /build/exec-code/win
COPY exec-code/win/ .
RUN set -eu; \
    for format in shellcode dotnet-exe dotnet-dll; do \
        msbuild command-hvnc-execunit.csproj /p:Configuration=Release /p:PostBuildEvent= /p:ExecUnitFormat="$format"; \
    done

FROM debian:bookworm-slim AS shellcode-build
RUN apt-get update \
    && apt-get install -y --no-install-recommends wine \
    && rm -rf /var/lib/apt/lists/*
ENV WINEDEBUG=-all \
    WINEDLLOVERRIDES=mscoree,mshtml= \
    WINEARCH=win64
WORKDIR /build/exec-code/win
COPY --from=csharp-build /build/exec-code/win/ .
RUN wine ./donut.exe -z 1 -e 1 \
        -o bin/Release/command-hvnc-execunit.shellcode \
        -i bin/Release/command-hvnc-execunit.exe \
    && test -s bin/Release/command-hvnc-execunit.shellcode

FROM debian:bookworm-slim AS windows-native-build
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        g++-mingw-w64-i686-posix g++-mingw-w64-x86-64-posix python3 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /build
COPY exec-code/win-native/ exec-code/win-native/
COPY scripts/verify_windows_native.py scripts/verify_windows_native.py
RUN bash exec-code/win-native/build_windows.sh

FROM scratch AS windows-native-artifacts
COPY --from=windows-native-build /build/exec-code/win-native/build/ /

FROM gradle-seed AS java-build
ENV GRADLE_USER_HOME=/opt/gradle-home
WORKDIR /build
COPY java-plugin/ java-plugin/
COPY --from=windows-native-build /build/exec-code/win-native/build/ exec-code/win-native/build/
COPY --from=csharp-build /build/exec-code/win/ /build/exec-code/win/
COPY --from=shellcode-build /build/exec-code/win/bin/Release/command-hvnc-execunit.shellcode /build/java-plugin/src/main/resources/command-hvnc.shellcode
WORKDIR /build/java-plugin
ARG GRADLE_CACHE_ID
RUN --mount=type=cache,id=${GRADLE_CACHE_ID},target=/opt/gradle-home,from=gradle-seed,source=/opt/gradle-home,sharing=locked \
    sh ./gradlew build --no-daemon --build-cache

FROM scratch AS dotnet-artifacts
COPY --from=csharp-build /build/exec-code/win/bin/Release/dotnet-exe/command-hvnc-execunit.dotnet_exe /command-hvnc-execunit.dotnet_exe
COPY --from=csharp-build /build/exec-code/win/bin/Release/dotnet-dll/command-hvnc-execunit.dotnet_dll /command-hvnc-execunit.dotnet_dll
COPY --from=csharp-build /build/exec-code/win/bin/Release/dotnet-dll/command-hvnc-execunit.dotnet_dll_method /command-hvnc-execunit.dotnet_dll_method

FROM scratch AS artifacts
COPY --from=windows-native-artifacts / /
COPY --from=dotnet-artifacts / /
COPY --from=shellcode-build /build/exec-code/win/bin/Release/command-hvnc-execunit.shellcode /command-hvnc-execunit.shellcode
COPY --from=java-build /build/java-plugin/build/libs/command-plugin-hvnc-0.0.1.jar /command-plugin-hvnc-0.0.1.jar
