#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""查 Subscription/MonitoredItem 构造函数与 NotificationValue 转换"""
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
      foreach (var t in asm.GetTypes().Where(x => x.IsPublic)) {
        var ctors = t.GetConstructors(BindingFlags.Public|BindingFlags.Instance);
        var interesting = ctors.Where(c => {
            var ps = c.GetParameters();
            return ps.Length > 0 && ps.Length <= 6;
        }).ToList();
        if (!interesting.Any()) continue;
        var n = t.Name;
        
        Console.WriteLine($"### {t.FullName} [{Path.GetFileName(path)}]");
        foreach (var c in ctors) {
          var ps = string.Join(", ", c.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
          Console.WriteLine($"  ctor({ps})");
        }
        foreach (var m in t.GetMethods(BindingFlags.Public|BindingFlags.Static|BindingFlags.Instance|BindingFlags.DeclaredOnly)
                          .Where(m => !m.IsSpecialName && (m.Name.Contains("Notification")||m.Name.Contains("Decode")||m.Name.Contains("MonitoredItem")))) {
          var ps = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
          Console.WriteLine($"  M {m.ReturnType.Name} {m.Name}({ps})");
        }
        foreach (var p in t.GetProperties(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly))
          Console.WriteLine($"  P {p.PropertyType.Name} {p.Name}");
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
print(r.stdout[:8000])
if r.returncode: print('ERR:', r.stderr[-1500:])
