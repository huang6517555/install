using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Packager.Core.Services;

public sealed class PortProbe
{
    public PortProbeResult Probe(int port, IPAddress? address = null)
    {
        if (port is < 1 or > 65535)
            return new PortProbeResult(port, false, null, "端口必须在 1–65535 范围内。");

        try
        {
            using var listener = new TcpListener(address ?? IPAddress.Loopback, port);
            listener.Start();
            listener.Stop();
            return new PortProbeResult(port, true, null, null);
        }
        catch (SocketException)
        {
            var pid = FindListeningProcessId(port);
            return new PortProbeResult(port, false, pid, pid is null ? "端口已被占用，未能读取 PID。" : $"端口已被 PID {pid} 占用。");
        }
    }

    private static int? FindListeningProcessId(int port)
    {
        var nativePid = FindListeningProcessIdNative(port);
        if (nativePid is not null) return nativePid;

        try
        {
            using var process = Process.Start(new ProcessStartInfo
            {
                FileName = "netstat.exe",
                Arguments = "-ano -p tcp",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                StandardOutputEncoding = System.Text.Encoding.ASCII
            });
            if (process is null) return null;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(2000);
            var pattern = $@"(?im)^\s*TCP\s+[^\s]+:{port}\s+[^\s]+\s+LISTENING\s+(\d+)\s*$";
            var match = Regex.Match(output, pattern);
            return match.Success && int.TryParse(match.Groups[1].Value, out var pid) ? pid : null;
        }
        catch
        {
            return null;
        }
    }

    private static int? FindListeningProcessIdNative(int port)
    {
        const int afInet = 2;
        const int tcpTableOwnerPidListener = 3;
        var size = 0;
        var result = GetExtendedTcpTable(IntPtr.Zero, ref size, true, afInet, tcpTableOwnerPidListener, 0);
        if (result != 0 || size <= 0) return null;

        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            result = GetExtendedTcpTable(buffer, ref size, true, afInet, tcpTableOwnerPidListener, 0);
            if (result != 0) return null;
            var count = Marshal.ReadInt32(buffer);
            var rowSize = Marshal.SizeOf<TcpRowOwnerPid>();
            var rowPointer = IntPtr.Add(buffer, sizeof(uint));
            for (var index = 0; index < count; index++)
            {
                var row = Marshal.PtrToStructure<TcpRowOwnerPid>(IntPtr.Add(rowPointer, index * rowSize));
                var localPort = (ushort)IPAddress.NetworkToHostOrder((short)(row.LocalPort & 0xFFFF));
                if (localPort == port) return unchecked((int)row.OwningPid);
            }
            return null;
        }
        catch
        {
            return null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TcpRowOwnerPid
    {
        public uint State;
        public uint LocalAddress;
        public uint LocalPort;
        public uint RemoteAddress;
        public uint RemotePort;
        public uint OwningPid;
    }

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern int GetExtendedTcpTable(
        IntPtr tcpTable,
        ref int size,
        [MarshalAs(UnmanagedType.Bool)] bool sort,
        int ipVersion,
        int tableClass,
        int reserved);
}
