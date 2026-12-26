#!/usr/bin/env bash
# Builds libmpv-2.dll for Windows with only what a player of films and channels needs, on any Linux PC:
#
#     small-mpv/build.sh x86_64|aarch64 [work folder]
#
# It plays everything mpv's own build plays from files and HLS, draws with Direct3D 11 and sounds through WASAPI. Left out:
# encoders, scripts, discs, capture, OpenGL, Vulkan and a command line player. No part is under the GPL: mpv and FFmpeg are built
# under the LGPL, version 2.1 or later. Every source is a released version, unchanged, held to the commit written here.
#
# Needs git, curl, cmake, ninja, nasm, pkg-config and python3 with venv.
set -euo pipefail
CPU=${1:?x86_64 or aarch64}
HERE=$(cd "$(dirname "$0")" && pwd)
WORK=${2:-$HERE/work}
TARGET=$CPU-w64-mingw32
JOBS=$(nproc)
mkdir -p "$WORK"
cd "$WORK"
WORK=$PWD
OUT=$WORK/$CPU
PREFIX=$OUT/prefix

# The compiler: LLVM with mingw-w64's headers, for both processors.
TOOL=20261215
TOOL_HASH=7f4e94c4c3a22644d55d161c15c3c0cb4aae2373a83af87e460bb8c0af7058be

# Name, address, release and its commit.
SOURCES=(
    "mpv mpv-player/mpv v0.42.0 b0841e8c4d156b8403dc1876c4cbd9011eb583f3"
    "ffmpeg FFmpeg/FFmpeg n9.1 74e4393595cf2b5857f0da925c4e0dd74ea306e5"
    "libplacebo haasn/libplacebo v7.387.0 275f7dea27924cdd34ab2e6c20e448b6bc4fab65"
    "dav1d videolan/dav1d 1.6.0 fea5342874fecce9020b0580073962b1e4999b15"
    "libass libass/libass 0.17.5 4a05d8127f525943ebf45fdc6497c9e665947f0d"
    "harfbuzz harfbuzz/harfbuzz 15.2.0 ed51d202cfd0c29372d3ee056eb0dc715688a410"
    "fribidi fribidi/fribidi v1.0.18 15393e4937aa95bcf865d92143735746aeb654fa"
    "freetype freetype/freetype VER-2-15-0 37515cf56ba3349656049edbed89ffc6f6466f2d"
    "zlib madler/zlib v1.4 99623ef7097352da7993ba614161fd6a311e046e"
    "shaderc google/shaderc v2026.5 a990be083b48bd2357fe0c2db553ca92ac125494"
    "spirv-cross KhronosGroup/SPIRV-Cross vulkan-sdk-1.4.370.0 9386697ee5848b5244ebd39009568822a9d915bb"
)

source_of() {
    local name=$1 address=$2 release=$3 commit=$4
    if [ ! -d "$name" ]; then
        git -c advice.detachedHead=false clone -q --depth 1 -b "$release" "https://github.com/$address.git" "$name"
    fi
    [ "$(git -C "$name" rev-parse HEAD)" = "$commit" ] || { echo "$name isn't the commit it should be" >&2; return 1; }
}

# shaderc names the commits of its own parts in DEPS.
shaderc_parts() {
    local part folder address
    for part in glslang:glslang:KhronosGroup/glslang spirv_headers:spirv-headers:KhronosGroup/SPIRV-Headers spirv_tools:spirv-tools:KhronosGroup/SPIRV-Tools; do
        IFS=: read -r part folder address <<<"$part"
        [ -d "shaderc/third_party/$folder/.git" ] && continue
        git init -q "shaderc/third_party/$folder"
        git -C "shaderc/third_party/$folder" fetch -q --depth 1 "https://github.com/$address.git" "$(sed -n "s/.*'${part}_revision': '\([0-9a-f]*\)'.*/\1/p" shaderc/DEPS)"
        git -C "shaderc/third_party/$folder" -c advice.detachedHead=false checkout -q FETCH_HEAD
    done
}

