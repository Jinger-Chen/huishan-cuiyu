using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
internal sealed class GardenGameplayRecorder : MonoBehaviour
{
    private const int FramesPerSecond = 30;
    private const int AudioLimit = 48 * 1024 * 1024;

    private string folder;
    private Coroutine capture;
    private readonly Task[] frameWrites = new Task[3];
    private readonly RenderTexture[] frameBuffers = new RenderTexture[3];
    private readonly bool[] readingFrame = new bool[3];
    private Exception captureError;
    private readonly List<double> timeline = new();
    private int frameCount, previousTarget, previousVSync;
    private int width, height;
    private double beganAt;

    private readonly object audioLock = new();
    private MemoryStream pcm;
    private byte[] pcmBlock;
    private int audioChannels, audioRate, audioPeak;
    private bool audioIncomplete;
    private volatile bool listening;

    internal void Begin(string directory)
    {
        if (capture != null) throw new InvalidOperationException("A garden recording is already active.");
        folder = Path.GetFullPath(directory);
        Directory.CreateDirectory(folder);
        if (Directory.GetFiles(folder, "frame*.jpg").Length != 0)
            throw new IOException($"Recording needs an empty frame directory: {folder}");

        previousTarget = Application.targetFrameRate;
        previousVSync = QualitySettings.vSyncCount;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = FramesPerSecond;

        frameCount = audioChannels = audioPeak = 0;
        audioIncomplete = false;
        audioRate = AudioSettings.outputSampleRate;
        pcm = new MemoryStream();
        timeline.Clear();
        captureError = null;
        width = Screen.width;
        height = Screen.height;
        Debug.Log($"GARDEN RECORDING RESOLUTION: {width}×{height}");
        for (int i = 0; i < frameBuffers.Length; i++)
        {
            frameBuffers[i] = new RenderTexture(width, height, 0, RenderTextureFormat.ARGB32);
            frameBuffers[i].Create();
        }
        beganAt = Time.realtimeSinceStartupAsDouble;
        listening = true;
        capture = StartCoroutine(RecordFrames());
    }

    private IEnumerator RecordFrames()
    {
        var rendered = new WaitForEndOfFrame();
        while (true)
        {
            yield return rendered;
            int writer = AvailableFrameWriter();
            if (writer < 0) continue;
            double stamp = Time.realtimeSinceStartupAsDouble - beganAt;
            string path = Path.Combine(folder, $"frame{++frameCount:D6}.jpg");
            timeline.Add(frameCount == 1 ? 0 : stamp);
            ScreenCapture.CaptureScreenshotIntoRenderTexture(frameBuffers[writer]);
            readingFrame[writer] = true;
            AsyncGPUReadback.Request(frameBuffers[writer], 0, TextureFormat.RGBA32,
                request => WriteFrame(request, writer, path));
        }
    }

    private void WriteFrame(AsyncGPUReadbackRequest request, int slot, string path)
    {
        readingFrame[slot] = false;
        if (request.hasError)
        {
            captureError = new IOException($"Unity could not read a rendered frame for {path}");
            return;
        }
        var pixels = request.GetData<byte>().ToArray();
        frameWrites[slot] = Task.Run(() => File.WriteAllBytes(path, ImageConversion.EncodeArrayToJPG(
            pixels, GraphicsFormat.R8G8B8A8_UNorm, (uint)width, (uint)height, quality: 98)));
    }

    private int AvailableFrameWriter()
    {
        for (int i = 0; i < frameWrites.Length; i++)
        {
            if (readingFrame[i]) continue;
            Task finished = frameWrites[i];
            if (finished != null && !finished.IsCompleted) continue;
            finished?.GetAwaiter().GetResult();
            return i;
        }
        return -1;
    }

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (!listening) return;
        lock (audioLock)
        {
            if (!listening || audioIncomplete) return;
            if (audioChannels == 0) audioChannels = channels;
            int byteCount = data.Length * 2;
            if (audioChannels != channels || pcm.Length + byteCount > AudioLimit)
            {
                audioIncomplete = true;
                return;
            }
            if (pcmBlock == null || pcmBlock.Length < byteCount) pcmBlock = new byte[byteCount];
            for (int i = 0; i < data.Length; i++)
            {
                int sample = (int)Math.Round(Math.Max(-1, Math.Min(1, data[i])) * short.MaxValue);
                audioPeak = Math.Max(audioPeak, Math.Abs(sample));
                pcmBlock[i * 2] = (byte)sample;
                pcmBlock[i * 2 + 1] = (byte)(sample >> 8);
            }
            pcm.Write(pcmBlock, 0, byteCount);
        }
    }

    internal void End()
    {
        if (capture == null) return;
        listening = false;
        double seconds = Time.realtimeSinceStartupAsDouble - beganAt;
        StopCoroutine(capture);
        capture = null;
        try
        {
            AsyncGPUReadback.WaitAllRequests();
            if (captureError != null) throw captureError;
            foreach (Task writer in frameWrites) writer?.GetAwaiter().GetResult();
            bool capturedAudio = WriteAudio();
            var stamps = new string[timeline.Count];
            for (int i = 0; i < stamps.Length; i++) stamps[i] = Seconds(timeline[i]);
            File.WriteAllLines(Path.Combine(folder, "timeline.txt"), stamps);
            File.WriteAllText(Path.Combine(folder, "finished.txt"), $"{frameCount}\n{FramesPerSecond}\n{Seconds(seconds)}\n");
            Debug.Log($"GARDEN VIDEO: {frameCount} frames, {width}×{height}, {Seconds(seconds)}s realtime, " +
                (capturedAudio ? $"PCM peak {audioPeak}" : "no audio callback signal"));
        }
        finally
        {
            lock (audioLock)
            {
                pcm.Dispose();
                pcm = null;
            }
            Array.Clear(frameWrites, 0, frameWrites.Length);
            for (int i = 0; i < frameBuffers.Length; i++)
            {
                frameBuffers[i].Release();
                Destroy(frameBuffers[i]);
                frameBuffers[i] = null;
                readingFrame[i] = false;
            }
            Application.targetFrameRate = previousTarget;
            QualitySettings.vSyncCount = previousVSync;
        }
    }

    private static string Seconds(double value) => value.ToString("0.000000", CultureInfo.InvariantCulture);

    private bool WriteAudio()
    {
        lock (audioLock)
        {
            if (audioIncomplete || audioPeak < 8 || audioRate <= 0 || audioChannels <= 0) return false;
            using var wav = new BinaryWriter(File.Create(Path.Combine(folder, "audio.wav")));
            int length = (int)pcm.Length;
            int stride = audioChannels * 2;
            wav.Write(Encoding.ASCII.GetBytes("RIFF"));
            wav.Write(36 + length);
            wav.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            wav.Write(16);
            wav.Write((short)1);
            wav.Write((short)audioChannels);
            wav.Write(audioRate);
            wav.Write(audioRate * stride);
            wav.Write((short)stride);
            wav.Write((short)16);
            wav.Write(Encoding.ASCII.GetBytes("data"));
            wav.Write(length);
            pcm.WriteTo(wav.BaseStream);
            return true;
        }
    }

    private void OnDisable() => End();
}
