using System;
using System.Diagnostics;

namespace PromptOptimizer.Windows.Services;

public static class ForegroundAppService
{
	public static string? GetForegroundProcessName()
	{
		nint foregroundWindow = NativeMethods.GetForegroundWindow();
		if (foregroundWindow == IntPtr.Zero)
		{
			return null;
		}
		NativeMethods.GetWindowThreadProcessId(foregroundWindow, out var processId);
		if (processId == 0)
		{
			return null;
		}
		try
		{
			return Process.GetProcessById((int)processId).ProcessName;
		}
		catch
		{
			return null;
		}
	}
}
