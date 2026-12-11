using System;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace SzendoTweaks.Security;

/// <summary>Stores the bot token in Windows Credential Manager for the current Windows user.</summary>
public static class BotTokenStore
{
    private const string TargetName = "SzendoTweaks.DiscordBotToken";
    private const int GenericCredential = 1;
    private const int PersistLocalMachine = 2;

    public static void Save(string token)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("The bot token can only be saved on Windows.");

        token = token.Trim();
        if (token.Length == 0)
            throw new ArgumentException("Enter a bot token first.", nameof(token));

        IntPtr secret = Marshal.StringToCoTaskMemUni(token);
        try
        {
            var credential = new NativeCredential
            {
                Type = GenericCredential,
                TargetName = TargetName,
                Comment = "SzendoTweaks Discord bot token",
                CredentialBlobSize = checked((token.Length + 1) * sizeof(char)),
                CredentialBlob = secret,
                Persist = PersistLocalMachine,
                UserName = Environment.UserName
            };

            if (!CredWrite(ref credential, 0))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not save the bot token.");
        }
        finally
        {
            Marshal.ZeroFreeCoTaskMemUnicode(secret);
        }
    }

    public static bool TryRead(out string? token)
    {
        token = null;
        if (!OperatingSystem.IsWindows())
            return false;

        if (!CredRead(TargetName, GenericCredential, 0, out IntPtr credentialPointer))
        {
            int error = Marshal.GetLastWin32Error();
            if (error == 1168) // ERROR_NOT_FOUND
                return false;
            throw new Win32Exception(error, "Windows could not read the saved bot token.");
        }

        try
        {
            var credential = Marshal.PtrToStructure<NativeCredential>(credentialPointer);
            if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize == 0)
                return false;
            token = Marshal.PtrToStringUni(credential.CredentialBlob, credential.CredentialBlobSize / sizeof(char))?.TrimEnd('\0');
            return !string.IsNullOrWhiteSpace(token);
        }
        finally
        {
            CredFree(credentialPointer);
        }
    }

    public static void Delete()
    {
        if (!OperatingSystem.IsWindows())
            return;
        if (!CredDelete(TargetName, GenericCredential, 0))
        {
            int error = Marshal.GetLastWin32Error();
            if (error != 1168) // ERROR_NOT_FOUND
                throw new Win32Exception(error, "Windows could not remove the saved bot token.");
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public int Flags;
        public int Type;
        public string TargetName;
        public string? Comment;
        public long LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string? UserName;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredWrite(ref NativeCredential credential, int flags);

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll", EntryPoint = "CredDeleteW", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredDelete(string target, int type, int flags);

    [DllImport("advapi32.dll", SetLastError = false)]
    private static extern void CredFree(IntPtr buffer);
}