fetch_all() {
    if [ ! -d tool ]; then
        curl -sfL --retry 3 -o tool.tar.xz "https://github.com/mstorsjo/llvm-mingw/releases/download/$TOOL/llvm-mingw-$TOOL-ucrt-ubuntu-22.04-x86_64.tar.xz"
        echo "$TOOL_HASH  tool.tar.xz" | sha256sum -c --quiet
        mkdir tool && tar -xf tool.tar.xz -C tool --strip-components 1
    fi
    [ -d venv ] || { python3 -m venv venv && venv/bin/pip -q install meson==1.13.1 jinja2; }
    local source running=()
    for source in "${SOURCES[@]}"; do
        # shellcheck disable=SC2086
        source_of $source & running+=($!)
    done
    for source in "${running[@]}"; do wait "$source"; done
    git -C libplacebo submodule --quiet update --init --depth 1 3rdparty/glad 3rdparty/jinja 3rdparty/markupsafe 3rdparty/fast_float 3rdparty/Vulkan-Headers
    shaderc_parts
}

fetch_all
export PATH=$WORK/tool/bin:$WORK/venv/bin:$PATH
export PKG_CONFIG_LIBDIR=$PREFIX/lib/pkgconfig
unset PKG_CONFIG_PATH
SMALL="-ffunction-sections -fdata-sections"
mkdir -p "$PREFIX/lib/pkgconfig"

cat >"$OUT/cross.txt" <<END
[binaries]
c = '$TARGET-clang'
cpp = '$TARGET-clang++'
ar = '$TARGET-ar'
strip = '$TARGET-strip'
windres = '$TARGET-windres'
dlltool = '$TARGET-dlltool'
nasm = 'nasm'
pkg-config = 'pkg-config'
[host_machine]
system = 'windows'
cpu_family = '$CPU'
cpu = '$CPU'
endian = 'little'
[built-in options]
buildtype = 'release'
default_library = 'static'
prefer_static = true
prefix = '$PREFIX'
libdir = 'lib'
wrap_mode = 'nodownload'
c_args = ['-ffunction-sections', '-fdata-sections', '-I$PREFIX/include']
cpp_args = ['-ffunction-sections', '-fdata-sections', '-I$PREFIX/include']
c_link_args = ['-static', '-Wl,--gc-sections', '-L$PREFIX/lib']
cpp_link_args = ['-static', '-Wl,--gc-sections', '-L$PREFIX/lib']
END

# with_meson <name> <options>: builds and installs one part, once.
with_meson() {
    local name=$1; shift
    [ -f "$OUT/$name.done" ] && return
    rm -rf "${OUT:?}/$name"
    meson setup "$OUT/$name" "$name" --cross-file "$OUT/cross.txt" "$@" >"$OUT/$name.log" 2>&1 && ninja -C "$OUT/$name" -j "$JOBS" install >>"$OUT/$name.log" 2>&1 || { tail -40 "$OUT/$name.log"; return 1; }
    touch "$OUT/$name.done"
    echo "$CPU: $name"
}

with_cmake() {
    local name=$1; shift
    [ -f "$OUT/$name.done" ] && return
    rm -rf "${OUT:?}/$name"
    { cmake -S "$name" -B "$OUT/$name" -G Ninja -DCMAKE_BUILD_TYPE=Release -DCMAKE_INSTALL_PREFIX="$PREFIX" -DCMAKE_INSTALL_LIBDIR=lib \
        -DCMAKE_SYSTEM_NAME=Windows -DCMAKE_SYSTEM_PROCESSOR="$CPU" -DCMAKE_FIND_ROOT_PATH="$PREFIX" \
        -DCMAKE_C_COMPILER="$TARGET-clang" -DCMAKE_CXX_COMPILER="$TARGET-clang++" -DCMAKE_RC_COMPILER="$TARGET-windres" \
        -DCMAKE_C_FLAGS="$SMALL" -DCMAKE_CXX_FLAGS="$SMALL" -DBUILD_SHARED_LIBS=OFF "$@" &&
        ninja -C "$OUT/$name" -j "$JOBS" install; } >"$OUT/$name.log" 2>&1 || { tail -40 "$OUT/$name.log"; return 1; }
    touch "$OUT/$name.done"
    echo "$CPU: $name"
}

