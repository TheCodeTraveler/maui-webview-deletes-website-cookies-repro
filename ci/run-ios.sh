#!/usr/bin/env bash
# Runs every case on a new simulator and checks that the website's sign-in cookie is kept
set -u -o pipefail

bundle="com.example.websitecookiesrepro"
mkdir -p results
rm -f results/ios-results.txt
app=$(find bin/Release/net11.0-ios/iossimulator-arm64 -maxdepth 1 -name "*.app" | head -1)
[ -n "$app" ] || { echo "No app found."; exit 1; }

runtime="com.apple.CoreSimulator.SimRuntime.iOS-27-2"
device=$(xcrun simctl create "${DEVICE_NAME:-website-cookies-repro}" com.apple.CoreSimulator.SimDeviceType.iPhone-17-Pro "$runtime") || exit 1
trap 'xcrun simctl shutdown "$device"; xcrun simctl delete "$device"' EXIT
xcrun simctl bootstatus "$device" -b

failed=0
for case in empty app-cookie no-cookies workaround; do
    log="results/ios-$case.log"
    # Every case starts without stored cookies
    xcrun simctl uninstall "$device" "$bundle" > /dev/null 2>&1
    xcrun simctl install "$device" "$app" || exit 1
    SIMCTL_CHILD_REPRO_CASE="$case" xcrun simctl launch --console --terminate-running-process "$device" "$bundle" > "$log" 2>&1 &
    launch=$!
    for _ in $(seq 1 60); do
        sleep 2
        grep -aq "case=$case DONE" "$log" && break
        kill -0 "$launch" 2> /dev/null || break
    done
    sleep 3
    xcrun simctl io "$device" screenshot "results/ios-$case.png"

    echo "--- $case"
    grep -a "COOKIEREPRO" "$log"
    if grep -aq "case=$case DONE signedIn=yes" "$log" && grep -a "case=$case REQUEST GET /account " "$log" | grep -q "session=signed-in"; then
        echo "RESULT ios case=$case still signed in" | tee -a results/ios-results.txt
    else
        echo "RESULT ios case=$case NOT signed in" | tee -a results/ios-results.txt
        failed=1
    fi
    xcrun simctl terminate "$device" "$bundle" > /dev/null 2>&1
    wait "$launch"
done

exit "$failed"
