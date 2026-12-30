#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""同时反射 Core 与 Client 两个程序集，查找写值与订阅相关 API"""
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
    foreach (var path in a) {
      var asm = Assembly.LoadFrom(path);
      foreach (var t in asm.GetTypes().Where(x => x.IsPublic)) {
        var ms = t.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly)
                   .Where(m => !m.IsSpecialName)
                   .Where(m => m.Name.Contains("Write") || m.Name.Contains("AddItem")
                            || m.Name.Contains("Subscribe") || m.Name.Contains("Notification")
                            || m.Name.Contains("CreateSubscription") || m.Name.Contains("RemoveItem"))
                   .ToList();
        if (ms.Count == 0) continue;
        Console.WriteLine($"### {t.FullName}  [{Path.GetFileName(path)}]");
        foreach (var m in ms) {
          var ps = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
          Console.WriteLine($"  {m.ReturnType.Name} {m.Name}({ps})");
        }
      }
    }
  }
}
'''

base = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe'
os.makedirs(base, exist_ok=True)
open(base + r'\probe.csproj','w',encoding='utf-8').write(
'''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
    <Nullable>disable</Nullable><AssemblyName>probe</AssemblyName>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="OPCFoundation.NetStandard.Opc.Ua.Client" Version="1.5.376.213" />
  </ItemGroup>
</Project>''')
open(base + r'\Program.cs','w',encoding='utf-8').write(prog)

dotnet = r'C:\Program Files\dotnet\dotnet.exe'
r = subprocess.run([dotnet,'run','--project',base+r'\probe.csproj','--',core,client],
                   capture_output=True, text=True, cwd=base)
print(r.stdout[:9000])
if r.returncode: print('ERR:', r.stderr[-2000:])
