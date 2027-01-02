#!/bin/sh
# Biên dịch Assets/PawAI/Editor/Android~/PawPush.java (Java 11, như Unity) với bản giả của Android + Firebase ở stubs/, rồi chạy thử trên "điện thoại giả".
# Không thay được lần build thật: bản giả chép theo tài liệu, có thể khác thư viện thật.
#   sh Tools/JavaCheck/check.sh
set -e
here=$(cd "$(dirname "$0")" && pwd)
out=$(mktemp -d)
trap 'rm -rf "$out"' EXIT
javac --release 11 -Xlint:all -Werror -d "$out" $(find "$here/stubs" -name '*.java') "$here/../../Assets/PawAI/Editor/Android~/PawPush.java" "$here/PawPushTest.java"
java -cp "$out" PawPushTest
