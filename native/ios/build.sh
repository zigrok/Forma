#!/bin/bash
set -euo pipefail
cd "$(dirname "$0")/../.."
system=iOS
case "${RID:-iossimulator-arm64}" in
  iossimulator-arm64) sdk=iphonesimulator; triple=arm64-apple-ios16.0-simulator ;;
  ios-arm64) sdk=iphoneos; triple=arm64-apple-ios16.0 ;;
  tvossimulator-arm64) system=tvOS; sdk=appletvsimulator; triple=arm64-apple-tvos16.0-simulator ;;
  tvos-arm64) system=tvOS; sdk=appletvos; triple=arm64-apple-tvos16.0 ;;
  *) echo 'Expected iOS or tvOS arm64 simulator or device' >&2; exit 1 ;;
esac
out="$PWD/Artifacts/ios/$sdk"
mkdir -p "$out" "$PWD/Artifacts/ios/downloads"
sysroot=$(xcrun --sdk "$sdk" --show-sdk-path)
cmake -G Ninja -S native/ios -B "$out/text" -DCMAKE_SYSTEM_NAME="$system" -DCMAKE_OSX_SYSROOT="$sysroot" \
  -DCMAKE_OSX_ARCHITECTURES=arm64 -DCMAKE_OSX_DEPLOYMENT_TARGET=16.0 -DCMAKE_BUILD_TYPE=Release \
  -DFORMA_DOWNLOAD_DIR="$PWD/Artifacts/ios/downloads"
cmake --build "$out/text" --parallel 2 --target forma_dynamictext
native="$PWD/native/Forma.ThorVG"
source_dir="$out/thorvg"
if [[ ! -e "$source_dir/.patched" ]]; then
  mkdir -p "$source_dir"
  tar -cf - --exclude=.git -C external/ThorVG . | tar -xf - -C "$source_dir"
  patch -s -p1 -d "$source_dir" < "$native/patches/host-allocator.patch"
  touch "$source_dir/.patched"
fi
cat >"$out/ios.ini" <<CROSS
[binaries]
c = 'clang'
cpp = 'clang++'
ar = 'ar'
strip = 'strip'
[host_machine]
system = 'darwin'
cpu_family = 'aarch64'
cpu = 'arm64'
endian = 'little'
[built-in options]
cpp_args = ['-target','$triple','-isysroot','$sysroot','-DFORMA_THORVG_USE_HOST_ALLOCATOR']
c_args = ['-target','$triple','-isysroot','$sysroot']
CROSS
meson setup "$out/build" "$source_dir" --cross-file="$out/ios.ini" --buildtype=release --default-library=static \
  -Dengines=cpu -Dloaders=svg -Dsavers= -Dbindings=capi -Dtools= -Dtests=false -Dthreads=false -Dsimd=false \
  -Dpartial=false -Dlog=false -Dstatic=true -Dfile=false -Dextra= -Db_lundef=false
meson compile -j 2 -C "$out/build"
clang++ -target "$triple" -isysroot "$sysroot" -std=c++17 -O2 -fno-exceptions -fno-rtti -I"$native/include" \
  -I"$source_dir/inc" -c "$native/src/forma_thorvg.cpp" -o "$out/forma_thorvg.o"
xcrun libtool -static -o "$out/libforma_thorvg.a" "$out/forma_thorvg.o" "$out/build/src/libthorvg-1.a"

# Link every object, including entry points resolved through __Internal at runtime.
echo 'int main() { return 0; }' | xcrun --sdk "$sdk" clang++ -x c++ - -target "$triple" \
  -isysroot "$sysroot" -Wl,-all_load -x none "$out/libforma_thorvg.a" "$out"/text/lib/*.a -o "$out/link-test"
