set -eu
adb install -r "$(find Android -maxdepth 1 -name '*.apk' -print -quit)"
adb shell am start -W -n ge.glgoffice.invoices.preview/ge.glgoffice.invoices.MainActivity --ez sample true
adb shell uiautomator dump /sdcard/view.xml
adb exec-out cat /sdcard/view.xml > /tmp/view.xml
grep -q '14.00' /tmp/view.xml || { adb logcat -d -s AndroidRuntime; exit 1; }
if grep -q 'android.widget.EditText' /tmp/view.xml; then exit 1; fi
adb exec-out screencap -p > Android.png
