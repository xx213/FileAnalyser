using Microsoft.Win32.SafeHandles;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace FileVault.Core.Services;

/// <summary>
/// Windows implementation of <see cref="IDiskTypeDetector"/>.
/// Uses IOCTL_STORAGE_QUERY_PROPERTY (StorageDeviceSeekPenaltyProperty) to determine
/// whether a drive incurs a seek penalty (HDD) or not (SSD/NVMe).
/// Results are cached per drive root letter so the kernel call is made at most once per drive.
/// </summary>
public sealed class WindowsDiskTypeDetector : IDiskTypeDetector
{
    private readonly ConcurrentDictionary<string, DriveStorageType> _cache = new(StringComparer.OrdinalIgnoreCase);

    /// <inheritdoc />
    public DriveStorageType DetectForPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return DriveStorageType.Unknown;
        }

        // Network paths (UNC \\server\share or mapped drives backed by network)
        if (path.StartsWith(@"\\", StringComparison.Ordinal))
        {
            return DriveStorageType.Network;
        }

        string root = Path.GetPathRoot(path) ?? string.Empty; // e.g. "C:\"
        if (string.IsNullOrEmpty(root))
        {
            return DriveStorageType.Unknown;
        }

        return _cache.GetOrAdd(root, DetectForRoot);
    }

    // ── Internal detection ────────────────────────────────────────────────────

    private static DriveStorageType DetectForRoot(string root)
    {
        try
        {
            // Check if it is a network drive via DriveInfo before touching IOCTL
            DriveInfo driveInfo = new(root);
            if (driveInfo.DriveType == System.IO.DriveType.Network)
            {
                return DriveStorageType.Network;
            }

            // Map drive letter to physical disk number via volume → disk extent
            int physicalDiskNumber = GetPhysicalDiskNumber(root);
            if (physicalDiskNumber < 0)
            {
                return DriveStorageType.Unknown;
            }

            string devicePath = $@"\\.\PhysicalDrive{physicalDiskNumber}";

            // First check: seek penalty (HDD vs SSD/NVMe)
            bool? hasSeekPenalty = QuerySeekPenalty(devicePath);
            if (hasSeekPenalty == null)
            {
                return DriveStorageType.Unknown;
            }

            if (hasSeekPenalty == true)
            {
                return DriveStorageType.HDD;
            }

            // No seek penalty — distinguish NVMe from SATA SSD by bus type
            StorageBusType busType = QueryBusType(devicePath);
            return busType == StorageBusType.NVMe ? DriveStorageType.NVMe : DriveStorageType.SSD;
        }
        catch
        {
            return DriveStorageType.Unknown;
        }
    }

    // ── IOCTL: seek penalty ───────────────────────────────────────────────────

    private static bool? QuerySeekPenalty(string devicePath)
    {
        using SafeFileHandle handle = NativeMethods.CreateFile(
            devicePath,
            0,                                      // no read/write access needed
            FileShare.ReadWrite,
            IntPtr.Zero,
            FileMode.Open,
            FileAttributes.Normal,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            return null;
        }

        var query = new NativeMethods.StoragePropertyQuery
        {
            PropertyId = NativeMethods.StoragePropertyId.StorageDeviceSeekPenaltyProperty,
            QueryType = NativeMethods.StorageQueryType.PropertyStandardQuery
        };

        var seekPenalty = new NativeMethods.DeviceSeekPenaltyDescriptor();
        int size = Marshal.SizeOf(seekPenalty);

        bool success = NativeMethods.DeviceIoControl(
            handle,
            NativeMethods.IOCTL_STORAGE_QUERY_PROPERTY,
            ref query,
            Marshal.SizeOf(query),
            ref seekPenalty,
            size,
            out _,
            IntPtr.Zero);

        return success ? seekPenalty.IncursSeekPenalty : null;
    }

    // ── IOCTL: bus type (NVMe vs SATA) ───────────────────────────────────────

    private static StorageBusType QueryBusType(string devicePath)
    {
        using SafeFileHandle handle = NativeMethods.CreateFile(
            devicePath,
            0,
            FileShare.ReadWrite,
            IntPtr.Zero,
            FileMode.Open,
            FileAttributes.Normal,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            return StorageBusType.Unknown;
        }

        var query = new NativeMethods.StoragePropertyQuery
        {
            PropertyId = NativeMethods.StoragePropertyId.StorageAdapterProperty,
            QueryType = NativeMethods.StorageQueryType.PropertyStandardQuery
        };

        var descriptor = new NativeMethods.StorageAdapterDescriptor();

        bool success = NativeMethods.DeviceIoControl(
            handle,
            NativeMethods.IOCTL_STORAGE_QUERY_PROPERTY,
            ref query,
            Marshal.SizeOf(query),
            ref descriptor,
            Marshal.SizeOf(descriptor),
            out _,
            IntPtr.Zero);

        return success ? (StorageBusType)descriptor.BusType : StorageBusType.Unknown;
    }

    // ── Volume → physical disk mapping ───────────────────────────────────────

    private static int GetPhysicalDiskNumber(string root)
    {
        // Open the volume (e.g. \\.\C:)
        string volumePath = $@"\\.\{root.TrimEnd('\\')}";

        using SafeFileHandle handle = NativeMethods.CreateFile(
            volumePath,
            0,
            FileShare.ReadWrite,
            IntPtr.Zero,
            FileMode.Open,
            FileAttributes.Normal,
            IntPtr.Zero);

        if (handle.IsInvalid)
        {
            return -1;
        }

        // IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS
        int bufferSize = Marshal.SizeOf<NativeMethods.VolumeDiskExtents>();
        IntPtr buffer = Marshal.AllocHGlobal(bufferSize);

        try
        {
            bool success = NativeMethods.DeviceIoControl(
                handle,
                NativeMethods.IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS,
                IntPtr.Zero,
                0,
                buffer,
                bufferSize,
                out _,
                IntPtr.Zero);

            if (!success)
            {
                return -1;
            }

            NativeMethods.VolumeDiskExtents extents = Marshal.PtrToStructure<NativeMethods.VolumeDiskExtents>(buffer);
            return extents.NumberOfDiskExtents > 0 ? (int)extents.Extents.DiskNumber : -1;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    // ── Bus type enum ─────────────────────────────────────────────────────────

    private enum StorageBusType
    {
        Unknown = 0,
        NVMe = 17         // BusTypeNvme in Windows SDK
    }

    // ── Native interop ────────────────────────────────────────────────────────

    private static class NativeMethods
    {
        internal const uint IOCTL_STORAGE_QUERY_PROPERTY = 0x002D1400;
        internal const uint IOCTL_VOLUME_GET_VOLUME_DISK_EXTENTS = 0x00560000;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        internal static extern SafeFileHandle CreateFile(
            string lpFileName,
            uint dwDesiredAccess,
            FileShare dwShareMode,
            IntPtr lpSecurityAttributes,
            FileMode dwCreationDisposition,
            FileAttributes dwFlagsAndAttributes,
            IntPtr hTemplateFile);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            ref StoragePropertyQuery lpInBuffer,
            int nInBufferSize,
            ref DeviceSeekPenaltyDescriptor lpOutBuffer,
            int nOutBufferSize,
            out uint lpBytesReturned,
            IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            ref StoragePropertyQuery lpInBuffer,
            int nInBufferSize,
            ref StorageAdapterDescriptor lpOutBuffer,
            int nOutBufferSize,
            out uint lpBytesReturned,
            IntPtr lpOverlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        internal static extern bool DeviceIoControl(
            SafeFileHandle hDevice,
            uint dwIoControlCode,
            IntPtr lpInBuffer,
            int nInBufferSize,
            IntPtr lpOutBuffer,
            int nOutBufferSize,
            out uint lpBytesReturned,
            IntPtr lpOverlapped);

        internal enum StoragePropertyId
        {
            StorageDeviceProperty = 0,
            StorageAdapterProperty = 1,
            StorageDeviceSeekPenaltyProperty = 7
        }

        internal enum StorageQueryType
        {
            PropertyStandardQuery = 0
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct StoragePropertyQuery
        {
            public StoragePropertyId PropertyId;
            public StorageQueryType QueryType;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 1)]
            public byte[] AdditionalParameters;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DeviceSeekPenaltyDescriptor
        {
            public uint Version;
            public uint Size;
            [MarshalAs(UnmanagedType.U1)]
            public bool IncursSeekPenalty;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct StorageAdapterDescriptor
        {
            public uint Version;
            public uint Size;
            public uint MaximumTransferLength;
            public uint MaximumPhysicalPages;
            public uint AlignmentMask;
            [MarshalAs(UnmanagedType.U1)] public bool AdapterUsesPio;
            [MarshalAs(UnmanagedType.U1)] public bool AdapterScansDown;
            [MarshalAs(UnmanagedType.U1)] public bool CommandQueueing;
            [MarshalAs(UnmanagedType.U1)] public bool AcceleratedTransfer;
            public uint BusType;
            public ushort BusMajorVersion;
            public ushort BusMinorVersion;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct DiskExtent
        {
            public uint DiskNumber;
            public long StartingOffset;
            public long ExtentLength;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct VolumeDiskExtents
        {
            public uint NumberOfDiskExtents;
            public DiskExtent Extents;   // first extent only — sufficient for single-disk volumes
        }
    }
}
