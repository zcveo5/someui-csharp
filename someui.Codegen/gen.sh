#!/usr/bin/env bash
set -e
cd ..
pwd=$(pwd)
echo "$pwd"
rm -f ./someui/CABIBinds/GeneratedExports.g.cs
dotnet build ./someui/someui.csproj -c Release
dotnet run --project ./someui.Codegen/someui.Codegen.csproj -- \
  ./someui/bin/Release/net11.0/someui.dll \
  ./someui/CABIBinds/GeneratedExports.g.cs