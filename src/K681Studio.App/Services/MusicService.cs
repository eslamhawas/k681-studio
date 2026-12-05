using K681Studio.Core.Device;
using NAudio.Dsp;
using NAudio.Wave;

#pragma warning disable CS0618

namespace K681Studio.App.Services;

/// <summary>
/// Captures system audio with WASAPI loopback, runs a small FFT and renders
/// per-key color frames for the keyboard. Wired only: the 2.4G firmware does
/// not accept per-key frame writes.
/// </summary>
public sealed class MusicService : IDisposable
{
    public event EventHandler<RgbColor[]>? FrameReady;

    public bool IsRunning { get; private set; }
    public int Style { get; set; } = 1;
    public double Gain { get; set; } = 1.0;
    public int Smoothness { get; set; } = 2;
    public double BaseHue { get; set; } = double.NaN;

    private readonly K681Profile _profile;
    private readonly DeviceService _device;
    private readonly object _audioLock = new();
    private readonly float[] _ring = new float[16384];
    private int _ringCount;
    private WasapiLoopbackCapture? _capture;
    private Timer? _timer;
    private float _bass, _mid, _treble;
    private int _sending;
    private readonly Random _random = new();

    public MusicService(K681Profile profile, DeviceService device)
    {
        _profile = profile;
        _device = device;
    }

    public void Start()
    {
        if (IsRunning) return;
        if (_device.Device is null || _device.Device.Link.Kind != "wired")
            throw new InvalidOperationException("Music-reactive lighting requires the USB cable.");
        if (_device.Page is null)
            throw new InvalidOperationException("Device state is not ready.");

        _capture = new WasapiLoopbackCapture();
        _capture.DataAvailable += OnAudio;
        _capture.StartRecording();
        _timer = new Timer(Tick, null, 50, 45);
        IsRunning = true;
    }

    public void Stop()
    {
        if (!IsRunning) return;
        IsRunning = false;
        _timer?.Dispose();
        _timer = null;
        if (_capture is not null)
        {
            try { _capture.StopRecording(); } catch { }
            _capture.DataAvailable -= OnAudio;
            _capture.Dispose();
            _capture = null;
        }
    }

    private void OnAudio(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded <= 0) return;
        var format = _capture?.WaveFormat;
        if (format is null) return;
        int channels = Math.Max(1, format.Channels);
        int bytesPerSample = Math.Max(1, format.BitsPerSample / 8);

