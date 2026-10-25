using System.IO;
using System.Text;
using UnityEngine;

namespace SkipRun
{
    // 波形を 16 bit・モノラルの WAV にする(効果音を耳で確かめるため)
    public static class WavWriter
    {
        public static byte[] Encode(float[] samples, int sampleRate)
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                int dataSize = samples.Length * 2;
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + dataSize);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);
                w.Write((short)1);              // PCM
                w.Write((short)1);              // モノラル
                w.Write(sampleRate);
                w.Write(sampleRate * 2);        // 1秒あたりのバイト数
                w.Write((short)2);              // 1サンプルのバイト数
                w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(dataSize);
                foreach (float v in samples) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * short.MaxValue));
                return stream.ToArray();
            }
        }
    }
}
