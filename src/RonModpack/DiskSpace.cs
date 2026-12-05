using System;
using System.IO;
using System.Runtime.InteropServices;

namespace RonModpack
{
    internal sealed record DiskSpace(string Volume, ulong Available, ulong Required)
    {
        internal ulong Shortfall => Required > Available ? Required - Available : 0;

        internal void Ensure()
        {
            if (Shortfall > 0)
            {
                throw new IOException(UiText.Get("DiskShortfall", Volume, Shortfall / 1048576d,
                    Required / 1048576d, Available / 1048576d));
            }
        }

        internal static DiskSpace Read(string directory, ulong required)
        {
            var volume = Path.GetPathRoot(directory)!;
            if (!GetDiskFreeSpaceEx(directory, out var available, out _, out _))
            {
                throw new IOException(UiText.Get("DiskUnavailable", volume));
            }

            return new DiskSpace(volume, available, required);
        }

        internal static ulong AllocationUnit(string directory)
        {
            var volume = Path.GetPathRoot(directory)!;
            if (!GetDiskFreeSpace(volume, out var sectors, out var bytes, out _, out _) || sectors == 0 || bytes == 0)
            {
                throw new IOException(UiText.Get("DiskUnavailable", volume));
            }
            return (ulong)sectors * bytes;
        }

        internal static bool IsDiskFull(IOException error) => (error.HResult & 0xffff) is 0x27 or 0x70;

        [DllImport("kernel32.dll", EntryPoint = "GetDiskFreeSpaceExW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDiskFreeSpaceEx(string directory, out ulong available, out ulong capacity, out ulong free);

        [DllImport("kernel32.dll", EntryPoint = "GetDiskFreeSpaceW", CharSet = CharSet.Unicode, ExactSpelling = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetDiskFreeSpace(string root, out uint sectorsPerCluster, out uint bytesPerSector,
            out uint freeClusters, out uint clusters);
    }
}
