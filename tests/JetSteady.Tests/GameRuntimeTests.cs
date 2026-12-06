using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Xunit;

namespace JetSteady.Tests;

/// <summary>
/// Runs JetSteady.GameProbe inside the Mono runtime that ships with the game, against the game's own
/// Assembly-CSharp.dll and BepInEx's Harmony. Only Unity's native functions are replaced (in temporary
/// copies of the UnityEngine assemblies) because there is no engine behind them. This covers the real
/// Human.PhysicsUpdate and the real patch, but not PhysX, rendering, networking or a loaded world.
/// </summary>
public class GameRuntimeTests
{
    [Fact]
    public void Mod_behaves_as_designed_in_the_games_real_player_physics()
    {
        string game = (string)AppContext.GetData("JetSteady.Tests.StationeersDirectory")!;
        string probe = Path.GetFullPath((string)AppContext.GetData("JetSteady.Tests.Probe")!);
        string mono = Path.Combine(game, "MonoBleedingEdge", "EmbedRuntime", "mono-2.0-bdwgc.dll");
        Assert.SkipUnless(OperatingSystem.IsWindows() && File.Exists(mono), $"No Stationeers install at '{game}'.");
        Assert.True(File.Exists(probe), $"Build the solution first: {probe} is missing.");

        // Under bin/, replaced on each run: Mono keeps the files open, so they cannot be deleted afterwards.
        string work = Path.Combine(AppContext.BaseDirectory, "game-copy");
        if (Directory.Exists(work))
        {
            Directory.Delete(work, recursive: true);
        }

        Directory.CreateDirectory(work);
        PrepareAssemblies(Path.Combine(game, "rocketstation_Data", "Managed"), work);
        string[] lines = RunProbe(mono, game, work, probe).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (string line in lines)
        {
            TestContext.Current.TestOutputHelper?.WriteLine(line);
        }

        Assert.DoesNotContain(lines, l => !l.StartsWith("PASS ", StringComparison.Ordinal));
        Assert.Contains(lines, l => l.Contains("a jetpack worn on a suit is stabilised (")); // the last check: the probe ran to the end
    }

    private static void PrepareAssemblies(string managed, string work)
    {
        using var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(managed);
        foreach (string source in Directory.GetFiles(managed, "*.dll"))
        {
            string target = Path.Combine(work, Path.GetFileName(source));
            if (!Path.GetFileName(source).StartsWith("UnityEngine", StringComparison.Ordinal))
            {
                File.Copy(source, target);
                continue;
            }

            using AssemblyDefinition assembly = AssemblyDefinition.ReadAssembly(source, new ReaderParameters { AssemblyResolver = resolver });
            foreach (MethodDefinition method in assembly.MainModule.GetTypes().SelectMany(t => t.Methods)
                         .Where(m => !m.HasBody && (m.IsInternalCall || m.IsPInvokeImpl)).ToList())
            {
                ReplaceNativeMethod(method);
            }

            assembly.Write(target);
        }
    }

