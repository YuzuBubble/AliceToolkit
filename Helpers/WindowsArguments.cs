using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;

namespace AliceToolkit.Helpers;

internal static class WindowsArguments
{
    public static IReadOnlyList<string> Parse(string arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments))
        {
            return [];
        }

        if (arguments.Contains('\0'))
        {
            throw new ArgumentException("启动参数不能包含空字符。");
        }

        // 第一个参数按 Windows 的可执行文件名规则解析，使用固定名称占据该位置。
        var argv = CommandLineToArgvW("AliceToolkit " + arguments, out var count);
        if (argv == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            var result = new string[count - 1];
            for (var index = 1; index < count; index++)
            {
                result[index - 1] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, index * IntPtr.Size))!;
            }
            return result;
        }
        finally
        {
            LocalFree(argv);
        }
    }

    public static string Quote(string argument, bool always = false)
    {
        if (!always && argument.Length > 0 && !argument.Any(c => char.IsWhiteSpace(c) || c == '"'))
        {
            return argument;
        }

        var result = new StringBuilder().Append('"');
        var backslashes = 0;
        foreach (var character in argument)
        {
            if (character == '\\')
            {
                backslashes++;
                continue;
            }

            result.Append('\\', character == '"' ? backslashes * 2 + 1 : backslashes);
            result.Append(character);
            backslashes = 0;
        }
        return result.Append('\\', backslashes * 2).Append('"').ToString();
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CommandLineToArgvW(string commandLine, out int argumentCount);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr pointer);
}
