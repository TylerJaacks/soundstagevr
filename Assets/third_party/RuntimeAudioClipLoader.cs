// This is a placeholder script so that SoundStage runs without Runtime AudioClip Loader from the Unity Asset Store
// You can purchase the asset here: http://u3d.as/hEP
//
// PCM / float WAV files are decoded directly. Other formats (ogg, mp3) go through UnityWebRequest.

using System;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

public static class RuntimeAudioClipLoader {
  public static class Manager {

    public static AudioClip Load(string filePath, bool doStream = false, bool loadInBackground = true, bool useCache = true) {
      AudioClip c = null;
      try {
        if (string.Equals(Path.GetExtension(filePath), ".wav", StringComparison.OrdinalIgnoreCase)) c = LoadWav(filePath);
      } catch (Exception e) {
        Debug.Log("WAV decode failed for " + filePath + ": " + e.Message);
      }
      if (c == null) c = LoadWithWebRequest(filePath);
      if (c == null) c = AudioClip.Create("empty", 1, 1, 44100, false);
      return c;
    }

    public static AudioDataLoadState GetAudioClipLoadState(AudioClip c) {
      return c.loadState;
    }

    static AudioClip LoadWithWebRequest(string filePath) {
      AudioType type = AudioType.UNKNOWN;
      switch (Path.GetExtension(filePath).ToLowerInvariant()) {
        case ".wav": type = AudioType.WAV; break;
        case ".ogg": type = AudioType.OGGVORBIS; break;
        case ".mp3": type = AudioType.MPEG; break;
      }

      using (UnityWebRequest req = UnityWebRequestMultimedia.GetAudioClip(new Uri(filePath).AbsoluteUri, type)) {
        req.SendWebRequest();
        // Local file: completes quickly. Callers expect a clip object back immediately.
        float start = Time.realtimeSinceStartup;
        while (!req.isDone && Time.realtimeSinceStartup - start < 10f) System.Threading.Thread.Sleep(1);
        if (!req.isDone || req.result != UnityWebRequest.Result.Success) {
          Debug.Log("Could not load audio file " + filePath + ": " + req.error);
          return null;
        }
        AudioClip c = DownloadHandlerAudioClip.GetContent(req);
        if (c != null) c.name = Path.GetFileNameWithoutExtension(filePath);
        return c;
      }
    }

    static AudioClip LoadWav(string filePath) {
      byte[] d = File.ReadAllBytes(filePath);
      if (d.Length < 12 || d[0] != 'R' || d[1] != 'I' || d[2] != 'F' || d[3] != 'F' || d[8] != 'W' || d[9] != 'A' || d[10] != 'V' || d[11] != 'E') return null;

      int format = 0, channels = 0, sampleRate = 0, bits = 0, blockAlign = 0;
      int dataStart = -1, dataLength = 0;

      int pos = 12;
      while (pos + 8 <= d.Length) {
        uint size = BitConverter.ToUInt32(d, pos + 4);
        int body = pos + 8;
        if (d[pos] == 'f' && d[pos + 1] == 'm' && d[pos + 2] == 't' && d[pos + 3] == ' ') {
          format = BitConverter.ToUInt16(d, body);
          channels = BitConverter.ToUInt16(d, body + 2);
          sampleRate = BitConverter.ToInt32(d, body + 4);
          blockAlign = BitConverter.ToUInt16(d, body + 12);
          bits = BitConverter.ToUInt16(d, body + 14);
          // WAVE_FORMAT_EXTENSIBLE: the real format is the first two bytes of the sub-format GUID
          if (format == 0xFFFE && size >= 26) format = BitConverter.ToUInt16(d, body + 24);
        } else if (d[pos] == 'd' && d[pos + 1] == 'a' && d[pos + 2] == 't' && d[pos + 3] == 'a') {
          dataStart = body;
          dataLength = (int)Math.Min(size, (uint)(d.Length - body));
          break;
        }
        long next = (long)body + size + (size & 1);
        if (next > d.Length) break;
        pos = (int)next;
      }

      if (dataStart < 0 || channels < 1 || sampleRate < 1) return null;
      bool isPcm = format == 1 && (bits == 8 || bits == 16 || bits == 24 || bits == 32);
      bool isFloat = format == 3 && (bits == 32 || bits == 64);
      if (!isPcm && !isFloat) return null;

      int bytesPerSample = bits / 8;
      if (blockAlign < bytesPerSample * channels) blockAlign = bytesPerSample * channels;
      int frames = dataLength / blockAlign;
      if (frames < 1) return null;

      float[] samples = new float[frames * channels];
      int o = 0;
      for (int f = 0; f < frames; f++) {
        int p = dataStart + f * blockAlign;
        for (int ch = 0; ch < channels; ch++, p += bytesPerSample) {
          float v;
          if (isFloat) v = bits == 32 ? BitConverter.ToSingle(d, p) : (float)BitConverter.ToDouble(d, p);
          else if (bits == 16) v = (short)(d[p] | (d[p + 1] << 8)) / 32768f;
          else if (bits == 24) v = (((sbyte)d[p + 2] << 16) | (d[p + 1] << 8) | d[p]) / 8388608f;
          else if (bits == 32) v = BitConverter.ToInt32(d, p) / 2147483648f;
          else v = (d[p] - 128) / 128f;
          samples[o++] = v;
        }
      }

      AudioClip c = AudioClip.Create(Path.GetFileNameWithoutExtension(filePath), frames, channels, sampleRate, false);
      c.SetData(samples, 0);
      return c;
    }
  }
}
