# Local Development & Debugging Commands (Windows)

Quick reference of commented PowerShell commands for running, building, and debugging Vidyalaya on Android, Web/Desktop, and PostgreSQL.

---

## 1. Java (`JAVA_HOME`) for Android / Gradle Builds

Flutter's Android Gradle build requires `JAVA_HOME` to point to Android Studio's bundled JBR (no full Android Studio UI needed).

```powershell
# Set JAVA_HOME for the current PowerShell session only
$env:JAVA_HOME = "C:\Program Files\Android\Android Studio\jbr"

# Optional: Set JAVA_HOME permanently for your Windows user account (open a new terminal afterward)
[Environment]::SetEnvironmentVariable("JAVA_HOME", "C:\Program Files\Android\Android Studio\jbr", "User")
```

---

## 2. Running on a Physical Android Phone (USB)

```powershell
# 1. Enable Developer Options -> USB Debugging on the phone and connect via USB.
#    Verify the device is detected:
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" devices

# 2. Forward port 5000 over USB so the phone can reach Host.Api at http://localhost:5000
#    (Run this once per USB connection / reboot)
& "$env:LOCALAPPDATA\Android\Sdk\platform-tools\adb.exe" reverse tcp:5000 tcp:5000

# 3. Run Flutter on the phone (replace <device-id> from `flutter devices`)
$env:JAVA_HOME = "C:\Program Files\Android\Android Studio\jbr"
cd apps/school_app
flutter devices
flutter run -d <device-id> --dart-define=API_BASE_URL=http://localhost:5000
```

**While `flutter run` is active in the terminal:**
- Press **`r`** (lowercase) for **Hot Reload** (UI/layout changes).
- Press **`R`** (capital) for **Hot Restart** (re-runs `main()`, auth init, SignalR, and FCM token registration).
- Press **`q`** to quit.

---

## 3. Android Emulator (CLI-Only, Without Opening Android Studio)

```powershell
# 1. Install the emulator and a Google Play system image (one-time, ~1.5 GB download)
$env:JAVA_HOME = "C:\Program Files\Android\Android Studio\jbr"
$bin = "$env:LOCALAPPDATA\Android\Sdk\cmdline-tools\latest\bin"
& "$bin\sdkmanager.bat" "emulator" "system-images;android-35;google_apis_playstore;x86_64"

# 2. Create an AVD (one-time)
& "$bin\avdmanager.bat" create avd -n vidyalaya_api35 -k "system-images;android-35;google_apis_playstore;x86_64" -d "pixel_7"

# 3. Launch the emulator
& "$env:LOCALAPPDATA\Android\Sdk\emulator\emulator.exe" -avd vidyalaya_api35

# 4. In another terminal, run Flutter (Android emulator automatically maps 10.0.2.2 -> PC localhost)
cd apps/school_app
flutter run -d emulator-5554
# Or if Host.Api runs on a custom port:
flutter run -d emulator-5554 --dart-define=API_BASE_URL=http://10.0.2.2:5000
```

---

## 4. Building the Android Debug APK & Analyzing Dart Code

```powershell
# Analyze Flutter code (must pass with 0 warnings/errors)
cd apps/school_app
flutter analyze --no-fatal-infos

# Build debug APK directly via Gradle
$env:JAVA_HOME = "C:\Program Files\Android\Android Studio\jbr"
cd apps/school_app/android
.\gradlew.bat :app:assembleDebug
```

---

## 5. PostgreSQL (`vidyalaya-postgres`) Migration & Notification Debugging

```powershell
# Check running local Docker containers (Postgres, Azurite, MailHog)
docker ps --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"

# Apply a SQL migration file as school_owner
Get-Content db/migrations/0004_notifications_and_device_tokens.sql -Raw | docker exec -i vidyalaya-postgres psql -U school_owner -d vidyalaya_dev

# Inspect registered FCM device tokens (run as school_admin_bypass to bypass tenant RLS)
@'
SELECT "UserId", "Platform", "DeviceName", "IsActive", "LastSeenAt"
FROM identity.device_tokens
ORDER BY "LastSeenAt" DESC
LIMIT 10;
'@ | docker exec -i vidyalaya-postgres psql -U school_admin_bypass -d vidyalaya_dev

# Inspect recent notifications and deliveries
@'
SELECT "Id", "Title", "AudienceType", "Status", "CreatedAt"
FROM messaging.notifications
ORDER BY "CreatedAt" DESC
LIMIT 5;

SELECT d."RecipientId", d."Channel", d."Status", d."CreatedAt"
FROM messaging.deliveries d
ORDER BY d."CreatedAt" DESC
LIMIT 10;
'@ | docker exec -i vidyalaya-postgres psql -U school_admin_bypass -d vidyalaya_dev
```

> **Note on RLS policies**: Always use `NULLIF(current_setting('app.tenant_id', true), '')::uuid` in PostgreSQL RLS policies for `"TenantId"` columns so unset/reset connection-pool values (`""`) fail closed cleanly instead of throwing `22P02: invalid input syntax for type uuid: ""`.

---

## 6. Backend (.NET 10) Build

```powershell
# Full solution build (stop Host.Api in Visual Studio first if DLLs are locked)
dotnet build Vidyalaya.slnx

# Or build an individual module without locking Host.Api bin/
dotnet build src/Modules/Messaging/Messaging.Infrastructure/Messaging.Infrastructure.csproj --no-restore
```