zlib_part() {
    [ -f "$OUT/zlib.done" ] && return
    rm -rf "$OUT/zlib" && cp -r zlib "$OUT/zlib"
    { make -C "$OUT/zlib" -f win32/Makefile.gcc -j "$JOBS" PREFIX="$TARGET-" CC="$TARGET-clang" CFLAGS="-O3 $SMALL" libz.a &&
        cp "$OUT/zlib/libz.a" "$PREFIX/lib/" && mkdir -p "$PREFIX/include" && cp "$OUT"/zlib/z{lib,conf}.h "$PREFIX/include/"; } >"$OUT/zlib.log" 2>&1 || { tail -40 "$OUT/zlib.log"; return 1; }
    printf 'prefix=%s\nName: zlib\nDescription: zlib\nVersion: %s\nLibs: -L${prefix}/lib -lz\nCflags: -I${prefix}/include\n' \
        "$PREFIX" "$(sed -n 's/#define ZLIB_VERSION "\(.*\)"/\1/p' zlib/zlib.h)" >"$PREFIX/lib/pkgconfig/zlib.pc"
    touch "$OUT/zlib.done"
    echo "$CPU: zlib"
}

# What turns a shader into Direct3D's language.
shaders() {
    with_cmake shaderc -DSHADERC_SKIP_TESTS=ON -DSHADERC_SKIP_EXAMPLES=ON -DSHADERC_SKIP_COPYRIGHT_CHECK=ON -DSHADERC_ENABLE_WERROR_COMPILE=OFF -DSPIRV_SKIP_EXECUTABLES=ON -DSPIRV_WERROR=OFF
    cp "$PREFIX/lib/pkgconfig/shaderc_combined.pc" "$PREFIX/lib/pkgconfig/shaderc.pc"
    grep -q -- -lc++ "$PREFIX/lib/pkgconfig/shaderc.pc" || sed -i 's/^Libs:.*/& -lc++/' "$PREFIX/lib/pkgconfig/shaderc.pc"
    with_cmake spirv-cross -DSPIRV_CROSS_CLI=OFF -DSPIRV_CROSS_ENABLE_TESTS=OFF -DSPIRV_CROSS_SHARED=OFF -DSPIRV_CROSS_ENABLE_CPP=OFF -DSPIRV_CROSS_ENABLE_MSL=OFF
    # The parts that use it ask for its shared library by this name.
    printf 'prefix=%s\nName: spirv-cross-c-shared\nDescription: SPIRV-Cross\nVersion: %s\nLibs: -L${prefix}/lib -lspirv-cross-c -lspirv-cross-hlsl -lspirv-cross-glsl -lspirv-cross-reflect -lspirv-cross-core -lc++\nCflags: -I${prefix}/include/spirv_cross\n' \
        "$PREFIX" "$(awk '/VERSION_(MAJOR|MINOR|PATCH) /{gsub(/[^0-9]/,"",$NF); v=v s $NF; s="."} END{print v}' <(grep '#define SPVC_C_API' spirv-cross/spirv_cross_c.h))" >"$PREFIX/lib/pkgconfig/spirv-cross-c-shared.pc"
}

letters() {
    with_meson freetype -D{brotli,bzip2,harfbuzz,png,tests}=disabled -Dzlib=system
    with_meson fribidi -D{tests,docs,bin}=false
    with_meson harfbuzz -Dauto_features=disabled -Dfreetype=enabled -D{tests,utilities,docs}=disabled
    with_meson libass -Dauto_features=disabled -D{directwrite,asm}=enabled
}