    /// <summary>Native methods return default values, except the few the player physics step depends on.</summary>
    private static void ReplaceNativeMethod(MethodDefinition method)
    {
        if (method.IsPInvokeImpl)
        {
            method.PInvokeInfo = null;
            method.IsPInvokeImpl = false;
        }

        method.ImplAttributes = Mono.Cecil.MethodImplAttributes.IL | Mono.Cecil.MethodImplAttributes.Managed;
        method.Body = new Mono.Cecil.Cil.MethodBody(method) { InitLocals = true };
        ILProcessor il = method.Body.GetILProcessor();

        switch (method.DeclaringType.FullName + "." + method.Name)
        {
            case "UnityEngine.Rigidbody.get_velocity_Injected":
            case "UnityEngine.Rigidbody.set_velocity_Injected":
                TypeReference vector = ((ByReferenceType)method.Parameters[0].ParameterType).ElementType;
                FieldDefinition store = method.DeclaringType.Fields.FirstOrDefault(f => f.Name == "FakeVelocity");
                if (store == null)
                {
                    store = new FieldDefinition("FakeVelocity", Mono.Cecil.FieldAttributes.Public | Mono.Cecil.FieldAttributes.Static, vector);
                    method.DeclaringType.Fields.Add(store);
                }

                il.Emit(OpCodes.Ldarg_1);
                if (method.Name.StartsWith("get", StringComparison.Ordinal))
                {
                    il.Emit(OpCodes.Ldsfld, store);
                    il.Emit(OpCodes.Stobj, vector);
                }
                else
                {
                    il.Emit(OpCodes.Ldobj, vector);
                    il.Emit(OpCodes.Stsfld, store);
                }

                break;
            case "UnityEngine.Rigidbody.get_mass":
                il.Emit(OpCodes.Ldc_R4, 1f);
                break;
            case "UnityEngine.Time.get_fixedDeltaTime":
                il.Emit(OpCodes.Ldc_R4, 0.02f);
                break;
            case "UnityEngine.Behaviour.get_enabled":
                il.Emit(OpCodes.Ldc_I4_1);
                break;
            default:
                if (method.ReturnType.MetadataType != MetadataType.Void)
                {
                    var result = new VariableDefinition(method.ReturnType);
                    method.Body.Variables.Add(result);
                    il.Emit(OpCodes.Ldloc, result);
                }

                break;
        }

        il.Emit(OpCodes.Ret);
    }

    private static string RunProbe(string monoPath, string game, string work, string probe)
    {
        NativeLibrary.SetDllImportResolver(Assembly.GetExecutingAssembly(),
            (name, _, _) => name == MonoRuntime.Library ? NativeLibrary.Load(monoPath) : 0);

        MonoRuntime.mono_set_dirs(work, Path.Combine(game, "MonoBleedingEdge", "etc"));
        MonoRuntime.mono_set_assemblies_path(string.Join(';', work, Path.GetDirectoryName(probe), Path.Combine(game, "BepInEx", "core")));
        nint domain = MonoRuntime.mono_jit_init_version("JetSteady", "v4.0.30319");
        MonoRuntime.mono_domain_set_config(domain, work, "none");

        nint assembly = MonoRuntime.mono_domain_assembly_open(domain, probe);
        Assert.NotEqual(0, assembly);
        nint type = MonoRuntime.mono_class_from_name(MonoRuntime.mono_assembly_get_image(assembly), "JetSteady.GameProbe", "Probe");
        nint run = MonoRuntime.mono_class_get_method_from_name(type, "Run", 0);
        nint result = MonoRuntime.mono_runtime_invoke(run, 0, 0, out nint exception);
        Assert.Equal(0, exception);
        return Marshal.PtrToStringUTF8(MonoRuntime.mono_string_to_utf8(result))!;
    }

    private static class MonoRuntime
    {
        public const string Library = "game-mono";

        [DllImport(Library)] public static extern void mono_set_dirs(string assemblyDir, string configDir);
        [DllImport(Library)] public static extern void mono_set_assemblies_path(string path);
        [DllImport(Library)] public static extern nint mono_jit_init_version(string name, string version);
        [DllImport(Library)] public static extern void mono_domain_set_config(nint domain, string baseDir, string configFile);
        [DllImport(Library)] public static extern nint mono_domain_assembly_open(nint domain, string path);
        [DllImport(Library)] public static extern nint mono_assembly_get_image(nint assembly);
        [DllImport(Library)] public static extern nint mono_class_from_name(nint image, string ns, string name);
        [DllImport(Library)] public static extern nint mono_class_get_method_from_name(nint type, string name, int parameters);
        [DllImport(Library)] public static extern nint mono_runtime_invoke(nint method, nint instance, nint args, out nint exception);
        [DllImport(Library)] public static extern nint mono_string_to_utf8(nint text);
    }
}
