using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;

namespace DuchyOfThorns;

/// <summary>
/// Translates the code of the game to machine code in the background, from the moment the app starts.
///
/// C# is translated when it is needed for the first time, and Godot needs every method and property of a script as soon as
/// the first object with it is made. On a phone that was more than half of the time a map took to load, and froze the first
/// wave for up to 0.4 seconds.
/// </summary>
public static class CodePreparer
{
    private const BindingFlags OwnMethods = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;

    // The instructions in compiled C# that call a method. The number of the method follows them.
    private const byte Call = 0x28;
    private const byte CallVirtual = 0x6F;
    private const byte NewObject = 0x73;

    // What such a number ends with: a method of a library or of a generic class, or one with type parameters itself.
    // The other methods of the game end with something else. They are translated anyway.
    private const byte LibraryMethod = 0x0A;
    private const byte GenericMethod = 0x2B;

    /// <summary>Godot adds these to every script, for the editor. They take half of the time, and a finished game never calls them.</summary>
    private static readonly string[] editorMethods = ["SaveGodotObjectData", "RestoreGodotObjectData"];

    private static Task work = Task.CompletedTask;
    private static volatile bool isStopping;

    public static void Start() => work = Task.Run(Prepare);

    /// <summary>Has to be called when the game closes: it crashes if this still works while Godot cleans up.</summary>
    public static void Stop()
    {
        isStopping = true;
        work.Wait();
    }

    private static void Prepare()
    {
        bool isAndroid = OS.GetName() == "Android";
        HashSet<MethodBase> called = [];
        foreach (MethodBase method in FindOwn().TakeWhile(_ => !isStopping))
        {
            Translate(method, isAndroid);
            called.UnionWith(FindCalled(method));
        }
        // What the game uses of Godot and .NET, such as writing a save.
        foreach (MethodBase method in called.TakeWhile(_ => !isStopping))
        {
            Translate(method, isAndroid);
        }
    }

    /// <summary>The methods of the game itself.</summary>
    private static IEnumerable<MethodBase> FindOwn() => typeof(CodePreparer).Assembly.GetTypes()
        .Where(type => !type.IsAssignableTo(typeof(Delegate)))
        .SelectMany(type => type.GetMethods(OwnMethods).Concat<MethodBase>(type.GetConstructors(OwnMethods)))
        .Where(CanTranslate);

    private static bool CanTranslate(MethodBase method) => !method.IsAbstract && !method.ContainsGenericParameters
        && method.DeclaringType?.ContainsGenericParameters != true && !editorMethods.Contains(method.Name);

    private static void Translate(MethodBase method, bool isAndroid)
    {
        try
        {
            if (isAndroid)
            {
                // PrepareMethod does nothing in the .NET for Android, but nobody can get a pointer to a method that isn't translated.
                method.MethodHandle.GetFunctionPointer();
            }
            else
            {
                RuntimeHelpers.PrepareMethod(method.MethodHandle);
            }
        }
        catch (Exception e)
        {
            // Then it is translated when it is needed.
            GD.PushWarning($"Can't prepare {method.DeclaringType?.Name}.{method.Name}: {e.Message}");
        }
    }

    /// <summary>What a method calls of Godot, .NET and generic classes.</summary>
    private static IEnumerable<MethodBase> FindCalled(MethodBase method)
    {
        byte[] code = method.GetMethodBody()?.GetILAsByteArray() ?? [];
        for (int i = 0; i + sizeof(int) < code.Length; i++)
        {
            if (code[i] is Call or CallVirtual or NewObject && code[i + sizeof(int)] is LibraryMethod or GenericMethod
                && Resolve(method.Module, BitConverter.ToInt32(code, i + 1)) is MethodBase found && CanTranslate(found))
            {
                yield return found;
            }
        }
    }

    private static MethodBase? Resolve(Module module, int number)
    {
        try
        {
            return module.ResolveMethod(number);
        }
        catch (Exception)
        {
            // It only looked like a call.
            return null;
        }
    }
}
