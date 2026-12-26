// Copyright (c) hippieZhou. All rights reserved.

using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Windows.ApplicationModel;
using Windows.Storage;

namespace BinggoWallpapers.Infrastructure.Helpers;

public static class RuntimeHelper
{
    private const string BinggoWallpapers = nameof(BinggoWallpapers);
    private const string TempStateDir = "TempState";
    private const string LocalCacheDir = "LocalCache";
    private const string LogsDir = "Logs";

    private static readonly Lazy<bool> _isMsix = new(() =>
    {
        var length = 0;
        return GetCurrentPackageFullName(ref length, null) != 15700L;
    });

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetCurrentPackageFullName(ref int packageFullNameLength, StringBuilder packageFullName);

    public static bool IsMSIX => _isMsix.Value;

    [DllImport("ntdll.dll", EntryPoint = "RtlGetVersion", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int RtlGetVersion(ref OSVERSIONINFOEX versionInfo);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct OSVERSIONINFOEX
    {
        public int dwOSVersionInfoSize;
        public int dwMajorVersion;
        public int dwMinorVersion;
        public int dwBuildNumber;
        public int dwPlatformId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string szCSDVersion;
        public ushort wServicePackMajor;
        public ushort wServicePackMinor;
        public ushort wSuiteMask;
        public byte wProductType;
        public byte wReserved;
    }

    public static (int Major, int Minor, int Build, string Desc) GetOSVersion()
    {
        var osVersionInfo = new OSVERSIONINFOEX
        {
            dwOSVersionInfoSize = Marshal.SizeOf<OSVERSIONINFOEX>()
        };

        if (RtlGetVersion(ref osVersionInfo) == 0)
        {
            var desc = $"{osVersionInfo.dwMajorVersion}.{osVersionInfo.dwMinorVersion}.{osVersionInfo.dwBuildNumber}";
            return (osVersionInfo.dwMajorVersion, osVersionInfo.dwMinorVersion, osVersionInfo.dwBuildNumber, desc);
        }

        var v = Environment.OSVersion.Version;
        return (v.Major, v.Minor, v.Build, $"{v.Major}.{v.Minor}.{v.Build}");
    }

    public static Version GetAppVersion()
    {
        if (IsMSIX)
        {
            var packageVersion = Package.Current.Id.Version;
            return new(packageVersion.Major, packageVersion.Minor, packageVersion.Build, packageVersion.Revision);
        }

        return Assembly.GetExecutingAssembly().GetName().Version!;
    }

    public static string GetAppLogsPath() => Path.Combine(GetTempStatePath(), LogsDir);

    public static string GetAppCachePath() => GetLocalCachePath();

    private static string GetTempStatePath() => IsMSIX ? ApplicationData.Current.TemporaryFolder.Path : GetUnpackagedPath(TempStateDir);

    private static string GetLocalCachePath() => IsMSIX ? ApplicationData.Current.LocalCacheFolder.Path : GetUnpackagedPath(LocalCacheDir);

    private static string GetUnpackagedPath(params string[] paths)
    {
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), BinggoWallpapers, Path.Combine(paths));
    }
}
