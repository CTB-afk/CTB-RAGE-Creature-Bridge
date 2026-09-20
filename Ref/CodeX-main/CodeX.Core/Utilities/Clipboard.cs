using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace CodeX.Core.Utilities
{
    public static class Clipboard
    {
        //why is this even necessary? :(
        //would be nice if the base framework included this sort of thing!

        public static string GetText()
        {
            if (IsClipboardFormatAvailable(UnicodeTextFormat) == false) return null;
            if (OpenClipboard() == false) return null;
            try
            {
                var h = GetClipboardData(UnicodeTextFormat);
                if (h == 0) return null;
                var ptr = GlobalLock(h);
                if (ptr == 0) return null;
                try
                {
                    var size = GlobalSize(h);
                    var buf = new byte[size];
                    Marshal.Copy(ptr, buf, 0, size);
                    return Encoding.Unicode.GetString(buf, 0, Math.Max(0, size - 2));
                }
                finally
                {
                    GlobalUnlock(ptr);
                }
            }
            finally
            {
                CloseClipboard();
            }
        }
        public static void SetText(string text)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (OpenClipboard() == false) return;
            try
            {
                EmptyClipboard();
                var buf = Encoding.Unicode.GetBytes(text);
                var h = Marshal.AllocHGlobal(buf.Length + 2);//adding null terminator
                if (h == 0) return;
                try
                {
                    Marshal.Copy(buf, 0, h, buf.Length);
                    Marshal.WriteInt16(h + buf.Length, 0);//make sure null terminator is actually zero
                    SetClipboardData(UnicodeTextFormat, h);
                    h = 0;//only free this if it fails? crash otherwise, clipboard has to take ownership of it
                }
                finally
                {
                    if (h != 0) Marshal.FreeHGlobal(h);
                }
            }
            finally
            {
                CloseClipboard();
            }
        }

        private static bool OpenClipboard()
        {
            var attempts = 0;
            while (attempts < 10)
            {
                if (OpenClipboard(0)) return true;
                Thread.Sleep(100);
                attempts++;
            }
            return false;
        }

        private static uint UnicodeTextFormat = 13;
        [DllImport("User32.dll", SetLastError = true)] private static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("User32.dll", SetLastError = true)] private static extern IntPtr GetClipboardData(uint uFormat);
        [DllImport("User32.dll", SetLastError = true)] private static extern IntPtr SetClipboardData(uint uFormat, IntPtr data);
        [DllImport("User32.dll", SetLastError = true)] private static extern bool OpenClipboard(IntPtr hWndNewOwner);
        [DllImport("User32.dll", SetLastError = true)] private static extern bool CloseClipboard();
        [DllImport("User32.dll", SetLastError = true)] private static extern bool EmptyClipboard();
        [DllImport("Kernel32.dll", SetLastError = true)] private static extern int GlobalSize(IntPtr hMem);
        [DllImport("Kernel32.dll", SetLastError = true)] private static extern IntPtr GlobalLock(IntPtr hMem);
        [DllImport("Kernel32.dll", SetLastError = true)] private static extern bool GlobalUnlock(IntPtr hMem);
    }
}
