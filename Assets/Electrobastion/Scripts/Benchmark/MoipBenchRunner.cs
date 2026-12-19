using System;
using System.Collections;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Process = System.Diagnostics.Process;

internal sealed class MoipBenchRunner : MonoBehaviour
{
    private const string Flag = "-moip-bench";
    private const string Route = "menu-wave1-v1";
    private const int Seed = 2027;
    private const int WarmupShots = 3;
    private const int MeasuredShots = 20;
    private const double GameWarmupSeconds = 2;
    private const double GameEndSeconds = 11;

    private enum Phase { FirstMenu, MenuWarmup, Menu, FirstWave, WaveWarmup, Wave, Finished }

    private readonly Window _window = new();
    private string _output;
    private ElectrobastionCanvasUIController _ui;
    private ElectrobastionBastionShooter _shooter;
    private bool _sceneReady;
    private Phase _phase;
    private double _bootTime;
    private double _firstMenu;
    private double _reloadRequested;
    private double _firstWave;
    private double _windowStart;
    private int _shots;
    private int _shotCost;
    private float _waveStartHp;
    private JObject _menu;
    private JObject _game;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        string output = null;
        MoipBenchRunner runner = null;
        try
        {
            string[] args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, Flag);
            if (flag < 0)
            {
                return;
            }

            if (flag + 1 >= args.Length || !Path.IsPathFullyQualified(args[flag + 1]) ||
                !string.Equals(Path.GetExtension(args[flag + 1]), ".json", StringComparison.OrdinalIgnoreCase))
            {
                throw new ArgumentException($"Usage: {Flag} <absolute path to output.json>");
            }

