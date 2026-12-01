# M5-07 Android performance pass

The PRD targets 60 FPS on mid-range hardware and a 30 FPS floor on low-end hardware. Android now requests 60 FPS during Boot-launched matches and 30 FPS in menus and Results. Actual frame pacing depends on the phone and its display refresh mode. Unity can round the requested cap down to a display-rate divisor. [Unity frame-rate settings](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application-targetFrameRate.html)

## Build and capture

1. Open **File → Build Profiles → Android**, enable **Development Build**, and add `WOBBLE_PERFORMANCE_CAPTURE` to the profile's scripting defines. Build and Run on the low-end phone. Keep the same quality and display refresh settings for all runs. Record the model, Android version, app build or Git SHA, and quality setting.
2. Start at **Boot**. Enable items and hazards and play complete matches in **Bouncy Castle Fair**, **Giant Sandbox**, and **Toy Chest Showdown** against Mr. Jack. Trigger a pickup, hazard, and ragdoll KO where possible. For Mr. Jack, include his second phase. Return to Results to write each CSV.
3. Keep playing matches for about 15 minutes, then capture another complete **Toy Chest Showdown** match at the same settings. Note any throttling, major frame pacing changes, or whether Android thermal status is unavailable on the phone. The recorder polls thermal status every five seconds on Android 10 and later when supported. [Android thermal status API](https://developer.android.com/reference/android/os/PowerManager#getCurrentThermalStatus())
4. Run a separate pass with Unity Profiler attached. In **CPU Usage**, check steady combat for repeating `GC.Alloc` and inspect physics marker times and repeated fixed steps. Check the busiest hazard, phase transition and KO frames in **Rendering** and **Physics**. Save your capture and record findings. Keep Deep Profiling off for baseline timing. [Unity physics profiling](https://docs.unity3d.com/6000.3/Documentation/Manual/physics-performance-issues.html)

The recorder excludes loading, Results, paused frames and background frames. It includes round transitions and KO presentation. It writes to `Application.persistentDataPath/Performance`, normally `/sdcard/Android/data/<package>/files/Performance`. Each match has a bounded buffer. Aborted or truncated captures are useful for diagnosis but do not count as completed evidence. Missing counters are reported as unavailable. The timing counters come from completed frames and are supplemented by the Unity Profiler for diagnosis. [Unity ProfilerRecorder](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Unity.Profiling.ProfilerRecorder.html)

## Review and mark the task

Copy the CSVs to `Logs/Performance` (ignored by Git). Replace the example names below with the filenames printed in Logcat. Preview an individual file with:

```powershell
python Tools/tasks/android_performance.py Logs/Performance/ToyChestShowdown-baseline.csv
```

Save `Logs/Performance/M5-07.json` next to the captures:

```json
{
  "device": "<model and Android version>",
  "build": "<app build or Git SHA>",
  "baseline_captures": [
    "BouncyCastleFair-baseline.csv",
    "GiantSandbox-baseline.csv",
    "ToyChestShowdown-baseline.csv"
  ],
  "warm_boss_capture": "ToyChestShowdown-warm.csv",
  "gc_review": "<steady-state allocations, spikes and Profiler capture reference>",
  "physics_review": "<simulation cost, repeated fixed steps and Profiler capture reference>",
  "thermal_review": "<warm-up time, thermal status and pacing compared with baseline>"
}
```

Check the PRD floor using the 95th-percentile frame time against the **33.33 ms** budget, allowing 0.1 ms for timing jitter. The architecture draw-call budget is **fewer than 150** at peak. The verifier also requires GC and physics measurements and flags Android's severe thermal status or worse. Review repeating allocations and expensive physics frames before signing off. If the phone exposes no thermal status, record the warm run's observations and frame-time change in the thermal review. Investigate failures with the saved Profiler capture and rerun on the same device after tuning.

```powershell
python Tools/tasks/tick_tasks.py --complete M5-07
```

Device evidence is pending. Synthetic CSV checks validate the tool only.
