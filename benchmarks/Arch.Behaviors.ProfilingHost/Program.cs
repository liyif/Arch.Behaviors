using Arch.Behaviors;
using Arch.Behaviors.Benchmarks;
using System.Reflection;
using System.Text.Json;

if (args.Contains("--probe-skips")) {
    SkipProbe.Run(args);
    return;
}

var noSeed = args.Contains("--no-seed");
var inspect = args.Contains("--inspect");
args = args.Where(value => value is not ("--no-seed" or "--inspect")).ToArray();
var assembly = typeof(CompositeBehavior).Assembly;
var entry = assembly.EntryPoint!;
var outputIndex = Array.IndexOf(args, "--output");
var output = args[outputIndex + 1];
try {
    if (!noSeed) entry.Invoke(null, [new[] { "--suite", "warm", "--filter", "__no_timed_case__", "--output", output + ".seed.jsonl" }]);
    entry.Invoke(null, [args]);
    if (inspect) {
        var delegates = new List<object>();
        foreach (var type in assembly.GetTypes()) {
            foreach (var field in type.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)) {
                if (field.FieldType != typeof(Action<IProbe>) || field.GetValue(null) is not Delegate value) continue;
                var pointer = (IntPtr)typeof(Delegate).GetField("_methodPtr", BindingFlags.Instance | BindingFlags.NonPublic)!.GetValue(value)!;
                var references = assembly.GetTypes().SelectMany(owner => owner.GetMethods(BindingFlags.Static | BindingFlags.Instance |
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)).Where(method => {
                        var il = method.GetMethodBody()?.GetILAsByteArray();
                        if (il is null) return false;
                        var token = BitConverter.GetBytes(field.MetadataToken);
                        for (var index = 1; index + 3 < il.Length; index++)
                            if (il[index - 1] is 0x7e or 0x7f or 0x80 && il.AsSpan(index, 4).SequenceEqual(token)) return true;
                        return false;
                    }).Select(method => method.DeclaringType!.FullName + "." + method.Name).ToArray();
                delegates.Add(new { field = type.FullName + "." + field.Name, references, method = value.Method.ToString(),
                    declaringType = value.Method.DeclaringType!.FullName, methodPointer = pointer.ToString("x") });
            }
        }
        File.WriteAllText(output + ".delegates.json", JsonSerializer.Serialize(new { delegates,
            types = assembly.GetTypes().Concat(typeof(BehaviorRuntime).Assembly.GetTypes())
                .Concat(new[] { typeof(Type), typeof(object), typeof(string), typeof(Exception), typeof(Arch.Core.Archetype) })
                .Where(type => !type.ContainsGenericParameters && !type.IsByRefLike && !type.IsPointer && !type.IsByRef)
                .SelectMany(type => new[] { type, type.MakeArrayType() })
                .Concat(new[] { typeof(System.Collections.ObjectModel.ReadOnlyCollection<IEffect>) })
                .Select(type => new { type = type.FullName, methodTable = type.TypeHandle.Value.ToString("x") })
        }, new JsonSerializerOptions { WriteIndented = true }));
    }
}
catch (TargetInvocationException error) when (error.InnerException is not null) {
    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();
}
