Add-Type @"
using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
public static class EaDialogs {
 delegate bool Callback(IntPtr h,IntPtr p);
 [DllImport("user32.dll")] static extern bool EnumWindows(Callback a,IntPtr x);
 [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr w, Callback a,IntPtr x);
 [DllImport("user32.dll")] static extern int GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,StringBuilder s,int n);
 [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
 static string Get(IntPtr h,bool cl=false){var b=new StringBuilder(240);if(cl)GetClassName(h,b,240);else GetWindowText(h,b,240);return b.ToString();}
 public static void Read(){EnumWindows(delegate(IntPtr h,IntPtr unused){int id;GetWindowThreadProcessId(h,out id);try{if(Process.GetProcessById(id).ProcessName=="EA" && (Get(h,true)=="#32770"||Get(h).Contains("EA -"))) {Console.WriteLine("{0} visible={1} {2} {3}",id,IsWindowVisible(h),Get(h,true),Get(h));if(Get(h,true)=="#32770")EnumChildWindows(h,delegate(IntPtr c,IntPtr x){if(Get(c)!="")Console.WriteLine("  "+Get(c));return true;},IntPtr.Zero);}}catch{}return true;},IntPtr.Zero);}
}
"@
[EaDialogs]::Read()
