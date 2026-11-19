using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

// Unity 外で EditMode テストを確かめるための最小ランナー([Test] / [TestCase] / [ValueSource] のみ対応)
public static class Runner
{
    public static int Main(string[] argv)
    {
        // 効果音を WAV に書き出す(tools/audio/export_sfx.sh から使う)
        if (argv.Length == 2 && argv[0] == "--export-sfx")
        {
            System.IO.Directory.CreateDirectory(argv[1]);
            foreach (SkipRun.Sfx sfx in Enum.GetValues(typeof(SkipRun.Sfx)))
            {
                var bytes = SkipRun.WavWriter.Encode(SkipRun.SfxSynth.Generate(sfx), SkipRun.SfxSynth.SampleRate);
                System.IO.File.WriteAllBytes(System.IO.Path.Combine(argv[1], $"{sfx}.wav"), bytes);
            }
            Console.WriteLine($"exported to {argv[1]}");
            return 0;
        }

        int pass = 0, fail = 0;
        var asm = typeof(Runner).Assembly;
        Type[] types;
        try { types = asm.GetTypes(); }
        catch (ReflectionTypeLoadException e) { types = e.Types.Where(t => t != null).ToArray(); } // UI など読めない型は飛ばす
        foreach (var type in types.Where(t => t.Namespace == "SkipRun.Tests").OrderBy(t => t.Name))
        {
            foreach (var method in type.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                var cases = method.GetCustomAttributes<TestCaseAttribute>().Select(a => a.Arguments).ToList();
                if (method.GetCustomAttribute<TestAttribute>() != null)
                {
                    var p = method.GetParameters();
                    if (p.Length == 0) cases.Add(new object[0]);
                    else
                    {
                        var vs = p[0].GetCustomAttribute<ValueSourceAttribute>();
                        var src = type.GetField(vs.SourceName, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
                        foreach (var v in (IEnumerable)src.GetValue(null)) cases.Add(new[] { v });
                    }
                }
                foreach (var args in cases)
                {
                    string name = $"{type.Name}.{method.Name}({string.Join(",", args.Select(a => a ?? "null"))})";
                    try
                    {
                        method.Invoke(Activator.CreateInstance(type), args);
                        pass++;
                    }
                    catch (TargetInvocationException e)
                    {
                        fail++;
                        var msg = e.InnerException.Message.Trim().Split('\n')[0];
                        Console.WriteLine($"FAIL {name}\n     {msg}");
                    }
                }
            }
        }
        Console.WriteLine($"\npassed {pass}, failed {fail}");
        return fail == 0 ? 0 : 1;
    }
}
