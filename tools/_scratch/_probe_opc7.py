#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""查 Subscription/MonitoredItem 的可用构造（含非 public）与 Session 属性"""
import subprocess, os, glob

client = glob.glob(os.path.expanduser('~/.nuget/packages/opcfoundation.netstandard.opc.ua.client/1.5.376.213/lib/net6.0/Opc.Ua.Client.dll'))[0]
core = glob.glob(os.path.expanduser('~/.nuget/packages/opcfoundation.netstandard.opc.ua.core/1.5.376.213/lib/net6.0/Opc.Ua.Core.dll'))[0]

prog = r'''
using System;
using System.Linq;
using System.Reflection;
using System.IO;

class P {
  static void Main(string[] a) {
    foreach (var path in a) {
      var asm = Assembly.LoadFrom(path);
      foreach (var t in asm.GetTypes().Where(x => x.IsPublic || x.IsNestedPublic)) {
        var n = t.Name;
        if (n != "Session") continue;
        Console.WriteLine($"### {t.FullName} [{Path.GetFileName(path)}]");
        foreach (var p in t.GetProperties(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly)) { var st2=p.SetMethod; var acc2 = st2==null?"无setter":(st2.IsPublic?"public set":"internal set"); Console.WriteLine($"  P {p.PropertyType.Name} {p.Name} [{acc2}]"); } foreach (var c in t.GetConstructors(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)) {
          var ps = string.Join(", ", c.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
          Console.WriteLine($"  ctor[{(c.IsPublic?"public":"nonpublic")}] ({ps})");
        }
        foreach (var p in t.GetProperties(BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.DeclaredOnly)) {
          var st = p.SetMethod;
          var acc = st == null ? "无 setter" : (st.IsPublic ? "public set" : (st.IsAssembly ? "internal set" : "private/protected set"));
          Console.WriteLine($"  P {p.PropertyType.Name} {p.Name}  [{acc}]");
        }
      }
    }
  }
}
'''

base = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe'
open(base + r'\Program.cs','w',encoding='utf-8').write(prog)
dotnet = r'C:\Program Files\dotnet\dotnet.exe'
r = subprocess.run([dotnet,'run','--project',base+r'\probe.csproj','--',client,core],
                   capture_output=True, text=True, cwd=base)
print(r.stdout[:5000])
if r.returncode: print('ERR:', r.stderr[-1200:])
