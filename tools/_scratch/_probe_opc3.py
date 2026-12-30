#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""精确查询 Session 高层读写 API 与 Subscription 类"""
import subprocess, os, glob

core = glob.glob(os.path.expanduser('~/.nuget/packages/opcfoundation.netstandard.opc.ua.core/1.5.376.213/lib/net6.0/Opc.Ua.Core.dll'))[0]
client = glob.glob(os.path.expanduser('~/.nuget/packages/opcfoundation.netstandard.opc.ua.client/1.5.376.213/lib/net6.0/Opc.Ua.Client.dll'))[0]

prog = r'''
using System;
using System.Linq;
using System.Reflection;
using System.IO;

class P {
  static void Main(string[] a) {
    var asm = Assembly.LoadFrom(a[0]);
    foreach (var tn in a.Skip(1)) {
      var t = asm.GetTypes().FirstOrDefault(x => x.Name == tn);
      if (t == null) { Console.WriteLine($"### {tn}: NOT FOUND in {Path.GetFileName(a[0])}"); continue; }
      Console.WriteLine($"### {t.FullName}  [{Path.GetFileName(a[0])}]");
      foreach (var m in t.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly)
                       .Where(m => !m.IsSpecialName)
                       .Where(m => m.Name.Contains("Write")||m.Name.Contains("Read")||m.Name.Contains("Subscribe")
                                ||m.Name.Contains("Notification")||m.Name.Contains("AddItem")||m.Name.Contains("Remove")
                                ||m.Name.Contains("Create")||m.Name.Contains("Connect"))
                       .OrderBy(m=>m.Name)) {
        var ps = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
        Console.WriteLine($"  {m.ReturnType.Name} {m.Name}({ps})");
      }
      foreach (var p in t.GetProperties(BindingFlags.Public|BindingFlags.Instance|BindingFlags.DeclaredOnly))
        Console.WriteLine($"  P {p.PropertyType.Name} {p.Name}");
    }
  }
}
'''

base = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe'
open(base + r'\Program.cs','w',encoding='utf-8').write(prog)

dotnet = r'C:\Program Files\dotnet\dotnet.exe'
r = subprocess.run([dotnet,'run','--project',base+r'\probe.csproj','--',client,
                    'Subscription','MonitoredItem','MonitoredItemNotificationEventArgs'],
                   capture_output=True, text=True, cwd=base)
print(r.stdout[:9000])
if r.returncode: print('ERR:', r.stderr[-1500:])
