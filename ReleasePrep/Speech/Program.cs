using PonyuDev.SherpaOnnx.Tts.Data;
using PonyuDev.SherpaOnnx.Tts.Engine;
using System.Globalization;
using System.Text;

// Run from the Unity project root. Only PCM data, never the model, goes into Resources.
var engine = new TtsEngine();
try {
    engine.Load(new TtsProfile {
        profileName="Kovcheg",modelType=TtsModelType.Kokoro,numThreads=3,
        kokoroModel="model.onnx",kokoroTokens="tokens.txt",kokoroVoices="voices.bin",
        kokoroDataDir="espeak-ng-data"
    },Path.GetFullPath("Library/kokoro-en-v0_19"));
    if(!engine.IsLoaded)throw new InvalidOperationException("Kokoro load failed");
    var dest=Directory.CreateDirectory("Library/CampaignVoices");
    foreach(var line in File.ReadLines("ReleasePrep/Speech/lines.txt")){
        if(string.IsNullOrWhiteSpace(line))continue;
        var fields=line.Split('|');
        var file=Path.Combine(dest.FullName,fields[0]+".wav");
        using var audio=engine.Generate(fields[3],float.Parse(fields[2],CultureInfo.InvariantCulture),int.Parse(fields[1]));
        if(audio==null || !audio.IsValid)throw new InvalidDataException(line);
        var pcm=audio.Samples;
        float peak=pcm.Max(v=>Math.Abs(v));
        if(!float.IsFinite(peak)||peak<.01f)throw new InvalidDataException(line);
        int rate=audio.SampleRate;
        using var writer=new BinaryWriter(File.Create(file));
        void Tag(string tag)=>writer.Write(Encoding.ASCII.GetBytes(tag));
        Tag("RIFF"); writer.Write(36+pcm.Length*2);Tag("WAVE");Tag("fmt ");
        writer.Write(16);writer.Write((short)1);writer.Write((short)1);writer.Write(rate);
        writer.Write(rate*2);writer.Write((short)2);writer.Write((short)16);
        Tag("data");writer.Write(pcm.Length*2);
        for(int i=0;i<pcm.Length;i++){
            float fade=Math.Min(1,Math.Min(i,pcm.Length-1-i)*120f/rate);
            writer.Write((short)(pcm[i]*fade*28500/peak));
        }
        Console.WriteLine($"{fields[0]} {audio.DurationSeconds:F2}s");
    }
} finally {engine.Unload();}

// The standalone baker has one lifetime, local paths and no Unity editor event loop.
namespace PonyuDev.SherpaOnnx.Common {
    static class SherpaOnnxLog {
        public static void RuntimeLog(string s)=>Console.WriteLine(s);
        public static void RuntimeWarning(string s)=>Console.Error.WriteLine(s);
        public static void RuntimeError(string s)=>Console.Error.WriteLine(s);
    }
    static class EngineRegistry {
        public static void Register(object engine){}
        public static void Unregister(object engine){}
    }
}
namespace PonyuDev.SherpaOnnx.Tts.Config {
    static class TtsModelPathResolver {
        public static string Resolve(string dir,string name)=>string.IsNullOrEmpty(name)?"":Path.Combine(dir,name);
    }
}

