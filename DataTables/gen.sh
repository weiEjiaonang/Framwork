#!/bin/sh
set -e
cd "$(dirname "$0")"
dotnet ../Tools/Luban/Luban.dll \
  --conf luban.conf \
  -t client \
  -c cs-bin \
  -d bin \
  -x cs-bin.outputCodeDir=../Assets/Scripts/Config/Gen \
  -x bin.outputDataDir=../Assets/RawResources/Config