ffmpeg_part() {
    [ -f "$OUT/ffmpeg.done" ] && return
    rm -rf "$OUT/ffmpeg" && mkdir -p "$OUT/ffmpeg"
    local filters=buffer,buffersink,abuffer,abuffersink,null,anull,format,aformat,scale,aresample,pan,volume,atempo,bwdif,yadif,setpts,asetpts,crop,hflip,vflip,rotate,transpose
    (cd "$OUT/ffmpeg" && "$WORK/ffmpeg/configure" --prefix="$PREFIX" --enable-cross-compile --cross-prefix="$TARGET-" --cc="$TARGET-clang" --cxx="$TARGET-clang++" \
        --arch="$CPU" --target-os=mingw32 --pkg-config=pkg-config --pkg-config-flags=--static --enable-static --disable-shared \
        --disable-autodetect --disable-programs --disable-doc --disable-debug --disable-avdevice --disable-encoders --disable-muxers --disable-filters --disable-devices \
        --enable-filter="$filters" --enable-w32threads --enable-schannel --enable-zlib --enable-libdav1d --enable-d3d11va --enable-dxva2 \
        --extra-cflags="$SMALL -I$PREFIX/include" --extra-ldflags="-static -L$PREFIX/lib" &&
        make -j "$JOBS" install) >"$OUT/ffmpeg.log" 2>&1 || { tail -40 "$OUT/ffmpeg.log"; return 1; }
    touch "$OUT/ffmpeg.done"
    echo "$CPU: ffmpeg"
}

zlib_part
shaders & PARTS=($!)
{ with_meson dav1d -D{enable_tools,enable_tests}=false; ffmpeg_part; } & PARTS+=($!)
letters & PARTS+=($!)
for part in "${PARTS[@]}"; do wait "$part"; done
with_meson libplacebo -Dauto_features=disabled -D{d3d11,shaderc,dovi}=enabled -D{demos,tests,bench,fuzz}=false
with_meson mpv -Dauto_features=disabled -Ddefault_library=shared -D{gpl,cplayer,build-date}=false -Dlibmpv=true -Dgl=disabled \
    -D{d3d11,shaderc,spirv-cross,d3d-hwaccel,wasapi,zlib,win32-threads,vector}=enabled
"$TARGET-strip" -o "$OUT/libmpv-2.dll" "$PREFIX/bin/libmpv-2.dll"

# The library with every part's licence, as each of them asks.
grep -q '"LGPL version 2.1 or later"' "$OUT/ffmpeg/config.h"
rm -rf "$OUT/pack" && mkdir -p "$OUT/pack/licences"
cp "$OUT/libmpv-2.dll" "$OUT/pack/"
for text in mpv/LICENSE.LGPL mpv/Copyright ffmpeg/COPYING.LGPLv2.1 ffmpeg/LICENSE.md libplacebo/LICENSE dav1d/COPYING libass/COPYING harfbuzz/COPYING \
    fribidi/COPYING freetype/LICENSE.TXT freetype/docs/FTL.TXT zlib/LICENSE shaderc/LICENSE spirv-cross/LICENSE \
    shaderc/third_party/glslang/LICENSE.txt shaderc/third_party/spirv-tools/LICENSE shaderc/third_party/spirv-headers/LICENSE \
    libplacebo/3rdparty/fast_float/LICENSE-MIT tool/LICENSE.TXT \
    tool/$TARGET/share/mingw32/COPYING.{MinGW-w64-runtime,winpthreads}.txt; do
    [ -f "$text" ] || { echo "no licence at $text" >&2; exit 1; }
    cp "$text" "$OUT/pack/licences/$(sed 's#shaderc/third_party/##; s#libplacebo/3rdparty/##; s#^tool/.*/#mingw-w64-#; s#^tool/#llvm-#; s#/docs/#/#; s#/#-#g' <<<"$text")"
done
{ echo "Built by small-mpv/build.sh from these releases, unchanged:"; printf '%s\n' "${SOURCES[@]}"; } >"$OUT/pack/sources.txt"
(cd "$OUT/pack" && find . -exec touch -d 2026-01-01T00:00Z {} + && find . -type f | sort | python3 -c '
import sys, zipfile
with zipfile.ZipFile(sys.argv[1], "w", zipfile.ZIP_DEFLATED) as pack:
    for name in sys.stdin.read().split(): pack.write(name)' "$OUT/libmpv-small-$CPU.zip")
sha256sum "$OUT/libmpv-small-$CPU.zip"
ls -l "$OUT/libmpv-2.dll"
# Only Windows' own libraries may be asked for.
"$TARGET-objdump" -p "$OUT/libmpv-2.dll" | sed -n 's/.*DLL Name: //p' | sort -f | tr '\n' ' '