        lock (_audioLock)
        {
            for (int offset = 0; offset + bytesPerSample * channels <= e.BytesRecorded; offset += bytesPerSample * channels)
            {
                float value;
                if (format.Encoding == WaveFormatEncoding.IeeeFloat && bytesPerSample == 4)
                    value = BitConverter.ToSingle(e.Buffer, offset);
                else if (format.BitsPerSample == 16)
                    value = BitConverter.ToInt16(e.Buffer, offset) / 32768f;
                else
                    value = 0;

                _ring[_ringCount % _ring.Length] = value;
                _ringCount++;
            }
        }
    }

    private void Tick(object? state)
    {
        float[] samples = new float[1024];
        lock (_audioLock)
        {
            int count = Math.Min(_ringCount, samples.Length);
            int start = Math.Max(0, _ringCount - count);
            for (int i = 0; i < count; i++)
                samples[i] = _ring[(start + i) % _ring.Length];
        }

        var (bass, mid, treble) = Analyze(samples);
        double smoothing = Math.Clamp(Smoothness, 0, 4) * 0.12 + 0.35;
        _bass = (float)(_bass * smoothing + bass * (1 - smoothing));
        _mid = (float)(_mid * smoothing + mid * (1 - smoothing));
        _treble = (float)(_treble * smoothing + treble * (1 - smoothing));

        var frame = Render();
        FrameReady?.Invoke(this, frame);

        if (Interlocked.Exchange(ref _sending, 1) == 0)
        {
            _ = Task.Run(async () =>
            {
                try { await _device.WriteRgbFastAsync(frame); }
                catch { }
                finally { Interlocked.Exchange(ref _sending, 0); }
            });
        }
    }

    private (float Bass, float Mid, float Treble) Analyze(float[] samples)
    {
        const int fftLength = 1024;
        const int fftOrder = 10;
        var complex = new Complex[fftLength];
        for (int i = 0; i < fftLength && i < samples.Length; i++)
        {
            double window = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (fftLength - 1));
            complex[i].X = (float)(samples[i] * window);
            complex[i].Y = 0;
        }

        FastFourierTransform.FFT(true, fftOrder, complex);
        int sampleRate = _capture?.WaveFormat.SampleRate ?? 48000;
        float bass = 0, mid = 0, treble = 0;
        int bassCount = 0, midCount = 0, trebleCount = 0;

        for (int i = 1; i < fftLength / 2; i++)
        {
            double freq = i * (double)sampleRate / fftLength;
            float magnitude = (float)Math.Sqrt(complex[i].X * complex[i].X + complex[i].Y * complex[i].Y);
            if (freq < 250) { bass += magnitude; bassCount++; }
            else if (freq < 2000) { mid += magnitude; midCount++; }
            else if (freq < 8000) { treble += magnitude; trebleCount++; }
        }

        float Scale(float sum, int count)
        {
            if (count == 0) return 0;
            float avg = sum / count;
            return Math.Clamp((float)Math.Log10(1 + avg * 40), 0, 1.2f);
        }

        return (Scale(bass, bassCount), Scale(mid, midCount), Scale(treble, trebleCount));
    }

    private RgbColor[] Render()
    {
        var colors = new RgbColor[_profile.RgbSlots];
        double time = DateTime.Now.TimeOfDay.TotalSeconds;
        double gain = Math.Clamp(Gain, 0, 2);
        double width = Math.Max(1, _profile.LayoutWidth);
        double height = Math.Max(1, _profile.LayoutHeight);
        double baseHue = !double.IsNaN(BaseHue) ? BaseHue : Style switch
        {
            1 => 210,
            2 => 0,
            3 => 40,
            4 => 280,
            5 => 180,
            6 => 330,
            7 => 20,
            8 => 300,
            9 => 200,
            _ => 150,
        };

        foreach (var key in _profile.VisibleKeys)
        {
            double x = (key.X + key.W / 2.0) / width;
            double y = (key.Y + key.H / 2.0) / height;
            double band = y < 0.34 ? _treble : y < 0.67 ? _mid : _bass;
            if (Style == 2 || Style == 7)
                band = Math.Max(band, _bass * 1.15);
            if (Style == 4)
                band = x < 0.5 ? _treble : _mid;

            double sparkle = (Style is 7 or 10) && _random.NextDouble() < 0.06 ? 0.35 : 0;
            double intensity = Math.Clamp((band + sparkle) * gain * (Style == 1 ? 0.75 : 1.0), 0, 1);
            if (intensity < 0.03) continue;

            double hue = Style switch
            {
                1 => baseHue + x * 90 + time * 8,
                2 => (time * 160) % 360,
                3 => 30 + x * 60 + time * 4,
                4 => 260 + y * 80,
                5 => 180 + Math.Sin(time + x * 4) * 40,
                6 => 340 + x * 20,
                7 => 20 + x * 50,
                8 => 300 + x * 40,
                9 => 190 + y * 40,
                _ => 150 + x * 120,
            };
            var (r, g, b) = HsvToRgb(hue % 360, 0.92, intensity);
            colors[key.Index] = new RgbColor(r, g, b);
        }

        return colors;
    }

    private static (byte R, byte G, byte B) HsvToRgb(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        double c = v * s;
        double x = c * (1 - Math.Abs((h / 60) % 2 - 1));
        double m = v - c;
        (double r, double g, double b) = h switch
        {
            < 60 => (c, x, 0.0),
            < 120 => (x, c, 0.0),
            < 180 => (0.0, c, x),
            < 240 => (0.0, x, c),
            < 300 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };
        return ((byte)((r + m) * 255), (byte)((g + m) * 255), (byte)((b + m) * 255));
    }

    public void Dispose() => Stop();
}
