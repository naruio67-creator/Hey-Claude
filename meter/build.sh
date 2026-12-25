#!/bin/sh
# Builds the meter here, for .NET Framework 4.8, which Windows 10 and 11 already have. build.sh <output folder> [test]
set -e
cd "$(dirname "$0")"; O=${1:?output folder}; mkdir -p "$O"
R="-langversion:7 -optimize+ -platform:anycpu -nostdlib -noconfig -lib:/usr/lib/mono/4.8-api -r:mscorlib.dll -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Web.Extensions.dll
 -resource:fonts/MeterCinzel.ttf,MeterCinzel.ttf -resource:fonts/ShareTechMono-Regular.ttf,ShareTechMono-Regular.ttf -resource:fonts/ChakraPetch-SemiBold.ttf,ChakraPetch-SemiBold.ttf"
mcs $R -target:winexe -win32icon:../app/icon.ico -out:"$O/HeyClaudeMeter.exe" *.cs
if [ "$2" = test ]; then mcs $R -main:T -out:"$O/tests.exe" *.cs tests/Test.cs; fi