            output = Path.GetFullPath(args[flag + 1]);
            double bootTime = Time.realtimeSinceStartupAsDouble;
            GameObject host = new("MOIP benchmark");
            DontDestroyOnLoad(host);
            runner = host.AddComponent<MoipBenchRunner>();
            runner._output = output;
            runner._bootTime = bootTime;
            runner._window.Initialize();
            SceneManager.sceneLoaded += runner.OnSceneLoaded;
            runner.StartCoroutine(runner.Run());
        }
        catch (Exception error)
        {
            if (runner != null)
            {
                runner.Finish(error);
            }
            else
            {
                QuitWithError(output, error);
            }
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        try
        {
            if (_sceneReady || (_phase != Phase.FirstMenu && _phase != Phase.FirstWave))
            {
                throw new InvalidOperationException($"Unexpected scene load during {_phase}: {scene.name}.");
            }

            if (_phase == Phase.FirstWave)
            {
                // sceneLoaded is after Awake but before Start (where wave 1 begins).
                UnityEngine.Random.InitState(Seed);
            }

            _ui = FindAnyObjectByType<ElectrobastionCanvasUIController>();
            _shooter = FindAnyObjectByType<ElectrobastionBastionShooter>();
            Require(_ui != null && _ui.gameObject.scene == scene, "Scene has no UI controller.");
            Require(_shooter != null && _shooter.gameObject.scene == scene, "Scene has no bastion shooter.");
            _sceneReady = true;
        }
        catch (Exception error)
        {
            Finish(error);
        }
    }

    private IEnumerator Run()
    {
        WaitForEndOfFrame endOfFrame = new();
        while (_phase != Phase.Finished)
        {
            yield return endOfFrame;
            try
            {
                Tick(Time.realtimeSinceStartupAsDouble);
            }
            catch (Exception error)
            {
                Finish(error);
            }
        }
    }

    private void Tick(double now)
    {
        if (_phase == Phase.Finished)
        {
            return;
        }

        if (!_sceneReady)
        {
            double requested = _phase == Phase.FirstWave ? _reloadRequested : _bootTime;
            Require(now - requested < 30, "Timed out waiting for the benchmark scene.");
            return;
        }

        if (_phase <= Phase.Menu)
        {
            Require(_ui.IsBenchmarkMenu, "The route left the main menu early.");
        }
        else
        {
            Require(_ui.IsBenchmarkWaveOne && Time.timeScale == 1f, "The route left active wave 1 early.");
        }

        switch (_phase)
        {
            case Phase.FirstMenu:
                _firstMenu = now;
                _phase = Phase.MenuWarmup;
                break;
            case Phase.MenuWarmup:
                if (now - _firstMenu < 3) break;
                BeginWindow(now, Phase.Menu);
                break;
            case Phase.Menu:
                _window.Sample();
                if (now - _windowStart < 8) break;
                _menu = _window.End(now - _windowStart);
                _sceneReady = false;
                _phase = Phase.FirstWave;
                _reloadRequested = Time.realtimeSinceStartupAsDouble;
                _ui.StartNewGame();
                break;
            case Phase.FirstWave:
                _firstWave = now;
                Require(_ui.BenchmarkEnergy == 0, "Expected unmodified starting energy (0).");
                _shotCost = Mathf.Max(1, _shooter.energyCostPerShot);
                _ui.AddEnergy(checked(_shotCost * (WarmupShots + MeasuredShots)), false);
                _phase = Phase.WaveWarmup;
                break;
            case Phase.WaveWarmup:
                if (_shots < WarmupShots)
                {
                    TryScheduledShot(now - _firstWave, 0.5 * (_shots + 1));
                }
                if (now - _firstWave < GameWarmupSeconds) break;
                Require(_shots == WarmupShots, "Incomplete warmup.");
                _waveStartHp = _ui.BenchmarkDurability;
                BeginWindow(now, Phase.Wave);
                TryScheduledShot(now - _firstWave, GameWarmupSeconds);
                break;
            case Phase.Wave:
                _window.Sample();
                if (now - _firstWave >= GameEndSeconds)
                {
                    Require(_shots == WarmupShots + MeasuredShots && _ui.BenchmarkEnergy == 0,
                        "Expected exactly 20 measured shots and no other energy changes.");
                    _game = _window.End(now - _windowStart);
                    _game["warmup_shots"] = WarmupShots;
                    _game["shots"] = _shots - WarmupShots;
                    _game["energy_cost_per_shot"] = _shotCost;
                    _game["energy_start"] = _shotCost * MeasuredShots;
                    _game["energy_end"] = _ui.BenchmarkEnergy;
                    _game["durability_start"] = _waveStartHp;
                    _game["durability_end"] = _ui.BenchmarkDurability;
                    Finish(null);
                }
                else if (_shots < WarmupShots + MeasuredShots)
                {
                    TryScheduledShot(now - _firstWave, GameWarmupSeconds + 0.45 * (_shots - WarmupShots));
                }
                break;
        }
    }

    private void BeginWindow(double now, Phase phase)
    {
        _window.Begin();
        _windowStart = now;
        _phase = phase;
    }

    private void TryScheduledShot(double elapsed, double due)
    {
        if (elapsed < due)
        {
            return;
        }

        Require(elapsed - due <= 0.18, "A frame hitch made the shot schedule incomparable.");
        int expectedEnergy = _shotCost * (WarmupShots + MeasuredShots - _shots);
        Require(_ui.BenchmarkEnergy == expectedEnergy, "Unexpected change to benchmark energy.");
        // Fixed horizontal aim, independent of camera position and input.
        Vector3 aim = _shooter.transform.position + Vector3.forward * 24f;
        Require(_shooter.TryFireBenchmarkShot(aim), "A scheduled shot was blocked.");
        _shots++;
    }

    private void Finish(Exception error)
    {
        _phase = Phase.Finished;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        try
        {
            _window.Dispose();
            if (error != null)
            {
                Debug.LogError($"[MOIP bench] {error}");
            }

            WriteResult(_output, new JObject
            {
                ["schema"] = 1, ["route"] = Route, ["seed"] = Seed,
                ["error"] = error == null ? JValue.CreateNull() : new JValue(error.ToString()),
                ["unity"] = Application.unityVersion, ["development"] = Debug.isDebugBuild,
                ["graphics_api"] = SystemInfo.graphicsDeviceType.ToString(), ["gpu"] = SystemInfo.graphicsDeviceName,
                ["cpu"] = SystemInfo.processorType, ["os"] = SystemInfo.operatingSystem,
                ["quality_index"] = QualitySettings.GetQualityLevel(), ["vsync_count"] = QualitySettings.vSyncCount,
                ["target_fps"] = Application.targetFrameRate, ["width"] = Screen.width, ["height"] = Screen.height,
                ["boot_to_menu_eof_ms"] = Number(_firstMenu == 0 ? null : (_firstMenu - _bootTime) * 1000),
                ["reload_to_wave_eof_ms"] = Number(_firstWave == 0 ? null : (_firstWave - _reloadRequested) * 1000),
                ["menu"] = (JToken)_menu ?? JValue.CreateNull(),
                ["game"] = (JToken)_game ?? JValue.CreateNull()
            });
            Application.Quit(error == null ? 0 : 1);
        }
        catch (Exception writeError)
        {
            QuitWithError(_output, error ?? writeError);
        }
    }

    private static void QuitWithError(string output, Exception error)
    {
        Debug.LogError($"[MOIP bench] {error}");
        try
        {
            if (output != null)
            {
                WriteResult(output, new JObject
                {
                    ["schema"] = 1, ["route"] = Route, ["error"] = error.ToString(),
                    ["menu"] = JValue.CreateNull(), ["game"] = JValue.CreateNull()
                });
            }
        }
        catch (Exception writeError)
        {
            Debug.LogError($"[MOIP bench] Cannot write JSON: {writeError}");
        }
        finally
        {
            Application.Quit(1);
        }
    }

    private static void WriteResult(string path, JObject result)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, result.ToString(Formatting.Indented) + "\n", new UTF8Encoding(false));
    }

    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    private static JValue Number(double? value) => value.HasValue ? new JValue(value.Value) : JValue.CreateNull();

    private sealed class Window : IDisposable
    {
        private readonly double[] _wallMs = new double[32768];
        private readonly FrameTiming[] _timing = new FrameTiming[1];
        private readonly int[] _collectionsBefore = new int[3];
        private ProfilerRecorder _drawCalls;
        private ProfilerRecorder _setPass;
        private bool _frameTimingEnabled;
        private string _allocationProblem;
        private bool _invalidAllocationDelta;
        private long _lastAllocated;
        private long _allocated;
        private int _frames;
        private double _wallSum;
        private ulong _lastTimingTimestamp;
        private Average _drawMean, _setPassMean, _cpuMean, _gpuMean;

        private struct Average
        {
            private double _sum;
            public int Count { get; private set; }
            public double? Mean => Count == 0 ? null : _sum / Count;

            public void Add(double value)
            {
                _sum += value;
                Count++;
            }
        }

        public void Initialize()
        {
            _drawCalls = StartCounter("Draw Calls Count");
            _setPass = StartCounter("SetPass Calls Count");
            _frameTimingEnabled = FrameTimingManager.IsFeatureEnabled();
            try
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                byte[] probe = new byte[4096];
                long after = GC.GetAllocatedBytesForCurrentThread();
                GC.KeepAlive(probe);
                if (after - before < 4096)
                {
                    _allocationProblem = "allocation probe did not detect a 4096-byte managed allocation";
                }
            }
            catch (Exception error)
            {
                _allocationProblem = error.GetType().Name;
            }
        }

        private static ProfilerRecorder StartCounter(string name)
        {
            try
            {
                return ProfilerRecorder.StartNew(ProfilerCategory.Render, name, 1);
            }
            catch (Exception)
            {
                return default;
            }
        }

        public void Begin()
        {
            _frames = 0;
            _wallSum = 0;
            _allocated = 0;
            _invalidAllocationDelta = false;
            _lastTimingTimestamp = 0;
            _drawMean = _setPassMean = _cpuMean = _gpuMean = default;
            for (int generation = 0; generation < _collectionsBefore.Length; generation++)
            {
                if (generation <= GC.MaxGeneration)
                    _collectionsBefore[generation] = GC.CollectionCount(generation);
            }
            if (_allocationProblem == null)
                _lastAllocated = GC.GetAllocatedBytesForCurrentThread();
        }

        public void Sample()
        {
            Require(_frames < _wallMs.Length, "Frame sample buffer exhausted.");
            double frameMs = Time.unscaledDeltaTime * 1000.0;
            _wallMs[_frames++] = frameMs;
            _wallSum += frameMs;

            if (_allocationProblem == null)
            {
                long now = GC.GetAllocatedBytesForCurrentThread();
                long delta = now - _lastAllocated;
                if (delta < 0) _invalidAllocationDelta = true;
                else _allocated += delta;
                _lastAllocated = now;
            }

            // LastValue may refer to the previous completed frame.
            if (_frames > 1)
            {
                SampleCounter(ref _drawCalls, ref _drawMean);
                SampleCounter(ref _setPass, ref _setPassMean);
            }
            if (!_frameTimingEnabled) return;
            FrameTimingManager.CaptureFrameTimings();
            // Timing results can lag by several frames.
            if (_frames <= 8 || FrameTimingManager.GetLatestTimings(1, _timing) == 0) return;
            FrameTiming result = _timing[0];
            if (result.frameStartTimestamp <= _lastTimingTimestamp) return;
            _lastTimingTimestamp = result.frameStartTimestamp;
            if (PositiveFinite(result.cpuMainThreadFrameTime)) _cpuMean.Add(result.cpuMainThreadFrameTime);
            if (PositiveFinite(result.gpuFrameTime)) _gpuMean.Add(result.gpuFrameTime);
        }

        private static bool PositiveFinite(double value) => value > 0 && !double.IsInfinity(value);

        private static void SampleCounter(ref ProfilerRecorder recorder, ref Average mean)
        {
            if (recorder.Valid && recorder.Count > 0 && recorder.UnitType == ProfilerMarkerDataUnit.Count)
                mean.Add(recorder.LastValue);
        }

        public JObject End(double elapsed)
        {
            Require(_frames > 0 && elapsed > 0, "No frame samples.");
            int? gen0 = CollectionDelta(0), gen1 = CollectionDelta(1), gen2 = CollectionDelta(2);
            long managed = GC.GetTotalMemory(false);
            long unity = Profiler.GetTotalAllocatedMemoryLong();
            long? workingSet = null, privateMemory = null;
            string processIssue = null;
            try
            {
                using Process process = Process.GetCurrentProcess();
                process.Refresh();
                workingSet = process.WorkingSet64;
                privateMemory = process.PrivateMemorySize64;
            }
            catch (Exception error)
            {
                processIssue = error.GetType().Name;
            }

            Array.Sort(_wallMs, 0, _frames);
            double median = (_wallMs[(_frames - 1) / 2] + _wallMs[_frames / 2]) * 0.5;
            double p95 = _wallMs[(int)Math.Ceiling(0.95 * _frames) - 1];
            string allocationIssue = _allocationProblem ??
                (_invalidAllocationDelta ? "counter moved backwards" : _allocated == 0 ? "zero delta for whole window" : null);

            return new JObject
            {
                ["seconds"] = elapsed, ["frames"] = _frames, ["fps"] = _frames / elapsed,
                ["wall_frame_ms"] = new JObject { ["mean"] = _wallSum / _frames, ["median"] = median, ["p95"] = p95 },
                ["managed_main_thread_b_per_frame"] = Number(allocationIssue == null ? (double)_allocated / _frames : null),
                ["gc_collections_delta"] = new JObject { ["gen0"] = gen0, ["gen1"] = gen1, ["gen2"] = gen2 },
                ["managed_bytes_end"] = managed, ["unity_allocated_bytes_end"] = unity > 0 ? new JValue(unity) : JValue.CreateNull(),
                ["working_set_bytes_end"] = OsBytes(workingSet), ["private_bytes_end"] = OsBytes(privateMemory),
                ["draw_calls_mean"] = Number(_drawMean.Mean), ["draw_calls_samples"] = _drawMean.Count,
                ["setpass_calls_mean"] = Number(_setPassMean.Mean), ["setpass_calls_samples"] = _setPassMean.Count,
                ["cpu_main_ms_mean"] = Number(_cpuMean.Mean), ["cpu_main_ms_samples"] = _cpuMean.Count,
                ["gpu_ms_mean"] = Number(_gpuMean.Mean), ["gpu_ms_samples"] = _gpuMean.Count,
                ["unavailable"] = new JObject
                {
                    ["managed_main_thread_b_per_frame"] = allocationIssue,
                    ["draw_calls"] = _drawMean.Count == 0 ? "recorder invalid, wrong unit or no samples" : null,
                    ["setpass_calls"] = _setPassMean.Count == 0 ? "recorder invalid, wrong unit or no samples" : null,
                    ["cpu_main_ms"] = TimingReason(_cpuMean),
                    ["gpu_ms"] = TimingReason(_gpuMean),
                    ["process_memory"] = workingSet > 0 && privateMemory > 0 ? null : processIssue ?? "OS counters unavailable"
                }
            };
        }

        private int? CollectionDelta(int generation) =>
            generation <= GC.MaxGeneration ? GC.CollectionCount(generation) - _collectionsBefore[generation] : null;

        private static JValue OsBytes(long? value) => value > 0 ? new JValue(value.Value) : JValue.CreateNull();

        private string TimingReason(Average stat) => stat.Count > 0 ? null :
            _frameTimingEnabled ? "no positive frame timings" : "Frame Timing Stats unavailable";

        public void Dispose()
        {
            if (_drawCalls.Valid) _drawCalls.Dispose();
            if (_setPass.Valid) _setPass.Dispose();
        }
    }
}
