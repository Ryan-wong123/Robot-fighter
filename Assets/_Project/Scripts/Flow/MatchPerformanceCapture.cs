#if UNITY_ANDROID && DEVELOPMENT_BUILD && WOBBLE_PERFORMANCE_CAPTURE && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using WobbleBrawl.Core;

namespace WobbleBrawl.Flow
{
    public sealed class MatchPerformanceCapture : MonoBehaviour
    {
        private const int Capacity = 36000;
        private const double ThermalIntervalSeconds = 5;
        private const int AndroidThermalApiLevel = 29;
        private const long Unavailable = -1;

        private struct Sample
        {
            public float FrameMilliseconds;
            public long DrawCalls;
            public long GcBytes;
            public long PhysicsNanoseconds;
            public int FixedSteps;
            public int ThermalStatus;
        }

        private readonly Sample[] _samples = new Sample[Capacity];
        private ProfilerRecorder _drawCalls;
        private ProfilerRecorder _gcBytes;
        private ProfilerRecorder _physics;
        private AndroidJavaObject _powerManager;
        private string _arena;
        private string _physicsMarker;
        private double _nextThermalRead;
        private int _thermalStatus = (int)Unavailable;
        private int _count;
        private int _fixedSteps;
        private int _previousFixedSteps;
        private int _quality;
        private int _targetFps;
        private double _refreshHz;
        private bool _capture;
        private bool _truncated;
        private bool _previousFrameIncluded;
        private bool _applicationPaused;

        public void Begin(string arena)
        {
            _arena = arena;
            _count = 0;
            _fixedSteps = 0;
            _previousFixedSteps = 0;
            _truncated = false;
            _previousFrameIncluded = false;
            _quality = QualitySettings.GetQualityLevel();
            _targetFps = Application.targetFrameRate;
            _refreshHz = Screen.currentResolution.refreshRateRatio.value;
            _thermalStatus = (int)Unavailable;
            _nextThermalRead = 0;
            _powerManager = OpenPowerManager();

            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            _drawCalls = Open(handles, "Draw Calls Count");
            _gcBytes = Open(handles, "GC Allocated In Frame");
            _physicsMarker = "Physics.Processing";
            _physics = Open(handles, _physicsMarker);
            if (!_physics.Valid)
            {
                _physicsMarker = "Physics.Simulate";
                _physics = Open(handles, _physicsMarker);
            }
            if (!_physics.Valid)
            {
                _physicsMarker = "";
            }
            _capture = true;
        }

        private static ProfilerRecorder Open(List<ProfilerRecorderHandle> handles, string name)
        {
            foreach (var handle in handles)
            {
                if (ProfilerRecorderHandle.GetDescription(handle).Name == name)
                {
                    return new ProfilerRecorder(handle, 1,
                        ProfilerRecorderOptions.Default | ProfilerRecorderOptions.StartImmediately);
                }
            }
            return default;
        }

        private static long Read(ProfilerRecorder recorder) =>
            recorder.Valid && recorder.Count > 0 ? recorder.LastValue : Unavailable;

        private void FixedUpdate()
        {
            if (_capture)
            {
                _fixedSteps++;
            }
        }

        private void OnApplicationPause(bool paused)
        {
            _applicationPaused = paused;
            _previousFrameIncluded = false;
            _previousFixedSteps = 0;
            _fixedSteps = 0;
        }

        private void Update()
        {
            if (!_capture)
            {
                return;
            }

            bool include = !_applicationPaused && Application.isFocused && !MatchPause.IsPaused;
            if (include && _previousFrameIncluded)
            {
                if (_count == _samples.Length)
                {
                    _truncated = true;
                }
                else
                {
                    _samples[_count++] = new Sample
                    {
                        FrameMilliseconds = Time.unscaledDeltaTime * 1000f,
                        DrawCalls = Read(_drawCalls),
                        GcBytes = Read(_gcBytes),
                        PhysicsNanoseconds = _previousFixedSteps == 0 ? 0 : Read(_physics),
                        FixedSteps = _previousFixedSteps,
                        ThermalStatus = _thermalStatus
                    };
                }
            }

            _previousFrameIncluded = include;
            _previousFixedSteps = _fixedSteps;
            _fixedSteps = 0;
            if (include)
            {
                PollThermalStatus();
            }
        }

        public void Finish(bool completed)
        {
            if (!_capture)
            {
                return;
            }

            _capture = false;
            CloseResources();
            if (_count == 0)
            {
                return;
            }

            try
            {
                var folder = Path.Combine(Application.persistentDataPath, "Performance");
                Directory.CreateDirectory(folder);
                var timestamp = DateTime.UtcNow.ToString("yyyyMMddTHHmmssfff", CultureInfo.InvariantCulture);
                var path = Path.Combine(folder, $"{Path.GetFileName(_arena)}-{timestamp}.csv");
                using var writer = new StreamWriter(path);
                writer.WriteLine("arena,completed,truncated,quality,target_fps,refresh_hz,physics_marker");
                writer.WriteLine(FormattableString.Invariant(
                    $"{_arena},{(completed ? 1 : 0)},{(_truncated ? 1 : 0)},{_quality},{_targetFps},{_refreshHz:F2},{_physicsMarker}"));
                writer.WriteLine("frame_ms,draw_calls,gc_bytes,physics_ns,fixed_steps,thermal_status");
                for (int index = 0; index < _count; index++)
                {
                    Sample sample = _samples[index];
                    writer.WriteLine(FormattableString.Invariant(
                        $"{sample.FrameMilliseconds:F4},{sample.DrawCalls},{sample.GcBytes},{sample.PhysicsNanoseconds},{sample.FixedSteps},{sample.ThermalStatus}"));
                }

                Debug.Log($"Performance capture saved to {path}");
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("Could not write the Android performance capture.");
            }
        }

        private static AndroidJavaObject OpenPowerManager()
        {
            try
            {
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                if (version.GetStatic<int>("SDK_INT") < AndroidThermalApiLevel)
                {
                    return null;
                }

                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                return activity?.Call<AndroidJavaObject>("getSystemService", "power");
            }
            catch (AndroidJavaException)
            {
                return null;
            }
        }

        private void PollThermalStatus()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (_powerManager == null || now < _nextThermalRead)
            {
                return;
            }

            _nextThermalRead = now + ThermalIntervalSeconds;
            try
            {
                _thermalStatus = _powerManager.Call<int>("getCurrentThermalStatus");
            }
            catch (AndroidJavaException)
            {
                _thermalStatus = (int)Unavailable;
                _powerManager.Dispose();
                _powerManager = null;
            }
        }

        private void CloseResources()
        {
            _drawCalls.Dispose();
            _gcBytes.Dispose();
            _physics.Dispose();
            _powerManager?.Dispose();
            _powerManager = null;
        }

        private void OnDestroy()
        {
            if (_capture)
            {
                CloseResources();
            }
        }
    }
}
#endif
