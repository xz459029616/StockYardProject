#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""查 Subscription 与 MonitoredItem 的关联建立方式"""
import subprocess, os, glob

client = glob.glob(os.path.expanduser('~/.nuget/packages/opcfoundation.netstandard.opc.ua.client/1.5.376.213/lib/net6.0/Opc.Ua.Client.dll'))[0]

prog = r'''
using System;
using System.Linq;
using System.Reflection;
using System.IO;

class P {
  static void Main(string[] a) {
    var asm = Assembly.LoadFrom(a[0]);
    foreach (var t in asm.GetTypes().Where(x => x.IsPublic)) {
      var n = t.Name;
      if (n != "Subscription" && n != "MonitoredItem" && n != "SubscriptionCollection") continue;
      Console.WriteLine($"### {t.FullName}");
      foreach (var m in t.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly)
                         .Where(m => !m.IsSpecialName)) {
        var ps = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
        Console.WriteLine($"  M {m.ReturnType.Name} {m.Name}({ps})");
      }
      foreach (var p in t.GetProperties(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly)) {
        var setter = p.SetMethod;
        var acc = setter == null ? "只读" : (setter.IsPublic ? "public set" : "非public set");
        Console.WriteLine($"  P {p.PropertyType.Name} {p.Name}  [{acc}]");
      }
    }
  }
}
'''

base = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe'
open(base + r'\Program.cs','w',encoding='utf-8').write(prog)
dotnet = r'C:\Program Files\dotnet\dotnet.exe'
r = subprocess.run([dotnet,'run','--project',base+r'\probe.csproj','--',client],
                   capture_output=True, text=True, cwd=base)
out = r.stdout
# 只输出 Subscription 与 MonitoredItem 段
for seg in out.split('### ')[1:]:
    name = seg.split('\n')[0]
    if 'Subscription ' in name or 'MonitoredItem ' in name:
        print('###', seg[:2600])
if r.returncode: print('ERR:', r.stderr[-1200:])
