// Offline integration metadata check with Mono.Cecil. Does not run either mod.
using System;
using System.Collections.Generic;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
class PairCheck
{
    static IEnumerable<TypeDefinition> Types(ModuleDefinition m) {
        return m.GetTypes().Where(x=>x.Name!="<Module>");
    }
    static void Check(AssemblyDefinition a, string name, string version, int key, string folder)
    {
        if (a.Name.Name!=name || a.Name.Version.ToString()!=version) throw new Exception("Version mismatch");
        var mod=a.MainModule;
        var entries=Types(mod).Where(t=>t.CustomAttributes.Any(x=>x.AttributeType.Name=="KSPAddon")).ToList();
        if(entries.Count==0)throw new Exception("Missing KSP entry point");
        var keys=new HashSet<int>();bool path=false;
        foreach(var m in Types(mod).SelectMany(t=>t.Methods).Where(m=>m.HasBody))
        foreach(var i in m.Body.Instructions)
        {
            if(i.OpCode==OpCodes.Ldstr && ((string)i.Operand).Contains(folder))path=true;
            var target=i.Operand as MethodReference;
            if(target!=null && target.Name=="GetKeyDown" && target.DeclaringType.FullName=="UnityEngine.Input" &&
                  i.Previous!=null && i.Previous.OpCode==OpCodes.Ldc_I4)
                keys.Add((int)i.Previous.Operand);
        }
        if(!keys.Contains(key)||!path)throw new Exception("Hotkey or local path mismatch for "+name);
        Console.WriteLine("{0} {1} | {2} KSP entry class(es) | F{3} | {4}",name,version,entries.Count,key-281,folder);
    }
    static void Main(string[] args)
    {
        var a=AssemblyDefinition.ReadAssembly(args[0]);
        var b=AssemblyDefinition.ReadAssembly(args[1]);
        var u=AssemblyDefinition.ReadAssembly(args[2]);
        var k=u.MainModule.GetType("UnityEngine.KeyCode");
        Func<string,int> code=name=>(int)k.Fields.Single(f=>f.Name==name).Constant;
        Check(a,"Emberwake","0.16.0.0",code("F7"),"settings.ini");
        Check(b,"TataraFlightRecorder","0.1.4.0",code("F8"),"TataraFlightData");
        foreach(var pair in new[]{new[]{a,b},new[]{b,a}})
            if(pair[0].MainModule.AssemblyReferences.Any(x=>x.Name==pair[1].Name.Name))throw new Exception("Cross reference");
        if(!a.MainModule.Resources.Any(x=>x.Name=="Tatara.Mission.png"))throw new Exception("Badge");
        if(Types(a.MainModule).Any(t=>t.Name=="RecordSurface" || t.Name=="CapsuleCheck"))throw new Exception("Test fixture");
        Console.WriteLine("PASS. Separate plugin identities, key bindings and data locations. No mutual assembly references.");
    }
}
