#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""反射查询 Opc.Ua 1.5.376.213 的真实 API 签名"""
import subprocess, os, sys, glob

core = glob.glob(os.path.expanduser('~/.nuget/packages/opcfoundation.netstandard.opc.ua.core/1.5.376.213/lib/net6.0/Opc.Ua.Core.dll'))
client = glob.glob(os.path.expanduser('~/.nuget/packages/opcfoundation.netstandard.opc.ua.client/1.5.376.213/lib/net6.0/Opc.Ua.Client.dll'))
print('core:', core)
print('client:', client)

prog = r'''
using System;
using System.Linq;
using System.Reflection;

class P {
  static void Main(string[] a) {
    var asm = Assembly.LoadFrom(a[0]);
    foreach (var tn in a.Skip(1)) {
      var t = asm.GetTypes().FirstOrDefault(x => x.Name == tn);
      if (t == null) { Console.WriteLine($"### {tn}: NOT FOUND"); continue; }
      Console.WriteLine($"### {t.FullName}");
      foreach (var m in t.GetMethods(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly)
                       .Where(m => !m.IsSpecialName).OrderBy(m=>m.Name)) {
        var ps = string.Join(", ", m.GetParameters().Select(p => $"{p.ParameterType.Name} {p.Name}"));
        Console.WriteLine($"  M {m.ReturnType.Name} {m.Name}({ps})");
      }
      foreach (var p in t.GetProperties(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly))
        Console.WriteLine($"  P {p.PropertyType.Name} {p.Name}");
      foreach (var f in t.GetFields(BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static|BindingFlags.DeclaredOnly).Take(20))
        Console.WriteLine($"  F {f.FieldType.Name} {f.Name}");
    }
  }
}
'''

os.makedirs(r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe', exist_ok=True)
proj = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe\probe.csproj'
io = r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe\Program.cs'
open(proj,'w',encoding='utf-8').write(
'''<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net8.0</TargetFramework>
    <Nullable>disable</Nullable>
    <AssemblyName>probe</AssemblyName>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="OPCFoundation.NetStandard.Opc.Ua.Client" Version="1.5.376.213" />
  </ItemGroup>
</Project>''')
open(io,'w',encoding='utf-8').write(prog)

dotnet = r'C:\Program Files\dotnet\dotnet.exe'
r = subprocess.run([dotnet,'run','--project',proj,'--',client[0],
                    'Session','Subscription','MonitoredItemNotificationEventArgs','ReadValueIdCollection'],
                   capture_output=True, text=True, cwd=r'C:\Users\StevenXu\WorkBuddy\2026-10-12-14-44\outputs\_probe')
print(r.stdout[:12000])
if r.returncode: print('STDERR:', r.stderr[-3000:])
